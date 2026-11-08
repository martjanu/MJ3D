using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Talking with the Pit's prisoners (the user, 2026-11-07: "you can't talk to them, a click attacks"). A left click on a
    /// prisoner who isn't out for blood walks the hero over and opens the usual talk panel; the right click still attacks.
    /// What they say is put together on the spot from who they are (temper, what they think of him, what they hold) and
    /// where (the depth, the floor):
    /// <list type="bullet">
    /// <item><b>Talk:</b> a rumour of the depth (the deeper, the more of the woman at the Bottom) and a tip about this floor
    /// (a dangerous floor-mate, the tap, a bed).</item>
    /// <item><b>Deal:</b> give him a portion (they remember it), ask for a bite (the kind, when they have food to spare),
    /// or trade what they hold for something of his.</item>
    /// </list>
    /// The hostile don't talk: a left click on them gets a threat. Old Corvin and Nyx keep their own talks.
    /// </summary>
    public static class PitTalk
    {
        public static PitPrisoner Current { get; private set; }

        static DialogueGraph graph;
        static DialogueNode root, chat, deal, reply;

        const string Chat = "pit_talk_chat", Deal = "pit_talk_deal", Give = "pit_talk_give", Ask = "pit_talk_ask", Trade = "pit_talk_trade", RopeDeal = "pit_talk_rope";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; graph = null; said.Clear(); }

        static PitManager M => PitManager.Current;
        static PitData D => M != null && M.World != null ? M.World.Data : null;

        /// <summary>Open a talk with <paramref name="p"/> (he's already beside them).</summary>
        public static void Talk(PitPrisoner p)
        {
            if (p == null || !p.Alive || M == null) return;
            if (p.Hostile) { p.Bark(Pick(Threats)); return; }
            if (DialogueWindow.IsOpen) return;
            Register();
            Build(p);
            Current = p;
            EventBus.Publish(new TalkToEvent
            {
                who = p.transform, name = "Prisoner", title = TitleOf(p), voiceKey = p.Data.id, graph = graph,
                talking = on => { if (p != null) p.Talking = on; if (!on && Current == p) Current = null; }
            });
        }

        static string TitleOf(PitPrisoner p)
        {
            string mood = p.Data.favour >= 3 ? "friendly to you" : p.Data.favour <= -3 ? "hates you" : p.Data.temper == 0 ? "quiet" : p.Data.temper == 1 ? "wary" : "hard-eyed";
            string state = p.Data.satiety < 0.25f ? ", starving" : p.Data.poison > 0.3f ? ", sick" : "";
            return "Floor " + p.Data.floor + " · " + mood + state;
        }

        static void Register()
        {
            DialogueActions.Register(Chat, OnChat);
            DialogueActions.Register(Deal, OnDeal);
            DialogueActions.Register(Give, OnGive);
            DialogueActions.Register(Ask, OnAsk);
            DialogueActions.Register(Trade, OnTrade);
            DialogueActions.Register(RopeDeal, OnRope);
        }

        static DialogueChoice Ch(string text, string next, string action = null) => new DialogueChoice
        {
            text = text, next = next, conditions = new DialogueCondition[0],
            effects = action == null ? new DialogueEffect[0] : new[] { new DialogueEffect { kind = EffectKind.Custom, key = action } },
        };

        static DialogueNode Node(string id, bool entry = false) => new DialogueNode { id = id, entry = entry, entryConditions = new DialogueCondition[0], onEnter = new DialogueEffect[0], choices = new DialogueChoice[0] };

        static void Build(PitPrisoner p)
        {
            if (graph == null) { graph = ScriptableObject.CreateInstance<DialogueGraph>(); graph.hideFlags = HideFlags.DontSave; graph.id = "dlg_pit_prisoner"; }
            root = Node("root", true); chat = Node("chat"); deal = Node("deal"); reply = Node("reply");
            graph.nodes = new[] { root, chat, deal, reply };
            root.line = Greeting(p);
            root.choices = new[] { Ch("What's it like down here?", "chat", Chat), Ch("Let's deal.", "deal", Deal), Ch("Farewell.", null) };
            chat.choices = new[] { Ch("Go on.", "chat", Chat), Ch("Something else.", "root"), Ch("Farewell.", null) };   // (their own lines in turn, backlog 58)
            reply.choices = new[] { Ch("Something else.", "root"), Ch("Farewell.", null) };
        }

        // ------------------------------------------------------------------ talk

        /// <summary>How far through their own lines each prisoner is (this session).</summary>
        static readonly Dictionary<string, int> said = new Dictionary<string, int>();

        static void OnChat()
        {
            var p = Current; if (p == null || M == null) return;
            // their own 2–4 lines first, in turn (why they're here, then the Pit, Nyx, the Bottom, the Crown; backlog 58),
            // then the rumours and tips of the depth
            var own = PitLines.Of(M.World, p.Data);
            said.TryGetValue(p.Data.id, out int n);
            said[p.Data.id] = n + 1;
            if (n < own.Count) { chat.line = own[n]; return; }
            string rumour = Rumour(p), tip = Tip(p);
            var season = M.World.SeasonOf(M.World.Data.day);
            if (season != PitWorld.Season.Normal && Random.value < 0.35f)
                rumour = season == PitWorld.Season.Lean ? Pick(new[] { "Lean days. Someone up there is punishing someone.", "The slab's been light for days. People get ideas when it's light." })
                                                       : Pick(new[] { "Fat days. Eat now. It never lasts.", "The slab's heavy this week. Even down here, some crumbs." });
            chat.line = tip != null && Random.value < 0.6f ? rumour + " " + tip : rumour;
        }

        static string Greeting(PitPrisoner p)
        {
            var d = p.Data;
            if (d.favour >= 3) return Pick(new[] { "You again. Sit, if you like. You've been fair with me.", "Ah. The one who shares. What is it?" });
            if (d.favour <= -3) return Pick(new[] { "You've got some nerve, talking to me.", "Say it and go." });
            if (d.satiety < 0.25f) return Pick(new[] { "...Got anything? Anything at all?", "Can't think. Too hungry. What?" });
            switch (d.temper)
            {
                case 0: return Pick(new[] { "Easy. Nobody's grabbing at you here.", "Another face. Sit down before you fall down.", "You look new. It shows." });
                case 1: return Pick(new[] { "What do you want?", "Keep your hands where I see them. Talk.", "Hm." });
                default: return Pick(new[] { "Talking costs, down here.", "You've got two minutes and my patience.", "Careful what you ask for." });
            }
        }

        /// <summary>A rumour of the depth: the deeper, the more of the woman at the Bottom and the way out.</summary>
        static string Rumour(PitPrisoner p)
        {
            int f = p.Data.floor;
            var w = M.World;
            float bottomTalk = Mathf.Clamp01(f / (float)w.Bottom);   // 1 near the Bottom
            if (Random.value < 0.15f + 0.6f * bottomTalk) return Pick(BottomRumours[Mathf.Min(BottomRumours.Length - 1, (int)(bottomTalk * BottomRumours.Length))]);
            switch (w.Zone(f))
            {
                case PitZone.Ledge: return Pick(LedgeRumours);
                case PitZone.Drip: return Pick(DripRumours);
                case PitZone.Rot: return Pick(RotRumours);
                default: return Pick(HungryRumours);
            }
        }

        /// <summary>Something about this floor or the next: a floor-mate to fear, the tap, a bed.</summary>
        static string Tip(PitPrisoner p)
        {
            var w = M.World; int f = p.Data.floor;
            foreach (var other in PitPrisoner.Present)
                if (other != null && other != p && other.Alive && other.Data.floor == f && (other.Data.reaction == (int)Reaction.Attacks || other.Data.sadist))
                    return Pick(new[] { "And watch the one by the far wall. Don't sleep near them.", "Don't turn your back on that one over there. I mean it." });
            if (w.HasTap(f)) return "The pipe here gives water. Bitter. Drink it anyway, a little.";
            if (w.HasBed(f)) return "There's a bed on this floor. Whoever holds it, sleeps. Mind that.";
            if (f < w.Bottom - 1 && w.HasTap(f + 1)) return "One floor down there's a pipe that drips water, they say.";
            if (f < w.Bottom - 1 && w.HasBed(f + 1)) return "Floor below has a real bed. Lucky them.";
            return null;
        }

        // ------------------------------------------------------------------ deals

        /// <summary>The deal node: up to two offers that make sense now, and "never mind".</summary>
        static void OnDeal()
        {
            var p = Current; var d = D; if (p == null || d == null) return;
            var offers = new List<DialogueChoice>();
            var food = HeroFood(d);
            if (food.HasValue) offers.Add(Ch("Here. Eat something. (give a portion of " + PitItems.Name(PitItems.At(d, food.Value).id) + ")", "reply", Give));
            // their rope, from the kind (or one who likes him) for two portions (2026-11-07, the user)
            if (RopeFor(p, d, out var pay)) offers.Add(Ch("Your rope for two portions of my " + PitItems.Name(PitItems.At(d, pay).id) + "?", "reply", RopeDeal));
            if (!string.IsNullOrEmpty(p.Data.offHand) && TradeFor(p, d, out var mine))
            {
                bool dear = PitItems.IsWeapon(p.Data.offHand) || p.Data.offHand == PitWorld.PotLid || p.Data.temper == 2;
                bool foodPaid = PitItems.UseOf(PitItems.At(d, mine).id) == PitUse.Eat;
                var main = PitItems.At(d, HandPlace.Main);
                string swap = PitItems.IsWeapon(p.Data.offHand) && !PitItems.IsEmpty(main) && PitItems.IsWeapon(main.id) ? " and my " + PitItems.Name(main.id) : "";
                offers.Add(Ch("Your " + PitItems.Name(p.Data.offHand) + " for " + (dear && foodPaid ? "two portions of " : "") + "my " + PitItems.Name(PitItems.At(d, mine).id) + swap + "?", "reply", Trade));
            }
            if (offers.Count < 2 && PitWorld.IsFood(p.Data.offHand)) offers.Add(Ch("Could you spare a bite?", "reply", Ask));
            if (offers.Count > 2) offers.RemoveRange(2, offers.Count - 2);   // the window shows three choices
            offers.Add(Ch("Never mind.", "root"));
            deal.choices = offers.ToArray();
            deal.line = offers.Count > 1 ? Pick(new[] { "Go on, then.", "What've you got?", "Let's hear it." })
                                         : "You've got nothing I want, and I've nothing to spare.";
        }

        /// <summary>A rope to be had: they own one, they're kind (or like him), and he has two portions of food in one place.</summary>
        static bool RopeFor(PitPrisoner p, PitData d, out HandPlace pay)
        {
            pay = HandPlace.Main;
            if (!p.Data.rope || !(p.Data.temper == 0 || (p.Data.temper == 1 && p.Data.favour >= 2))) return false;
            foreach (var place in PitItems.HandsFirst)
            {
                var h = PitItems.At(d, place);
                if (!PitItems.IsEmpty(h) && PitItems.UseOf(h.id) == PitUse.Eat && h.id != PitItems.Corpse && h.portions >= 2f - 0.001f) { pay = place; return true; }
            }
            return false;
        }

        static void OnRope()
        {
            var p = Current; var d = D; if (p == null || d == null) return;
            if (!RopeFor(p, d, out var pay)) { reply.line = "No. Changed my mind."; return; }
            var h = PitItems.At(d, pay);
            h.portions -= 2f;
            if (h.portions <= 0.001f) PitItems.Drop(d, pay);
            var got = PitItems.Take(d, new DishData { id = PitItems.Rope, portions = 1f, sector = -1 }, PitItems.HandsFirst);
            if (got == null)
            {
                PitItems.Take(d, new DishData { id = h.id, portions = 2f, poison = h.poison, sector = -1 }, PitItems.HandsFirst, true);
                reply.line = "And carry it where? Your hands are full.";
                M.HandsChanged();
                return;
            }
            p.Data.rope = false;
            p.Data.satiety = Mathf.Min(1f, p.Data.satiety + 2f * M.World.Tuning.portionSatiety);
            p.Data.favour += 1;
            M.HandsChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            reply.line = Pick(new[] { "It held me once. May it hold you.", "Mind the hook. It bites." });
        }

        /// <summary>The first place holding food (a dish, not a corpse's meat unless that's all there is).</summary>
        static HandPlace? HeroFood(PitData d)
        {
            HandPlace? meat = null;
            foreach (var place in PitItems.HandsFirst)
            {
                var h = PitItems.At(d, place);
                if (PitItems.IsEmpty(h) || PitItems.UseOf(h.id) != PitUse.Eat) continue;
                if (h.id == PitItems.Corpse || h.id == PitItems.BlindFish) { if (meat == null) meat = place; continue; }
                return place;
            }
            return meat;
        }

        static void OnGive()
        {
            var p = Current; var d = D; if (p == null || d == null) return;
            var place = HeroFood(d);
            if (!place.HasValue) { reply.line = "...You've got nothing to give."; return; }
            var h = PitItems.At(d, place.Value);
            float poison = h.poison;
            h.portions -= 1f;
            if (h.portions <= 0.001f) PitItems.Drop(d, place.Value);
            M.HandsChanged();
            p.Data.satiety = Mathf.Min(1f, p.Data.satiety + M.World.Tuning.portionSatiety);
            p.Data.poison = Mathf.Min(1f, p.Data.poison + poison);
            p.Data.favour += p.Data.temper == 2 ? 1 : 2;
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            switch (p.Data.temper)
            {
                case 0: reply.line = Pick(new[] { "...Thank you. I won't forget it.", "You didn't have to. Thank you." }); break;
                case 1: reply.line = Pick(new[] { "Huh. Thanks.", "...I'll remember that." }); break;
                default: reply.line = Pick(new[] { "Soft. That'll get you killed. ...Thanks.", "Hm. Don't expect the same." }); break;
            }
        }

        static void OnAsk()
        {
            var p = Current; var d = D; if (p == null || d == null) return;
            bool spare = PitWorld.IsFood(p.Data.offHand) && p.Data.satiety > 0.5f
                         && (p.Data.temper == 0 || (p.Data.temper == 1 && p.Data.favour >= 2) || p.Data.favour >= 4);
            if (!spare) { reply.line = p.Data.temper == 2 ? "Beg somewhere else." : Pick(new[] { "I need it more than you.", "Sorry. Not today." }); return; }
            var got = PitItems.Take(d, new DishData { id = p.Data.offHand, portions = 1f, sector = -1 });
            if (got == null) { reply.line = "And put it where? Your hands are full."; return; }
            PitWorld.TakeOff(p.Data);
            M.HandsChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            reply.line = Pick(new[] { "Here. Don't tell the others.", "Take it. Pay it back one day." });
        }

        /// <summary>What the prisoner wants for what they hold: food for anything that isn't food; for food, water or a
        /// cure. The cruel want two portions for one thing.</summary>
        static bool TradeFor(PitPrisoner p, PitData d, out HandPlace mine)
        {
            mine = HandPlace.Main;
            string theirs = p.Data.offHand;
            if (string.IsNullOrEmpty(theirs)) return false;
            // a spare weapon or a pot lid goes for two portions of food (2026-11-07, the user: weapons by trade)
            if (PitItems.IsWeapon(theirs) || theirs == PitWorld.PotLid)
            {
                foreach (var place in PitItems.HandsFirst)
                {
                    var h = PitItems.At(d, place);
                    if (!PitItems.IsEmpty(h) && PitItems.UseOf(h.id) == PitUse.Eat && h.id != PitItems.Corpse && h.portions >= 2f - 0.001f) { mine = place; return true; }
                }
                return false;
            }
            bool theirsFood = PitWorld.IsFood(theirs);
            foreach (var place in PitItems.HandsFirst)
            {
                var h = PitItems.At(d, place);
                if (PitItems.IsEmpty(h) || h.id == theirs || PitItems.IsWeapon(h.id) || h.id == PitItems.Rope) continue;
                var use = PitItems.UseOf(h.id);
                bool wanted = theirsFood ? use == PitUse.Drink || use == PitUse.Antidote || use == PitUse.Heal : use == PitUse.Eat && h.id != PitItems.Corpse;
                if (!wanted) continue;
                if (p.Data.temper == 2 && use == PitUse.Eat && h.portions < 2f - 0.001f) continue;
                mine = place; return true;
            }
            return false;
        }

        static void OnTrade()
        {
            var p = Current; var d = D; if (p == null || d == null) return;
            if (!TradeFor(p, d, out var mine)) { reply.line = "No. Changed my mind."; return; }
            var h = PitItems.At(d, mine);
            string given = h.id;
            bool dear = PitItems.IsWeapon(p.Data.offHand) || p.Data.offHand == PitWorld.PotLid;
            float cost = PitItems.UseOf(h.id) == PitUse.Eat && (p.Data.temper == 2 || dear) ? 2f : PitItems.TakeAmount(h);
            float poison = h.poison;
            // a weapon only goes in the main hand: the one he holds there now goes to them (they keep it as their spare)
            string oldWeapon = null;
            if (PitItems.IsWeapon(p.Data.offHand))
            {
                var main = PitItems.At(d, HandPlace.Main);
                if (!PitItems.IsEmpty(main) && PitItems.IsWeapon(main.id)) oldWeapon = main.id;
                else if (!PitItems.IsEmpty(main) && mine != HandPlace.Main) { reply.line = "Your hand's full. Empty it and we'll talk."; return; }
            }
            h.portions -= Mathf.Min(cost, h.portions);
            if (h.portions <= 0.001f) PitItems.Drop(d, mine);
            if (oldWeapon != null) PitItems.Drop(d, HandPlace.Main);
            var got = PitItems.Take(d, new DishData { id = p.Data.offHand, portions = 1f, sector = -1 });
            if (got == null)
            {
                // no room for theirs after all: undo
                PitItems.Take(d, new DishData { id = given, portions = cost, poison = poison, sector = -1 }, true);
                if (oldWeapon != null) PitItems.Take(d, new DishData { id = oldWeapon, portions = 1f, sector = -1 });
                reply.line = "Your hands are full. Come back when they aren't.";
                M.HandsChanged();
                return;
            }
            if (PitItems.UseOf(given) == PitUse.Eat) p.Data.satiety = Mathf.Min(1f, p.Data.satiety + M.World.Tuning.portionSatiety);
            PitWorld.TakeOff(p.Data);   // one of theirs to him
            if (oldWeapon != null) PitWorld.AddOff(p.Data, oldWeapon);
            else if (PitItems.UseOf(given) != PitUse.Eat)
            {
                // into an empty hand, or onto the same; with their hand still full of something else they use it there and then
                if (string.IsNullOrEmpty(p.Data.offHand) || (p.Data.offHand == given && PitWorld.OffCount(p.Data) < 4)) PitWorld.AddOff(p.Data, given);
                else if (PitWorld.IsCure(given)) p.Data.poison = Mathf.Max(0f, p.Data.poison - M.World.CureOf(given));
                else if (given == PitWorld.HealPotion) p.Data.health = Mathf.Min(1f, p.Data.health + M.World.Tuning.potionHeal);
            }
            p.Data.favour += 1;
            M.HandsChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup);
            reply.line = Pick(new[] { "Done. Pleasure.", "Fair enough.", "Deal. Don't come crying." });
        }

        // ------------------------------------------------------------------ lines

        static string Pick(string[] a) => a[Random.Range(0, a.Length)];

        static readonly string[] Threats = { "Come closer and find out.", "One more step.", "Talk? I'll talk with my hands." };

        static readonly string[] LedgeRumours =
        {
            "Up here we eat first. That's the only luck there is.",
            "The slab comes at first grey. Eat what you can, take what you can carry.",
            "Every floor down, there's less on the slab. Every floor down, the people are worse.",
            "The ones above us don't share. Why would they? We don't either.",
        };
        static readonly string[] DripRumours =
        {
            "It drips down here. Some of it's water. Don't ask about the rest.",
            "The rats come out when the slab's gone. Bite back.",
            "Below the thirties they stop counting the days.",
            "Had a friend two floors down. Haven't heard him in a week.",
        };
        static readonly string[] RotRumours =
        {
            "The meat on the slab's mostly bones by the time it gets here.",
            "Down in the forties they eat whoever stops moving.",
            "Centipedes in the cracks. Their bite burns for days.",
            "You can smell the floors below before you see them.",
        };
        static readonly string[] HungryRumours =
        {
            "Nothing reaches us. Nothing. We live on what crawls.",
            "The bats are worse than the people. The people are worse than the bats.",
            "Why are you still alive? What are you eating?",
            "Don't sleep. Don't sleep. They wait for you to sleep.",
        };
        /// <summary>The Bottom, from hearsay to almost certain, the deeper it's told.</summary>
        static readonly string[][] BottomRumours =
        {
            new[] { "They say there's something at the very bottom. A floor with no number.", "Nobody who goes down comes back up. Nobody but the slab." },
            new[] { "Someone lives at the bottom. A woman, they say. Been there for years.", "The slab still goes all the way down. For who?" },
            new[] { "There's a woman at the bottom. Eyes like a cat's. She knows a way out, they say.", "I heard her once, at night. Singing. From all the way down." },
            new[] { "She's down there. Starving, poisoned, and still alive. That's not luck. That's stubborn.", "If you're going to the bottom, take clean food. She'll need it." },
        };
    }
}
