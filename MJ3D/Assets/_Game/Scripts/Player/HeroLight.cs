using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// The light the hero carries: a point light fed by the off-hand item (torch, lantern). Torches burn
    /// fuel (durability) while carried in the dungeon. Without a light the hero only gets a faint
    /// "eyes adjusted" glow underground. L sets a placeable light (lantern) down on the floor.
    /// </summary>
    public class HeroLight : MonoBehaviour
    {
        [SerializeField] float glowRange = 3.2f;
        [SerializeField] float glowIntensity = 0.35f;
        [SerializeField] Color glowColor = new Color(0.6f, 0.65f, 0.8f);

        /// <summary>The galleon's hold: a carried lamp or torch reaches this much further (and brighter) than on deck.</summary>
        public const float HoldRange = 1.45f, HoldIntensity = 1.3f;

        Light point;
        HeroInventory inv;
        float flicker;
        bool inDungeon;
        bool warnedDark;

        /// <summary>A light is carried and burning (a lantern out of oil stays in your hand, but gives no light).</summary>
        public bool HasLight
        {
            get
            {
                var it = inv != null ? inv.CarriedLight : null;
                if (it == null) return false;
                return !it.Definition.IsOilLamp || it.Durability > 0f;
            }
        }
        /// <summary>How far the carried light reaches right now (0 = none lit): what the silent ghosts are drawn to.</summary>
        public float LitRange => point != null && point.enabled ? point.range : 0f;

        void Awake()
        {
            inv = GetComponent<HeroInventory>();
            var go = new GameObject("Carried Light");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.35f, 1.6f, 0.2f);
            point = go.AddComponent<Light>();
            point.type = LightType.Point;
            point.shadows = LightShadows.None;
            point.range = glowRange;
            point.intensity = glowIntensity;
            point.color = glowColor;
            // the miner's hat: a cone of light thrown ahead from his brow (the user, 2026-11-17)
            var spotGo = new GameObject("Head Lamp");
            spotGo.transform.SetParent(transform, false);
            spotGo.transform.localPosition = new Vector3(0f, 1.9f, 0.25f);
            spotGo.transform.localRotation = Quaternion.Euler(HeadLampTilt, 0f, 0f);
            spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot; spot.shadows = LightShadows.None; spot.spotAngle = HeadLampAngle; spot.innerSpotAngle = HeadLampAngle * 0.55f;
            spot.enabled = false;
        }

        Light spot;
        /// <summary>The head lamp's cone: how wide, how far down it's tipped, how much further it reaches than a lantern's
        /// glow round him, and the faint spill it leaves at his feet.</summary>
        public const float HeadLampAngle = 62f, HeadLampTilt = 28f, HeadLampReach = 1.8f, HeadLampSpill = 0.3f;
        /// <summary>How much further and brighter the head lamp throws its cone with a full fill of oil (as it runs out, back to 1).</summary>
        public const float HeadLampFullRange = 2f, HeadLampFullIntensity = 3f;

        void Update()
        {
            if (inv == null) return;
            HandlePlacing();
            inDungeon = DungeonManager.Current != null || Pit.PitManager.Current != null;   // the Pit is underground too
            var session = World.GameSession.Current;
            bool onCoast = Coast.CoastManager.Current != null;
            bool dark = inDungeon || (session != null && session.Clock != null &&
                        (onCoast ? Coast.CoastTime.IsDark(session.Clock.Hour) : session.Clock.IsNight));   // Saltreach: from dusk (18:00)
            // in the Pit his hands are the Pit's two hands (no torch, no lantern): light is a lamp on a wall, or his Ember
            var it = Pit.PitManager.Current != null ? null : inv.CarriedLight;
            if (it != null)
            {
                var d = it.Definition;
                flicker += Time.deltaTime * 9f;
                float f = d.burnSeconds > 0f ? 1f + Mathf.Sin(flicker) * 0.06f + Mathf.Sin(flicker * 2.7f) * 0.04f : 1f;
                // a lantern burns whenever it is held, day or night, until the oil runs out; a torch is lit when it's dark
                bool lamp = d.IsOilLamp;
                point.enabled = lamp ? it.Durability > 0f : dark;
                // a burning torch keeps its full glow for most of its life, then the circle of light shrinks as it gutters out
                float fuel = d.burnSeconds > 0f && d.maxDurability > 0f ? it.Durability01 : 1f;
                float strength = Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fuel / 0.5f)));
                point.range = d.lightRange * strength;
                point.intensity = d.lightIntensity * f * Mathf.Lerp(0.6f, 1f, strength);
                point.color = d.lightColor;
                if (inDungeon && DungeonManager.Current != null && DungeonManager.Current.IsHold) { point.range *= HoldRange; point.intensity *= HoldIntensity; }
                // worn on the head, the light goes where he looks: a long cone ahead, and only a little spill round him
                bool head = it == inv.HeadLamp;
                spot.enabled = head && point.enabled;
                if (head)
                {
                    // full of oil it throws its light hard and far, and fades to what it was as the oil runs out (the user,
                    // 2026-11-18: "the miner's hat: light 3x as strong and 2x the range; as it is now it should shine when the
                    // fuel is nearly gone")
                    float boost = Mathf.Clamp01(fuel);
                    spot.range = point.range * HeadLampReach * Mathf.Lerp(1f, HeadLampFullRange, boost); spot.intensity = point.intensity * 2.2f * Mathf.Lerp(1f, HeadLampFullIntensity, boost); spot.color = point.color;
                    point.range *= Mathf.Lerp(1f, HeadLampFullRange, boost);
                    point.range *= 0.45f; point.intensity *= HeadLampSpill;
                }   // below decks the lamp is all you have: it carries further than in the fog up top
                bool coastNight = dark && !inDungeon && onCoast;   // Saltreach nights: lanterns burn oil
                if ((lamp || inDungeon || coastNight) && d.burnSeconds > 0f && d.maxDurability > 0f && it.Durability > 0f)
                    inv.BurnLight(Time.deltaTime * d.maxDurability / d.burnSeconds);
                if (inDungeon && d.placeable && GameInput.PlaceLightPressed) PlaceDown();
            }
            else
            {
                // no light, no sight: the Hollow is pitch black without a torch or lantern
                point.enabled = false; spot.enabled = false;
                if (inDungeon && !warnedDark && Pit.PitManager.Current == null)   // (the Pit has no off-hand to equip)
                {
                    warnedDark = true;
                    UIMessageEvent.Warn("Pitch black. Equip a torch or lantern in your off-hand to see.");
                }
            }
            if (it != null || !inDungeon) warnedDark = false;

            // cheat (Ctrl+Shift+F): seven times the light underground, torch or not
            if (inDungeon && Survival.SurvivalNeeds.CheatNoHunger)
            {
                float baseRange = it != null ? point.range : 12f, baseInt = it != null ? point.intensity : 2.4f;
                point.enabled = true;
                point.range = Mathf.Min(baseRange * 7f, 90f);
                point.intensity = baseInt * 7f;
                if (it == null) point.color = new Color(1f, 0.85f, 0.65f);
            }
        }

        // ---------------- setting a held lantern down: left-click the ground ----------------

        Vector3? placeAt;
        float placeIssued;

        /// <summary>
        /// Holding a lantern: a left-click on the ground sends the hero there to set it down (it keeps burning
        /// there; right-click it to pick it straight back up). Any other order (a right-click move, a target) cancels.
        /// </summary>
        void HandlePlacing()
        {
            var held = inv.CarriedLight;
            if (held == null || !held.Definition.IsOilLamp) { placeAt = null; return; }
            var hero = GetComponent<Hero>();
            if (GameInput.MovePressed) placeAt = null;
            if (GameInput.SelectPressed && hero != null && hero.IsAlive && hero.Movement.AcceptInput && Camera.main != null)
            {
                var ray = GameInput.MouseRay(Camera.main);
                if (CursorPick.Target(ray, 200f) == null &&
                    Physics.Raycast(ray, out var hit, 200f, Layers.GroundMask, QueryTriggerInteraction.Ignore) &&
                    UnityEngine.AI.NavMesh.SamplePosition(hit.point, out var nav, 1f, UnityEngine.AI.NavMesh.AllAreas) &&
                    hero.Movement.MoveTo(nav.position))
                { placeAt = nav.position; placeIssued = Time.time; }
            }
            if (placeAt.HasValue)
            {
                Vector3 d = placeAt.Value - transform.position; d.y = 0f;
                // can't get right there (a fountain basin, a wall): set it down where the walk ends
                var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null && agent.velocity.sqrMagnitude > 0.04f) placeIssued = Mathf.Max(placeIssued, Time.time - 0.2f);   // still walking
                bool ended = agent != null && agent.enabled && !agent.pathPending && Time.time - placeIssued > 0.6f && agent.velocity.sqrMagnitude < 0.01f;
                if (ended && d.magnitude >= 1.1f) { placeAt = null; hero.Movement.Stop(); SetDownLantern(); return; }
                if (d.magnitude < 1.1f)
                {
                    var at = placeAt.Value;
                    placeAt = null;
                    hero.Movement.Stop();
                    SetDownLanternAt(at);
                }
            }
        }

        /// <summary>Set the held lantern down in front of the hero (it keeps burning there). Click it to pick it up.</summary>
        public bool SetDownLantern()
        {
            var pos = transform.position + transform.forward * 0.7f;
            if (UnityEngine.AI.NavMesh.SamplePosition(pos, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) pos = hit.position;
            return SetDownLanternAt(pos);
        }

        public bool SetDownLanternAt(Vector3 pos)
        {
            var held = inv != null ? inv.CarriedLight : null;
            if (held == null || !held.Definition.IsOilLamp) return false;
            var dm = DungeonManager.Current;
            if (dm != null && dm.IsLoading) return false;
            var it = inv.TakeHeldLantern();
            if (it == null) return false;
            if (dm != null) dm.PlaceLight(it, pos);
            else World.GroundLantern.Place(it, pos);
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.5f, 0.8f);
            UIMessageEvent.Show("You set the " + it.Definition.displayName + " down.", new Color(0.9f, 0.86f, 0.7f));
            return true;
        }

        void PlaceDown()
        {
            var dm = DungeonManager.Current;
            if (dm == null || dm.IsLoading) return;
            var it = inv.TakeCarriedLight();
            if (it == null) return;
            var pos = transform.position + transform.forward * 0.7f;
            if (UnityEngine.AI.NavMesh.SamplePosition(pos, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) pos = hit.position;
            dm.PlaceLight(it, pos);
            UIMessageEvent.Show("You set the " + it.Definition.displayName + " down.", new Color(0.9f, 0.86f, 0.7f));
        }
    }
}
