using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The woodcutters' barricade in the gap between the pinewood's ridges (region 2's second task), and the region's
    /// tasks watched from the hero's place. The gate is barred from the far side and held by the hunt; nobody lets a
    /// stranger through. The way: a honeycomb from the wild hives (<see cref="Beehive"/>), laid down near the camp
    /// (click it in the bag). The bear smells it from its den and comes for it, straight through the camp; the men at
    /// the gate throw it open and run, and the way is clear. Open for good once they've fled
    /// (<see cref="WildTasks.BarricadeOpen"/>).
    /// </summary>
    [RequireComponent(typeof(NavMeshObstacle))]
    public class Barricade : MonoBehaviour
    {
        public static Barricade Current { get; private set; }
        /// <summary>The gate's leaf (it swings open), and where the bear's den is.</summary>
        public Transform gate;
        public Transform den;
        /// <summary>The bait draws the bear into the camp only from this near the gate.</summary>
        public const float BaitWithin = 70f, PanicWithin = 30f;

        NavMeshObstacle block;
        WildwoodRegion region;
        Transform bait;
        EnemyAI bear;
        float next, swing, baitUntil;
        bool sentFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register() => ItemUse.Register(WildTasks.Honeycomb, (inv, index) => UseHoney(inv));

        void Awake() { block = GetComponent<NavMeshObstacle>(); block.carving = true; region = GetComponentInParent<WildwoodRegion>(); }
        void OnEnable() { Current = this; block.enabled = !WildTasks.Has(WildTasks.BarricadeOpen); next = Time.time + 2f; }   // (the hero is put at the start a frame or two later)
        void OnDisable() { if (Current == this) Current = null; }

        static void UseHoney(HeroInventory inv)
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            if (Current == null) { UIMessageEvent.Show("Sweet, sticky, and no use to you here."); return; }
            Current.LayBait(hero);
        }

        void LayBait(Hero hero)
        {
            if (!WildTasks.Take(hero, WildTasks.Honeycomb)) return;
            if (bait == null)
            {
                bait = new GameObject("Honey Bait").transform;
                bait.SetParent(transform.parent, true);
            }
            bait.position = hero.transform.position;
            baitUntil = Time.time + 420f;
            sentFor = false;
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.6f, 0.8f, bait.position);
            float d = Vector3.Distance(bait.position, transform.position);
            UIMessageEvent.Show(d <= BaitWithin
                ? "You wedge the comb into a stump and let it drip. The wind is blowing toward the hills. Now get out of sight, and wait."
                : "You leave the comb dripping on the ground. A long way from the camp, though: whatever comes for it won't trouble them.", new Color(0.95f, 0.85f, 0.5f));
        }

        EnemyAI FindBear()
        {
            foreach (var a in region.GetComponentsInChildren<WildAnimal>())
            {
                var ai = a.GetComponent<EnemyAI>();
                if (ai != null && !ai.IsDead && ai.Definition != null && ai.Definition.id == "ww_bear") return ai;
            }
            return null;
        }

        void Update()
        {
            bool open = WildTasks.Has(WildTasks.BarricadeOpen);
            swing = Mathf.MoveTowards(swing, open ? 1f : 0f, Time.deltaTime * 0.8f);
            if (gate != null) gate.localRotation = Quaternion.Euler(0f, swing * 105f, 0f);
            if (block.enabled == open) block.enabled = !open;
            if (Time.time < next) return;
            next = Time.time + 0.4f;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) return;
            Vector2 p = WildwoodGround.Local(region, hero.transform.position);
            // the region's tasks, as he comes to them
            if (!WildTasks.Has(WildTasks.BridgeMended) && p.y < WildwoodMap.RopeBridge.y && (p - WildwoodMap.RopeBridge).magnitude < 34f)
                WildTasks.Reach(WildTasks.QBridge, "Splitrock. A crack in the hill a house could fall into, and the bridge over it hanging in ribbons.");
            if (!WildTasks.Has(WildTasks.BarricadePassed))
            {
                if (p.y < WildwoodMap.Barricade.y && (p - WildwoodMap.Barricade).magnitude < 60f)
                    WildTasks.Reach(WildTasks.QBarricade, "They've walled the valley: logs to the height of two men, a gate, and the hunt leaning on it. Nobody opens that for you. They'd leave it fast enough, though, if something big and angry came into their camp.");
                else if (p.y > WildwoodMap.Barricade.y + 8f)
                    WildTasks.Finish(WildTasks.QBarricade, WildTasks.BarricadePassed, "Through the barricade. Behind you someone is still shouting about the bear.");
            }
            if (open || bait == null || Time.time > baitUntil) return;
            // the bear and the honey
            if (bear == null || bear.IsDead)
            {
                bear = FindBear();
                if (bear == null && !sentFor)
                {
                    // none left alive in these hills: another comes down for it
                    sentFor = true;
                    var dir = WildwoodManager.Current != null ? WildwoodManager.Current.Director : null;
                    if (dir != null && den != null) dir.BringAnimal(HunterKind.Bear, den.position);
                    return;
                }
                if (bear == null) return;
            }
            var pat = bear.GetComponent<HunterPatrol>();
            if (pat != null && !bear.IsAggro) { pat.hurry = true; pat.Walk(new[] { bait.position }, true); }
            float toGate = Vector3.Distance(bear.transform.position, transform.position);
            if (toGate > PanicWithin || Vector3.Distance(bait.position, transform.position) > BaitWithin) return;
            // it's in the camp: they throw the gate open and run
            WildwoodStory.Mark(WildTasks.BarricadeOpen);
            Audio.AudioDirector.Play(Audio.SfxKind.Growl, 1f, 0.7f, bear.transform.position);   // the bear, among them
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 1f, 0.7f, transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.9f, 0.8f, transform.position);     // the bar thrown down, the leaf swung back
            UIMessageEvent.Show("“BEAR! Bear in the camp! Leave the gate — RUN!”", new Color(1f, 0.7f, 0.45f));
            foreach (var h in HunterSenses.All)
            {
                if (h == null || h.IsBody || Vector3.Distance(h.transform.position, transform.position) > 55f) continue;
                var hp = h.GetComponent<HunterPatrol>();
                if (hp != null) hp.FleeFrom(bear.transform.position, 40f);
            }
        }
    }
}
