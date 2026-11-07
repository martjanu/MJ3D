using System.Collections;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// The hero's side of the Pit's things: whether he can use one now (not when full, not a scroll he can't read yet),
    /// what using it does (food, water, poison, an antidote, a healing potion), eating that takes a moment and stops if
    /// he's hit, and the main hand's weapon worn as his real weapon (so combat uses it).
    /// </summary>
    public static class PitHero
    {
        public const float EatSeconds = 2f;
        public static bool Busy { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Busy = false;

        /// <summary>Null if he can use it now, else why not (shown to the player).</summary>
        public static string CantUse(Hero hero, string id)
        {
            if (hero == null || !hero.IsAlive) return "";
            switch (PitItems.UseOf(id))
            {
                case PitUse.Eat:
                    return hero.TryGetComponent(out HeroSurvival sv) && sv.Needs.Satiety >= 0.995f ? "You're full. You can't eat another bite." : null;
                case PitUse.Drink:
                    return hero.TryGetComponent(out HeroDesertNeeds dn) && dn.Water >= 0.99f ? "You're not thirsty." : null;
                case PitUse.Antidote:
                    return hero.TryGetComponent(out HeroPoison pz) && pz.Value <= 0.001f ? "There's no poison in you." : null;
                case PitUse.Heal:
                    return hero.Damageable.Health.Current >= hero.Damageable.Health.Max - 0.5f ? "You're not hurt." : null;
                case PitUse.Read:
                    return Knows(hero, SpellOfScroll(id)) ? "You already know this one." : null;
                case PitUse.Weapon:
                    return "It's a weapon: keep it in your main hand and fight with it.";
                default:
                    return "Nothing to do with that.";
            }
        }

        /// <summary>What one use does (the thing itself was already taken: a portion, a drink, the potion).</summary>
        public static void Apply(Hero hero, PitUse use, string id, float poison, PitTuning tuning)
        {
            if (hero == null) return;
            hero.TryGetComponent(out HeroPoison pz);
            switch (use)
            {
                case PitUse.Eat:
                    if (hero.TryGetComponent(out HeroSurvival sv)) sv.Eat(tuning.portionSatiety);
                    Audio.AudioDirector.Play(Audio.SfxKind.Eat);
                    break;
                case PitUse.Drink:
                    if (hero.TryGetComponent(out HeroDesertNeeds dn)) dn.Drink(PitItems.DrinkWater);
                    Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.6f, 1.2f);
                    break;
                case PitUse.Antidote:
                    float cure = id == PitWorld.PureAntidote ? PitWorld.PureCure : id == PitWorld.BitterMoss ? PitWorld.MossCure : tuning.antidoteCure;
                    if (pz != null) pz.Cure(cure);
                    UIMessageEvent.Show(id == PitWorld.PureAntidote ? "Clear and cold. The poison drains out of you, all of it." : id == PitWorld.BitterMoss ? "You chew the moss. Bitter as bile — the sickness eases a little." : "Bitter. The sickness in you eases.", new Color(0.6f, 0.85f, 0.5f));
                    break;
                case PitUse.Heal:
                    hero.Damageable.Health.Restore(hero.Damageable.Health.Max * tuning.potionHeal);
                    UIMessageEvent.Show("Warmth spreads through you.", new Color(0.9f, 0.5f, 0.45f));
                    break;
                case PitUse.Read:
                    Learn(hero, SpellOfScroll(id));
                    break;
            }
            if (poison > 0f && pz != null)
            {
                pz.Add(poison);
                UIMessageEvent.Show(id == PitItems.Corpse ? "Your stomach turns. That was a mistake." : "It tasted off. Your stomach clenches.", new Color(0.55f, 0.75f, 0.3f));
            }
        }

        /// <summary>Eating or drinking takes a moment: stands still, and a hit spoils it. <paramref name="consume"/> runs
        /// at the end and returns what was actually got (the platform's dish may be gone by then).</summary>
        public static IEnumerator Consume(Hero hero, System.Func<bool> consume) => Channel(hero, consume, EatSeconds, "Someone was quicker. It's gone.");

        /// <summary>Doing something for a while (eating, reading the wall): stands still, a hit spoils it.
        /// <paramref name="act"/> runs at the end; when it returns false, <paramref name="failed"/> is said.</summary>
        public static IEnumerator Channel(Hero hero, System.Func<bool> act, float seconds, string failed)
        {
            if (Busy || hero == null) yield break;
            Busy = true;
            bool hit = false;
            void OnHit(Combat.DamageResult r, Combat.DamageInfo d) => hit = true;
            hero.Damageable.Damaged += OnHit;
            hero.Movement.Stop();
            for (float t = 0f; t < seconds && !hit && hero.IsAlive; t += Time.deltaTime) yield return null;
            hero.Damageable.Damaged -= OnHit;
            Busy = false;
            if (hit) { UIMessageEvent.Warn("Knocked out of your hands!"); yield break; }
            if (!hero.IsAlive) yield break;
            if (!act() && !string.IsNullOrEmpty(failed)) UIMessageEvent.Show(failed, new Color(0.85f, 0.6f, 0.45f));
        }

        // ------------------------------------------------------------------ the Pit's spells

        /// <summary>The spell a scroll teaches ("pit_scroll_ember" teaches "skill_pit_ember").</summary>
        public static string SpellOfScroll(string scrollId) => string.IsNullOrEmpty(scrollId) ? null : "skill_pit_" + scrollId.Replace("pit_scroll_", "");

        public static bool Knows(Hero hero, string skillId)
        {
            if (hero == null || !hero.TryGetComponent(out Skills.SkillCaster c) || !Services.TryGet(out GameDatabase db)) return false;
            return c.Knows(db.FindSkill(skillId));
        }

        /// <summary>Learn a spell and put it on the first free slot (Q, W, E, R).</summary>
        public static bool Learn(Hero hero, string skillId)
        {
            if (hero == null || !hero.TryGetComponent(out Skills.SkillCaster c) || !Services.TryGet(out GameDatabase db)) return false;
            var s = db.FindSkill(skillId);
            if (s == null || c.Knows(s)) return false;
            c.Learn(s);
            for (int i = 0; i < Skills.SkillCaster.SlotCount; i++) if (c.GetSlot(i) == null) { c.Assign(i, s); break; }
            Audio.AudioDirector.Play(Audio.SfxKind.LevelUp, 0.6f);
            UIMessageEvent.Show("You learn " + s.displayName + ".", new Color(0.85f, 0.75f, 1f));
            bool all = true;
            foreach (var scroll in PitWorld.Scrolls) if (!Knows(hero, SpellOfScroll(scroll))) all = false;
            if (all) PitStory.Mark(PitStory.AllPitSpells);   // the four the walls and the scrolls teach
            return true;
        }

        /// <summary>The main hand's weapon worn as the hero's weapon (or nothing when it holds no weapon).</summary>
        public static void SyncWeapon(Hero hero, PitData data)
        {
            if (hero == null || !hero.TryGetComponent(out HeroInventory inv)) return;
            string want = !PitItems.IsEmpty(data.heroMain) && PitItems.IsWeapon(data.heroMain.id) ? data.heroMain.id : null;
            var worn = inv.Gear.Weapon;
            string have = worn != null ? worn.Definition.id : null;
            if (have == want) return;
            if (worn != null) inv.TakeOffNow(WornSlot.Weapon);
            if (want != null && Services.TryGet(out GameDatabase db))
            {
                var def = db.FindItem(want);
                if (def != null) inv.WearNow(def);
            }
        }

        /// <summary>His model holds what his hands hold (the user, 2026-11-07): the Pit kit's own model of each thing, nothing
        /// in an empty hand. Pockets don't show.</summary>
        public static void SyncHands(Hero hero, PitData data)
        {
            if (hero == null || data == null) return;
            var held = hero.GetComponent<HeldGear>();
            if (held == null) return;
            held.Hold(PitItems.IsEmpty(data.heroMain) ? default(HeldGear.Held) : PitKit.Held(data.heroMain.id),
                      PitItems.IsEmpty(data.heroOff) ? default(HeldGear.Held) : PitKit.Held(data.heroOff.id));
            // the pot lid in the off hand takes a quarter off every blow (2026-11-07)
            hero.Damageable.DamageTakenFactor = !PitItems.IsEmpty(data.heroOff) && data.heroOff.id == PitWorld.PotLid ? 0.75f : 1f;
        }

        /// <summary>Wading a flooded floor (2026-11-07): 0.7 of his speed, splashing (<see cref="PitFloors"/>); 1 elsewhere.</summary>
        public static float WaterSlow = 1f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetWater() => WaterSlow = 1f;

        /// <summary>Out of the Pit: the hands show the worn gear again.</summary>
        public static void StopHands(Hero hero)
        {
            var held = hero != null ? hero.GetComponent<HeldGear>() : null;
            if (held != null) held.StopHolding();
            if (hero != null && hero.Damageable != null) hero.Damageable.DamageTakenFactor = 1f;
            WaterSlow = 1f;
        }
    }
}
