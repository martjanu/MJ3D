using System.Collections;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The incident at the bottom of the old mine (Chapter VIII, agreed with the user): the crystal golem falls, and as its
    /// crystal discharges the government's old charges go off — the charges they left to bury the mine's secrets. The
    /// way out caves in, the thin rock floor gives way, and the hero falls deep, into caves the mine never reached
    /// (<see cref="CavesScene"/>, level 6). Lives in the mine scene. The mine counts as cleared from here on.
    /// </summary>
    public class MineIncident : MonoBehaviour
    {
        public const string GolemId = "c8_crystal_golem";
        public const string CavesScene = "GreyspineCaves", CavesArrival = "caves_fall";

        bool running;

        /// <summary>After the cave-in the deep shaft is gone: only levels 1–4 remain, for digging.</summary>
        void Awake()
        {
            var dm = GetComponent<Dungeon.DungeonManager>();
            if (dm != null && GreyspineStory.Has(GreyspineStory.MineCleared)) dm.floorCount = 4;
        }

        void OnEnable() => EventBus.Subscribe<EnemyKilledEvent>(OnKilled);
        void OnDisable() => EventBus.Unsubscribe<EnemyKilledEvent>(OnKilled);

        void OnKilled(EnemyKilledEvent e)
        {
            if (running || e.enemyId != GolemId) return;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            running = true;
            GreyspineStory.Mark(GreyspineStory.MineCleared);
            yield return new WaitForSeconds(1.5f);
            GiveMedallion();   // straight into the pack: the cave-in must never cost him it
            MineBooks.GiveGolemBook();   // and one of the mine's skill books, always
            GreyspineManager.GiveHeartShards();   // and the two shards the ice axe and the crampons are made with
            yield return new WaitForSeconds(9f);   // the golem's light dies; time to pick up what else it dropped
            while (Cinematics.Cutscene.Active) yield return null;
            Cinematics.CaveInScene.Play(() =>
            {
                var s = GameSession.Current;
                if (s == null || !Application.CanStreamedLevelBeLoaded(CavesScene)) { running = false; return; }
                s.Travel(CavesScene, CavesArrival);
            });
        }

        /// <summary>Vaelor's medallion, out of the golem's broken chest (once; the story needs it in Chapter IX too).</summary>
        public static void GiveMedallion()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || GreyspineManager.HasAll(new[] { GreyspineStory.MedallionItem }) || !Services.TryGet(out Items.GameDatabase db)) return;
            var med = db.FindItem(GreyspineStory.MedallionItem);
            if (med == null) return;
            inv.Add(new Items.ItemInstance(med, 1));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 0.9f, hero.transform.position);
            UIMessageEvent.Show("In the shattered crystal of the golem's chest, something glints: a silver medallion on a broken chain. You take it.", new Color(0.95f, 0.85f, 0.6f));
        }

        float nextLook, nextGas;
        public const float GolemGasRadius = 5f;

        /// <summary>The first time he comes near the golem, it wakes (the scene). And it always breathes bad air round itself
        /// (the user, 2026-11-18: "the golem boss always gives off gas"): the mask, or keep your distance.</summary>
        void Update()
        {
            if (Time.time >= nextGas)
            {
                nextGas = Time.time + 1f;
                foreach (var g in AI.EnemyAI.All)
                    if (g != null && !g.IsDead && g.Definition != null && g.Definition.id == GolemId && g.GetComponentInChildren<GasPocket>() == null)
                    {
                        var cloud = new GameObject("Golem's Breath");
                        cloud.transform.SetParent(g.transform, false);
                        cloud.AddComponent<GasPocket>().radius = GolemGasRadius;
                    }
            }
            if (Time.time < nextLook || GreyspineStory.Has(GreyspineStory.SawGolem) || Cinematics.Cutscene.Active || Cinematics.CutsceneGallery.Testing) return;
            nextLook = Time.time + 0.5f;
            var hero = Hero.Current;
            if (hero == null) return;
            foreach (var e in AI.EnemyAI.All)
            {
                if (e == null || e.IsDead || e.Definition == null || e.Definition.id != GolemId) continue;
                if ((e.transform.position - hero.transform.position).sqrMagnitude > 16f * 16f) continue;
                GreyspineStory.Mark(GreyspineStory.SawGolem);
                Cinematics.GolemWakesScene.Play(e.transform);
                return;
            }
        }
    }
}
