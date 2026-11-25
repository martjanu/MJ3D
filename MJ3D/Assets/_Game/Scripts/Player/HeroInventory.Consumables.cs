using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>Using things up: potions and food, skill books, the teleport scroll, light fuel, lanterns and drinks.</summary>
    public partial class HeroInventory
    {
        /// <summary>Something was eaten, drunk or used up (the body's use-item move, <see cref="CharacterAnimator"/>).</summary>
        public event System.Action<ItemDefinition> Consumed;

        /// <summary>Skill book: learn the skill, the book is used up.</summary>
        public bool ReadBook(int index)
        {
            var it = Bag[index];
            var skill = it != null ? it.Definition.teachesSkill : null;
            if (skill == null || !TryGetComponent(out Skills.SkillCaster caster)) return false;
            // Chapter X: Vaelor's Ember book, read by someone who already has Ember from the Pit, makes it better instead
            if (caster.Knows(skill) && it.Definition.id == Canopy.CanopyStory.EmberBook && !Canopy.CanopyStory.Has(Canopy.CanopyStory.EmberUpgraded))
            {
                if (!Bag.RemoveAt(index, 1)) return false;
                Canopy.CanopyStory.Mark(Canopy.CanopyStory.EmberUpgraded);
                Canopy.CanopyStory.Mark(Canopy.CanopyStory.EmberLearned);
                UIMessageEvent.Show("Vaelor's pages fold into what you already know: your Ember burns wider now, and drinks less mana.", new Color(1f, 0.8f, 0.5f));
                return true;
            }
            if (caster.Knows(skill)) { UIMessageEvent.Show("You already know " + skill.displayName + "."); return false; }
            string bookId = it.Definition.id;
            if (!Bag.RemoveAt(index, 1)) return false;
            caster.Learn(skill);
            if (bookId == Canopy.CanopyStory.EmberBook) Canopy.CanopyStory.Mark(Canopy.CanopyStory.EmberLearned);
            // straight onto the first free key, if there is one
            int free = -1;
            for (int s = 0; s < Skills.SkillCaster.SlotCount; s++) if (caster.GetSlot(s) == null) { free = s; break; }
            if (free >= 0 && caster.Assign(free, skill))
                UIMessageEvent.Show("You learned " + skill.displayName + "! It is on " + Core.KeyBindings.Label((Core.GameAction)((int)Core.GameAction.Skill1 + free)) + ".", new Color(0.75f, 0.85f, 1f));
            else
                UIMessageEvent.Show("You learned " + skill.displayName + "! Put it on Q/W/E/R in the spellbook (K) while in town.", new Color(0.75f, 0.85f, 1f));
            return true;
        }

        /// <summary>Scroll of Teleportation: back to town, only by a safe-zone campfire with no enemies near.</summary>
        public bool ReadTeleportScroll(int index)
        {
            var session = World.GameSession.Current;
            // Chapter IV, on the galleon's deck: the scroll takes you straight down to the Chained Hall (once you've found it)
            if (session != null && Ghost.GhostShipManager.Current != null && Dungeon.DungeonManager.Current == null)
            {
                if (!session.Flags.Has(Ghost.Seals.HallSeenFlag)) { UIMessageEvent.Show("The scroll's light flickers and dies down: it knows no place below to take you. Not yet."); return false; }
                if (!Bag.RemoveAt(index, 1)) return false;
                UIMessageEvent.Show("The scroll crumbles to light... and the deck drops away beneath you.", new Color(0.75f, 0.85f, 1f));
                session.Travel(World.GameSession.HoldScene, World.GameSession.ArriveHoldHall);
                return true;
            }
            // Chapter VIII, the caves under the mine: the crystal's discharge still hums in the rock, and breaks the spell
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == Mountain.MineIncident.CavesScene)
            { UIMessageEvent.Show("The scroll's light gutters and twists. Something hums in the rock all round — the spell won't take hold down here.", new Color(0.75f, 0.6f, 0.95f)); return false; }
            // Chapter VIII, out in the mountains: not at all (the user, 2026-11-17: "in the dungeon the scroll can be used
            // anywhere, but not outside"); it only works in the old mine
            if (session != null && Mountain.GreyspineManager.Current != null && Dungeon.DungeonManager.Current == null)
            {
                UIMessageEvent.Show("The scroll's light flickers and dies in the wind. Out here under the open sky it won't take hold: it's for the deep places.");
                return false;
            }
            if (Dungeon.DungeonManager.Current == null || session == null) { UIMessageEvent.Show("The scroll only works in the dungeon."); return false; }
            bool safe = false;
            foreach (var z in FindObjectsByType<Dungeon.SafeZone>(FindObjectsSortMode.None)) if (z.HeroResting) safe = true;
            // the old mine (Chapter VIII): anywhere in it, not only by a safe corner's fire (asked, 2026-11-17: the mine only)
            if (Dungeon.DungeonManager.Current.IsMine) safe = true;
            if (!safe) { UIMessageEvent.Warn("Read it by a safe-zone campfire, with no enemies near."); return false; }
            if (!Ghost.EzraEscort.Near(transform.position)) { UIMessageEvent.Warn("Ezra is too far away — the scroll would leave him behind. Bring him close first."); return false; }
            if (!Bag.RemoveAt(index, 1)) return false;
            UIMessageEvent.Show("The scroll crumbles to light...", new Color(0.75f, 0.85f, 1f));
            // the scroll takes you to the nearest town of your own chapter: Ashvale from the Hollow, Sunwell from the temple and canyon
            if (Dungeon.DungeonManager.Current.IsHold) session.Travel(World.GameSession.GhostShipScene, World.GameSession.ArriveScrollDeck);   // up to the tent on the galleon's deck
            else if (Dungeon.DungeonManager.Current.dungeonId == "mine") session.Travel(World.GameSession.GreyspineScene, World.GameSession.ArriveGreyspineScroll);   // to Emberfall's square (it used to set him at the mine's mouth)
            // Vellmark's catacombs: up to the graveyard, in the city (it used to fall through to the Sunscar's Sunwell, the user 2026-11-01)
            else if (Dungeon.DungeonManager.Current.exitScene == World.GameSession.VellmarkScene) session.Travel(World.GameSession.VellmarkScene, Dungeon.DungeonManager.Current.exitArrival);
            else if (!Dungeon.DungeonManager.Current.IsHollow) session.Travel(World.GameSession.DesertScene, World.GameSession.ArriveScrollSunwell);
            // the Hollow: Ashvale — as the chapter has it (Chapter IX's ninth descent comes up in the ruins, as its stairs do)
            else session.Travel(Dungeon.DungeonManager.Current.Ninth ? World.GameSession.AshvaleRuinsScene : World.GameSession.TownScene, World.GameSession.ArriveFromDungeon);
            return true;
        }


        public ItemInstance CarriedLight => Gear != null && Gear[WornSlot.OffHand] != null && Gear[WornSlot.OffHand].Definition.IsLight ? Gear[WornSlot.OffHand] : HeadLamp;

        /// <summary>Chapter VIII: a lamp worn on the head (the miner's hat) lights the way when the off-hand holds none
        /// (the pickaxe takes both hands). It burns lantern oil like a lantern.</summary>
        public ItemInstance HeadLamp => Gear != null && Gear[WornSlot.Helmet] != null && Gear[WornSlot.Helmet].Definition.IsLight ? Gear[WornSlot.Helmet] : null;

        /// <summary>Burn fuel on the carried light. Returns true when it just burnt out.</summary>
        public bool BurnLight(float amount)
        {
            var it = CarriedLight;
            if (it == null || !it.Definition.Breakable) return false;
            bool gone = it.Wear(amount);
            if (gone && it.Definition.IsOilLamp)
            {
                // a lantern doesn't burn away: it just goes out until it gets oil
                UIMessageEvent.Warn("Your " + it.Definition.displayName + " is out of oil.");
                OnContentsChanged();
                return true;
            }
            if (gone)
            {
                Gear.Remove(it);
                hero.Stats.RemoveModifiersFrom(it);
                warnedLow.Remove(it);
                UIMessageEvent.Warn("Your " + it.Definition.displayName + " burns out.");
                OnContentsChanged();
            }
            else if (it.Durability01 <= 0.2f && warnedLow.Add(it)) UIMessageEvent.Warn(it.Definition.displayName + " is almost spent");
            return gone;
        }

        /// <summary>Take the carried placeable light off (for setting it down). Null if none.</summary>
        public ItemInstance TakeCarriedLight()
        {
            var it = CarriedLight;
            if (it == null || !it.Definition.placeable) return null;
            Gear.Remove(it);
            hero.Stats.RemoveModifiersFrom(it);
            OnContentsChanged();
            return it;
        }

        public bool Consume(int index)
        {
            var it = Bag[index];
            if (it == null || !it.Definition.IsConsumable || !hero.IsAlive) return false;
            var d = it.Definition;
            if (d.refuelLight > 0f) return Refuel(index);
            if (d.firestarter) return LightCampfire();
            if (d.refillable)
            {
                var dn = GetComponent<Survival.HeroDesertNeeds>();
                if (it.Durability < 0.999f) { UIMessageEvent.Show("Your " + d.displayName + " is empty — fill it at a fountain or well."); return false; }
                if (dn == null || !dn.Active || dn.Water >= 0.995f) { UIMessageEvent.Show("You're not thirsty"); return false; }
                it.Wear(1f);
                dn.Drink(d.restoreWater);
                Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.6f, 1.3f);
                if (it.PoisonedWater)
                {
                    // the violet water he carried off: it poisons as it did at the spring
                    Mountain.MountainSpring.Poison(hero, gameObject);
                    UIMessageEvent.Warn("Metal on your tongue. The water in the skin is the violet spring's: it's poisoned. Rinse the skin out at clean water.");
                    OnContentsChanged();
                    return true;
                }
                UIMessageEvent.Show("You drink from the " + d.displayName + " (" + Mathf.RoundToInt(it.Durability) + " left).", new Color(0.6f, 0.85f, 1f));
                OnContentsChanged();
                return true;
            }
            return ConsumeCore(it, () => Bag.RemoveAt(index, 1));
        }

        /// <summary>Eat or drink one of this stack (taken by <paramref name="takeOne"/>) if it would do anything.</summary>
        bool ConsumeCore(ItemInstance it, System.Func<bool> takeOne)
        {
            var d = it.Definition;
            float hp = d.HealthFor(hero.Damageable.Health.Max), mana = d.ManaFor(hero.Mana.Max);
            bool useful = (hp > 0f && hero.Damageable.Health.Ratio < 1f) ||
                          (mana > 0f && hero.Mana.Ratio < 1f) ||
                          (d.restoreStamina > 0f && hero.Stamina.Ratio < 1f) || d.overSeconds > 0f;
            var survival = GetComponent<Survival.HeroSurvival>();
            bool food = d.restoreHunger > 0f && survival != null;
            if (food && survival.Needs.Satiety < 0.995f) useful = true;
            var desert = GetComponent<Survival.HeroDesertNeeds>();
            bool drink = desert != null && (d.restoreWater > 0f || Mathf.Abs(d.bodyTemperature) > 0.001f);
            if (drink && (d.restoreWater > 0f && desert.Water < 0.995f || Mathf.Abs(d.bodyTemperature) > 0.001f)) useful = true;
            var sanity = GetComponent<Survival.HeroSanity>();
            float calm = sanity != null && Survival.HeroSanity.Active ? Survival.HeroSanity.Calming(d) : 0f;
            if (calm > 0f && d.restoreSanity > 0f && sanity.Value < Survival.HeroSanity.Max - 0.5f) useful = true;
            // Chapter XI: the jungle's fever — the herb, the draught, or any healing potion clears it
            var fever = GetComponent<Assault.HeroFever>();
            bool cures = fever != null && fever.Sick && (d.curesFever || hp > 0f);
            if (cures) useful = true;
            if (!useful && d.curesFever) { UIMessageEvent.Show("You have no fever to treat."); return false; }
            if (!useful) { UIMessageEvent.Show(food ? "You're not hungry" : drink ? "You're not thirsty" : d.restoreSanity > 0f ? "Your mind is clear enough" : "Already full"); return false; }
            if (!takeOne()) return false;
            Consumed?.Invoke(d);
            if (calm > 0f) sanity.Calm(calm, d.restoreSanity > 0f);
            if (cures) fever.Cure();
            if (food) survival.Eat(d.restoreHunger);
            if (drink) { if (d.restoreWater > 0f) desert.Drink(d.restoreWater); if (Mathf.Abs(d.bodyTemperature) > 0.001f) desert.ChangeTemperature(d.bodyTemperature); }
            Audio.AudioDirector.Play(food ? Audio.SfxKind.Eat : Audio.SfxKind.Pickup, 0.7f, food ? 1f : 0.8f);
            if (d.overSeconds > 0f)
                overTime.Add(new OverTime { hp = hp, mana = mana, stamina = d.restoreStamina, secondsLeft = d.overSeconds });
            else
            {
                if (hp > 0f) hero.Damageable.Heal(hp);
                if (mana > 0f) hero.Mana.Restore(mana);
                if (d.restoreStamina > 0f) hero.Stamina.Restore(d.restoreStamina);
            }
            return true;
        }

        /// <summary>Sticks needed for a campfire (Chapter VIII), or pieces of split firewood instead.</summary>
        public const int CampfireSticks = 3, CampfireFirewood = 2;

        /// <summary>Flint (left-click): he chooses what to build the fire of (the user, 2026-11-17: "when you click the flint
        /// you choose whether to make the fire of 2 pieces of firewood, a piece and 2 sticks, or 3 sticks"), in a small
        /// window (<see cref="Mountain.MadeCampfire.LightService"/>). Outdoors in the mountains, not in water, not right
        /// beside another fire. The flint is kept.</summary>
        bool LightCampfire()
        {
            if (!CanLightHere(out string why)) { UIMessageEvent.Show(why); return false; }
            bool any = false;
            foreach (var r in Mountain.MadeCampfire.Recipes) if (CanBuild(r.firewood, r.sticks)) any = true;
            if (!any) { UIMessageEvent.Show("You need wood for a fire: 3 sticks, or 2 pieces of firewood, or a piece and 2 sticks. Gather sticks under the trees."); return false; }
            EventBus.Publish(new World.ServiceRequestedEvent { serviceId = Mountain.MadeCampfire.LightService, at = transform.position });
            return true;
        }

        bool CanLightHere(out string why)
        {
            why = null;
            // the old mine too: it's cold down there, and colder the deeper (the user, 2026-11-17: "let me light a fire in the dungeon")
            bool mine = Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsMine;
            if (Mountain.MountainClimate.Current == null && !mine) why = "There's no need for a fire here.";
            else if (!mine && Mountain.MountainClimate.Sheltered) why = "Not indoors — use the hearth.";
            else if (Wildwood.WildwoodWater.HeroIn) why = "Not standing in the water.";
            else if (Mountain.WarmthSource.Near(transform.position)) why = "There's a fire right here already.";
            return why == null;
        }

        /// <summary>Has he the wood for a fire of this many pieces of firewood and sticks?</summary>
        public bool CanBuild(int firewood, int sticks)
        {
            if (!Services.TryGet(out GameDatabase db)) return false;
            var s = db.FindItem(Mountain.StickPile.SticksItem); var f = db.FindItem(Mountain.EmberfallCrafts.Firewood);
            return (sticks == 0 || (s != null && CountOf(s) >= sticks)) && (firewood == 0 || (f != null && CountOf(f) >= firewood));
        }

        /// <summary>Build and light the fire he chose, in front of him. It burns as long as its wood lasts
        /// (<see cref="Mountain.MadeCampfire.BurnFor"/>).</summary>
        public bool LightCampfireWith(int firewood, int sticks)
        {
            if (!CanLightHere(out string why)) { UIMessageEvent.Show(why); return false; }
            // nor with the fire's place in the water in front of him (the user, 2026-11-19: "I mustn't be able to make a fire in water")
            var spot = transform.position + transform.forward * 1.4f;
            foreach (var w in Wildwood.WildwoodWater.Everything) if (w != null && w.Contains(spot)) { UIMessageEvent.Show("Not in the water. Find dry ground for the fire."); return false; }
            if (!CanBuild(firewood, sticks) || !Services.TryGet(out GameDatabase db)) { UIMessageEvent.Show("You haven't the wood for that fire."); return false; }
            if (sticks > 0 && !RemoveItems(db.FindItem(Mountain.StickPile.SticksItem), sticks)) return false;
            if (firewood > 0 && !RemoveItems(db.FindItem(Mountain.EmberfallCrafts.Firewood), firewood)) return false;
            var at = transform.position + transform.forward * 1.4f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            Mountain.MadeCampfire.Light(at, Mountain.MadeCampfire.BurnFor(firewood, sticks));
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.5f, 0.9f);
            UIMessageEvent.Show(firewood > 0 ? "You strike the flint over the split wood. It catches, and burns steady." : "You strike the flint over the sticks. A flame catches.", new Color(1f, 0.8f, 0.5f));
            OnContentsChanged();
            return true;
        }

        /// <summary>Lantern oil (left-click): one flask into the held lantern (or the emptiest one in the bag) — a minute of
        /// light per click; click again for more.</summary>
        bool Refuel(int index)
        {
            var oil = Bag[index];
            ItemInstance target = null;
            var held = CarriedLight;
            if (held != null && held.Definition.IsOilLamp && held.Durability01 < 0.999f) target = held;
            if (target == null)
                for (int i = 0; i < Bag.Capacity; i++)
                {
                    var b = Bag[i];
                    if (b == null || !b.Definition.IsOilLamp || b.Durability01 >= 0.999f) continue;
                    if (target == null || b.Durability01 < target.Durability01) target = b;
                }
            if (target == null) { UIMessageEvent.Show(held != null && held.Definition.IsOilLamp ? "Your lantern is full." : "No lantern that needs oil."); return false; }
            float perFlask = target.MaxDurability * target.Definition.FlaskSeconds / target.Definition.burnSeconds;
            float room = target.MaxDurability - target.Durability;
            const int flasks = 1;   // one at a time, never the whole stack
            if (!Bag.RemoveAt(index, flasks)) return false;
            target.Refill(perFlask * flasks);
            warnedLow.Remove(target);
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.7f);
            float minutes = target.Durability / target.MaxDurability * target.Definition.burnSeconds / 60f;
            UIMessageEvent.Show("You pour a flask of oil into the " + target.Definition.displayName + " (" + Mathf.RoundToInt(minutes) + " min of light" + (room <= perFlask ? ", full" : "") + ").", new Color(1f, 0.85f, 0.5f));
            OnContentsChanged();
            return true;
        }

        /// <summary>Take the held lantern off to set it on the ground (any scene). Null if not holding an oil lamp.</summary>
        public ItemInstance TakeHeldLantern()
        {
            var it = CarriedLight;
            if (it == null || !it.Definition.IsOilLamp) return null;
            Gear.Remove(it);
            hero.Stats.RemoveModifiersFrom(it);
            OnContentsChanged();
            return it;
        }

        /// <summary>Pick a lantern straight back into the off-hand (whatever was there goes to the bag). False if no room.</summary>
        public bool HoldLantern(ItemInstance it)
        {
            if (it == null) return false;
            var off = Gear[WornSlot.OffHand];
            if (off != null && Bag.FreeSlotsFor(off) < 1) { UIMessageEvent.Warn("Inventory full"); return false; }
            EquipDirect(it);   // whatever was in the off-hand goes back to the bag
            OnContentsChanged();
            return true;
        }

        /// <summary>Refill every refillable drink the hero carries (fountains, wells). Returns how many were topped up.</summary>
        public int RefillDrinks()
        {
            int n = 0;
            foreach (var it in AllItems())
                if (it.Definition.refillable && (it.Durability01 < 0.999f || it.PoisonedWater)) { it.Repair(); it.Tag = null; n++; }   // (clean water rinses a poisoned skin)
            if (n > 0) OnContentsChanged();
            return n;
        }

        /// <summary>Fill every waterskin with poisoned water (Chapter VIII's violet springs): the whole skin is spoiled,
        /// whatever was in it. Returns how many.</summary>
        public int PoisonDrinks()
        {
            int n = 0;
            foreach (var it in AllItems())
                if (it.Definition.refillable && (it.Durability01 < 0.999f || !it.PoisonedWater)) { it.Repair(); it.Tag = ItemInstance.PoisonedTag; n++; }
            if (n > 0) OnContentsChanged();
            return n;
        }

        /// <summary>The rod is in the hero's hands (fishing needs it equipped).</summary>
        public bool HoldingFishingRod => Gear != null && Gear.Weapon != null && Gear.Weapon.Definition.fishingRod;

        public bool HasFishingRod()
        {
            foreach (var it in AllItems()) if (it.Definition.fishingRod) return true;
            return false;
        }

        public bool HasRainHat() { for (int i = 0; i < Equipment.SlotCount; i++) { var g = Gear[(WornSlot)i]; if (g != null && g.Definition.rainHat) return true; } return false; }
        public bool HasRainCoat() { for (int i = 0; i < Equipment.SlotCount; i++) { var g = Gear[(WornSlot)i]; if (g != null && g.Definition.rainCoat) return true; } return false; }
    }
}
