using System.Collections;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The Prologue scene's sets (built by Editor/WildwoodBuilder.Prologue): the land of Aldane from above, the Throne Hall
    /// long ago with its four high chairs, the four councillors' lands, the hungry village, the crystal mine and the
    /// experiment workshop. On a new game it plays <see cref="PrologueScene"/> and then opens Chapter 0; in the gallery
    /// the gallery plays it. Docs/Ashvale/ashvale-prologue-plan.md.
    /// </summary>
    public class PrologueStage : MonoBehaviour
    {
        public static PrologueStage Current { get; private set; }
        /// <summary>The flag a game gets once the prologue has played (or been skipped): it never plays twice.</summary>
        public const string SeenFlag = "prologue_seen";

        [Header("The world (the PRW_Mark_<Place> empties are found under it)")]
        public Transform world;
        public Transform[] ships;
        [Header("The Throne Hall long ago")]
        public Transform hallDoor, throne, throneSeat;
        public Transform[] chairs = new Transform[4];
        [Header("The councillors' lands: plains, mountains, sands, sea")]
        public Transform[] lands = new Transform[4];
        [Header("The village, the mine, the workshop")]
        public Transform village, villageDoor, mine, workshop, bench, burntBench, clothTable;

        void Awake() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; }

        IEnumerator Start()
        {
            var s = GameSession.Current;
            for (int i = 0; i < 30 && (s = GameSession.Current) == null; i++) yield return null;
            if (s == null) yield break;
            if (s.IsTraveling) s.Arrived(null, null);   // no place banner: the prologue opens at once
            if (CutsceneGallery.Active) yield break;   // the gallery plays it itself
            var hero = Hero.Current;
            if (hero != null) { hero.Damageable.Invulnerable = true; GameSession.PlaceHero(transform.position, 0f); }
            yield return null;
            if (s.Flags.Has(SeenFlag)) { Done(); yield break; }
            PrologueScene.Play(Done);
        }

        /// <summary>The prologue is over (or was skipped): on to Chapter 0's opening at the lake.</summary>
        void Done()
        {
            var s = GameSession.Current;
            if (s == null || CutsceneGallery.Active) return;
            s.Flags.Set(SeenFlag, true);
            var hero = Hero.Current;
            if (hero != null) hero.Damageable.Invulnerable = false;
            s.BeginChapter0();
        }

        /// <summary>A place on the world map (PRW_Mark_Ashvale, _Greyspine, …), or the world's middle if it isn't there.</summary>
        public Vector3 Place(string name)
        {
            if (world != null)
                foreach (var t in world.GetComponentsInChildren<Transform>(true))
                    if (t.name == "PRW_Mark_" + name) return t.position;
            return world != null ? world.position : Vector3.zero;
        }
    }
}
