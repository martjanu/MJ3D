using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Pit
{
    /// <summary>
    /// The Pit's stand-in for the inventory: two hands and two pockets (the user, 2026-11-06; the old panel bottom left is
    /// gone). The hands are the C window's Weapon and Off-hand slots, the pockets the two quick slots (keys 1 / 2 use
    /// them): click uses a thing (eat, drink, read), right click puts it down, drag moves it (<see cref="HandsOverride"/>).
    /// While the platform is within reach, a button to jump onto it — and, riding, to step off at the floor it waits at.
    /// </summary>
    public class PitHandsHud : MonoBehaviour, IHands
    {
        PitManager manager;
        Button board, sleep, speed;
        Text speedText, ropesText;
        Text boardText;

        public static PitHandsHud Make(PitManager m)
        {
            var hud = FindFirstObjectByType<HUD>();
            if (hud == null) return null;
            var h = new GameObject("Pit Hands").AddComponent<PitHandsHud>();
            h.transform.SetParent(hud.Canvas.transform, false);
            h.manager = m;
            h.Build();
            HandsOverride.Set(h);
            return h;
        }

        void Build()
        {
            board = UIFactory.Button("Board", transform, "Jump onto the platform", 15, OnBoard);
            var br = (RectTransform)board.transform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f); br.pivot = new Vector2(0.5f, 0f);
            br.anchoredPosition = new Vector2(0f, 150f); br.sizeDelta = new Vector2(260f, 36f);
            boardText = board.GetComponentInChildren<Text>();
            board.gameObject.SetActive(false);
            // sleep where he stands (the user, 2026-11-07: tiredness builds in the Pit; a bed rests best, the stone less)
            sleep = UIFactory.Button("Sleep", transform, "Sleep on the floor", 15, () => manager.SleepOnFloor());
            var sr = (RectTransform)sleep.transform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0f); sr.pivot = new Vector2(0.5f, 0f);
            sr.anchoredPosition = new Vector2(0f, 150f); sr.sizeDelta = new Vector2(220f, 32f);
            sleep.gameObject.SetActive(false);
            // the time speed, top right under the clock (2026-11-07, the user: ×1 ×2 ×3 ×5, one button, each click the next)
            speed = UIFactory.Button("Time Speed", transform, "Time ×1", 15, () => { Core.GameSpeed.Next(); ShowSpeed(); });
            speed.transform.SetParent(transform.parent, false);   // on the HUD's own canvas: this one sits in the middle of the screen
            var pr = (RectTransform)speed.transform;
            pr.anchorMin = pr.anchorMax = new Vector2(1f, 1f); pr.pivot = new Vector2(1f, 1f);
            pr.anchoredPosition = new Vector2(-24f, -128f); pr.sizeDelta = new Vector2(110f, 30f);
            speedText = speed.GetComponentInChildren<Text>();
            // where his ropes hang, while he holds none (2026-11-08, the user)
            ropesText = UIFactory.Text("Ropes", transform.parent, "", 14, new Color(0.8f, 0.72f, 0.55f), TextAnchor.UpperRight);
            var rr = ropesText.rectTransform;
            rr.anchorMin = rr.anchorMax = new Vector2(1f, 1f); rr.pivot = new Vector2(1f, 1f);
            rr.anchoredPosition = new Vector2(-24f, -164f); rr.sizeDelta = new Vector2(420f, 22f);
            ShowSpeed();
        }

        void ShowSpeed() { if (speedText != null) speedText.text = "Time ×" + Core.GameSpeed.Factor; }

        void OnDestroy() { HandsOverride.Clear(this); if (speed != null) Destroy(speed.gameObject); if (ropesText != null) Destroy(ropesText.gameObject); }

        void Update()
        {
            // the HUD outlives the Pit: once it's left (or a new Pit made its own), this one goes
            if (manager == null || manager.World == null || HandsOverride.Current != (IHands)this) { Destroy(gameObject); return; }
            bool canBoard = manager.CanBoard, canLeave = manager.CanStepOff;
            board.gameObject.SetActive(canBoard || canLeave);
            if (canBoard || canLeave) boardText.text = canBoard ? "Jump onto the platform" : "Step off here";
            // the sleep button only once he's tired enough to want it, and never in the board button's place
            var surv = Hero.Current != null ? Hero.Current.GetComponent<Survival.HeroSurvival>() : null;
            sleep.gameObject.SetActive(!canBoard && !canLeave && surv != null && surv.Needs.Fatigue >= 0.35f && manager.CanSleepHere);
            ShowSpeed();   // (it goes back to ×1 by itself after sleep, a death, the gas)
            string ropes = manager.RopesLine(); ropesText.text = ropes ?? "";
            if (GameInput.QuickUsePressed(0)) Use(HandPlace.Pocket1);
            if (GameInput.QuickUsePressed(1)) Use(HandPlace.Pocket2);
            if (GameInput.InventoryPressed) UIMessageEvent.Show("No pack. Two hands and two pockets — open your character (C) to see the hands.", new Color(0.8f, 0.75f, 0.65f));
        }

        void OnBoard()
        {
            if (manager.CanBoard) manager.Board(Hero.Current);
            else if (manager.CanStepOff) manager.StepOffNearest();
        }

        // ---------------- IHands ----------------

        public ItemInstance Shown(HandPlace p) => manager != null && manager.World != null ? PitThings.Shown(PitItems.At(manager.World.Data, p)) : null;

        public void Use(HandPlace p)
        {
            var hero = Hero.Current;
            if (manager == null || manager.World == null) return;
            var d = manager.World.Data;
            var h = PitItems.At(d, p);
            if (hero == null || PitItems.IsEmpty(h) || PitHero.Busy) return;
            var use = PitItems.UseOf(h.id);
            if (use == PitUse.Weapon) return;   // held, not used up (it's his weapon)
            if (use == PitUse.Rope) { manager.HookRope(p); return; }   // the first of its three steps
            string why = PitHero.CantUse(hero, h.id);
            if (why != null) { if (why.Length > 0) UIMessageEvent.Warn(why); return; }
            bool One()
            {
                var u = PitItems.UseOne(d, p, out string id, out float poison);
                if (u == PitUse.None) return false;
                PitHero.Apply(hero, u, id, poison, manager.World.Tuning);
                manager.HandsChanged();
                return true;
            }
            if (use == PitUse.Eat || use == PitUse.Drink) manager.StartCoroutine(PitHero.Consume(hero, One));
            else One();
        }

        public void PutDown(HandPlace p) { if (manager != null) manager.PutDown(p); }

        public void Move(HandPlace from, HandPlace to)
        {
            if (manager == null || manager.World == null || PitHero.Busy) return;
            var a = PitItems.At(manager.World.Data, from);
            if (PitItems.Move(manager.World.Data, from, to)) { Audio.AudioDirector.Play(Audio.SfxKind.Pickup); manager.HandsChanged(); }
            else if (!PitItems.IsEmpty(a)) UIMessageEvent.Warn("A weapon stays in your main hand.");
        }
    }
}
