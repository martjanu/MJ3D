using System.Collections;
using System.Collections.Generic;
using Ashvale.City;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The table screen at Bones (<see cref="BonesGame"/>; the story doc: "a full-screen table view like poker games"):
    /// the camera over your shoulder, the people sitting round the felt, real dice thrown onto it and landing on the
    /// throw the code chose, each total big above them, the stakes as coin piles, and the buttons. At someone else's
    /// table you play the house's dealer; at your own you are the house and the gamblers sit down one by one, each in
    /// their own way (the cautious merchant folds a lot, the drunk sailor always raises, the noble bets big). Stand up to
    /// return to the den.
    /// </summary>
    public class BonesTableWindow : MonoBehaviour
    {
        static BonesTableWindow current;
        public static bool IsOpen => current != null;

        BonesTable table;
        Camera cam;
        Canvas canvas;
        readonly List<GameObject> props = new List<GameObject>();
        readonly List<Canvas> hidden = new List<Canvas>();
        readonly List<Renderer> heroHidden = new List<Renderer>();
        Text big, info, money;
        readonly List<Button> buttons = new List<Button>();
        Transform heroSeatedFrom; Vector3 heroBack; float heroYaw;
        readonly System.Random rng = new System.Random();
        int stake = 10, pot = 100;
        bool busy;
        Gambler sitting; int roundsLeft;
        GameObject sitterVis;

        struct Gambler { public string name, look, manner; public int min, max; }
        static readonly Gambler[] Gamblers =
        {
            new Gambler { name = "Cautious Pell Ruddock", look = "merchant", manner = "cautious", min = 5, max = 20 },
            new Gambler { name = "Corky the Drunk Sailor", look = "sailor", manner = "reckless", min = 10, max = 40 },
            new Gambler { name = "Lord Aubrey Fane", look = "noble_m", manner = "rich", min = 60, max = 200 },
            new Gambler { name = "Nan Whistle", look = "commoner_f", manner = "steady", min = 8, max = 30 },
            new Gambler { name = "One-Eyed Brack", look = "rogue_m", manner = "reckless", min = 15, max = 60 },
        };

        HeroInventory Inv => Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
        int Gold => Inv != null ? Inv.Bag.Gold : 0;

        public static void Show(BonesTable t)
        {
            if (current != null || t == null || Hero.Current == null) return;
            var go = new GameObject("Bones Table Screen");
            current = go.AddComponent<BonesTableWindow>();
            current.table = t;
            current.Open();
        }

        public static void CloseNow() { if (current != null) current.Close(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        // ---------------------------------------------------------------- open and close

        void Open()
        {
            VellmarkStory.Mark(BonesGame.VisitedFlag);
            var hero = Hero.Current;
            GameInput.GameplayBlocked = true;
            hero.Movement.Stop(); hero.Movement.AcceptInput = false;
            // you sit down in seat 0
            var seat = table.seats[0];
            heroBack = hero.transform.position; heroYaw = hero.transform.eulerAngles.y;
            if (hero.Movement.Agent != null) hero.Movement.Agent.enabled = false;
            hero.transform.SetPositionAndRotation(seat.position, seat.rotation);
            AnimCue.Fire(hero.transform, "Sit");
            // the camera looks over his seat: his own big head would fill the screen, so he steps out of the picture
            foreach (var r in hero.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; heroHidden.Add(r); }
            // the people round the felt
            if (!table.ownTable) Sitter(table.dealerLook, table.seats[2], table.dealerName);
            int others = rng.Next(0, 3);
            string[] looks = { "commoner_m", "sailor", "rogue_f", "beggar", "merchant" };
            for (int i = 0; i < others; i++) Sitter(looks[rng.Next(looks.Length)], table.seats[i == 0 ? 1 : 3], null);
            // the camera over your shoulder; the HUD steps aside
            cam = new GameObject("Bones Camera").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.transform.SetPositionAndRotation(table.camPoint.position, table.camPoint.rotation);
            cam.fieldOfView = 44f; cam.nearClipPlane = 0.05f;
            var main = Camera.main; if (main != null) { cam.depth = main.depth + 5f; cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor; }
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.enabled && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.enabled = false; hidden.Add(c); }
            Build();
            if (table.ownTable) SetUpOwn(); else Bet();
        }

        void Close()
        {
            if (current != this) return;
            current = null;
            StopAllCoroutines();
            if (table != null && table.ownTable && pot > 0 && ownOpen) { Inv?.Bag.AddGold(pot, false); }   // your pot comes home with you
            foreach (var c in hidden) if (c != null) c.enabled = true;
            foreach (var r in heroHidden) if (r != null) r.enabled = true;
            foreach (var p in props) if (p != null) Destroy(p);
            if (sitterVis != null) Destroy(sitterVis);
            var hero = Hero.Current;
            if (hero != null)
            {
                hero.transform.position = heroBack; hero.transform.rotation = Quaternion.Euler(0f, heroYaw, 0f);
                if (hero.Movement.Agent != null) { hero.Movement.Agent.enabled = true; hero.Movement.Agent.Warp(heroBack); }
                var a = hero.GetComponentInChildren<Animator>(); if (a != null) a.Rebind();
                hero.Movement.AcceptInput = true;
            }
            GameInput.GameplayBlocked = false;
            Destroy(gameObject);
        }

        void Update()
        {
            if (Keyboard() && !busy) Close();
        }

        static bool Keyboard() => UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;

        GameObject Sitter(string look, Transform seat, string name)
        {
            var prefab = Resources.Load<GameObject>("Visuals/V5_" + look);
            if (prefab == null || seat == null) return null;
            var v = Instantiate(prefab, seat.position, seat.rotation);
            v.name = name ?? "Gambler";
            AnimCue.Fire(v.transform, "Sit");
            props.Add(v);
            return v;
        }

        // ---------------------------------------------------------------- the screen

        void Build()
        {
            canvas = MenuStyle.CreateCanvas("Bones Table", 900, transform);
            big = UIFactory.Text("Big", canvas.transform, "", 54, MenuStyle.Gold, TextAnchor.MiddleCenter);
            big.supportRichText = true; big.horizontalOverflow = HorizontalWrapMode.Overflow;
            var br = big.rectTransform; br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f); br.pivot = new Vector2(0.5f, 1f); br.anchoredPosition = new Vector2(0f, -40f); br.sizeDelta = new Vector2(1400f, 150f);
            var panel = UIFactory.Image("Panel", canvas.transform, new Color(0.04f, 0.035f, 0.03f, 0.86f), true);
            var pr = panel.rectTransform; pr.anchorMin = new Vector2(0.5f, 0f); pr.anchorMax = new Vector2(0.5f, 0f); pr.pivot = new Vector2(0.5f, 0f); pr.anchoredPosition = new Vector2(0f, 20f); pr.sizeDelta = new Vector2(1260f, 190f);
            MenuStyle.Frame(pr, 0.5f);
            info = UIFactory.Text("Info", panel.transform, "", 22, MenuStyle.TextBright, TextAnchor.UpperLeft);
            info.supportRichText = true; info.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(info.rectTransform, 24f, 14f, 800f, 92f);
            money = UIFactory.Text("Money", panel.transform, "", 22, MenuStyle.Gold, TextAnchor.UpperRight);
            UIFactory.TopLeft(money.rectTransform, 840f, 14f, 396f, 34f);
        }

        void Buttons(params (string label, System.Action act)[] list)
        {
            foreach (var b in buttons) if (b != null) Destroy(b.gameObject);
            buttons.Clear();
            var panel = canvas.transform.Find("Panel");
            float x = 24f;
            foreach (var (label, act) in list)
            {
                var b = UIFactory.Button(label, panel, label, 20, () => { if (!busy) act(); });
                float w = Mathf.Max(110f, label.Length * 13f + 40f);
                UIFactory.TopLeft((RectTransform)b.transform, x, 112f, w, 56f);
                x += w + 12f;
                buttons.Add(b);
            }
        }

        void Money() => money.text = table.ownTable ? "Pot: " + pot + " g   ·   Purse: " + Gold + " g" : "Stake: " + stake + " g   ·   Purse: " + Gold + " g";

        // ---------------------------------------------------------------- at someone else's table

        void Bet()
        {
            stake = Mathf.Clamp(stake, BonesGame.MinStake, Mathf.Max(BonesGame.MinStake, Mathf.Min(BonesGame.MaxStake, Gold)));
            big.text = "";
            info.text = "Set your stake (" + BonesGame.MinStake + "–" + BonesGame.MaxStake + " g) and throw. Higher total wins; <b>a tie goes to the house</b>. After your throw: raise (double), stay, or fold (lose half).";
            Money();
            Buttons(("−50", () => Stake(-50)), ("−10", () => Stake(-10)), ("−1", () => Stake(-1)), ("+1", () => Stake(1)), ("+10", () => Stake(10)), ("+50", () => Stake(50)),
                    ("Throw!", () => StartCoroutine(GuestRound())), ("Stand up", Close));
        }

        void Stake(int d) { stake = Mathf.Clamp(stake + d, BonesGame.MinStake, Mathf.Max(BonesGame.MinStake, Mathf.Min(BonesGame.MaxStake, Gold))); Money(); Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.35f, 1.4f); }

        IEnumerator GuestRound()
        {
            if (Gold < stake) { info.text = "<color=#E0796A>You haven't got " + stake + " gold.</color>"; yield break; }
            busy = true; Buttons();
            var pile = Coins(table.seats[0], stake);
            int a = BonesGame.Die(rng), b = BonesGame.Die(rng);
            AnimCue.Fire(Hero.Current.transform, "Interact");
            yield return Throw(table.seats[0], a, b);
            int you = a + b;
            big.text = "You: " + you;
            info.text = "You threw <b>" + you + "</b>. Raise (stake " + stake * 2 + " g), stay (" + stake + " g), or fold (lose " + Mathf.CeilToInt(stake / 2f) + " g)?";
            busy = false;
            int choice = -1;
            var opts = new List<(string, System.Action)> { ("Stay", () => choice = 0), ("Fold", () => choice = 2) };
            if (Gold >= stake * 2) opts.Insert(0, ("Raise", () => choice = 1));
            Buttons(opts.ToArray());
            while (choice < 0) yield return null;
            busy = true; Buttons();
            int result;
            if (choice == 2) { result = BonesGame.Payout(stake, false, true, false); big.text = "You fold."; yield return new WaitForSecondsRealtime(0.6f); }
            else
            {
                if (choice == 1) Coins(table.seats[0], stake);
                int c = BonesGame.Die(rng), d = BonesGame.Die(rng);
                yield return Throw(table.seats[2], c, d);
                int house = c + d;
                bool win = BonesGame.GamblerWins(you, house);
                result = BonesGame.Payout(stake, choice == 1, false, win);
                big.text = "You: " + you + "   ·   House: " + house;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Settle(result, pile);
            BonesGame.Played();
            yield return new WaitForSecondsRealtime(2.2f);
            ClearDice();
            busy = false;
            Bet();
        }

        void Settle(int result, GameObject pile)
        {
            var inv = Inv;
            if (result > 0) { inv?.Bag.AddGold(result, false); big.text += "\n<size=40><color=#FFD75A>YOU WIN " + result + " GOLD</color></size>"; Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.9f); Cheer(true); }
            else { inv?.Bag.SpendGold(Mathf.Min(-result, Gold)); big.text += "\n<size=40><color=#E0796A>YOU LOSE " + (-result) + " GOLD</color></size>"; Audio.AudioDirector.Play(Audio.SfxKind.UiClose, 0.8f, 0.7f); Cheer(false); }
            Money();
        }

        void Cheer(bool youWon)
        {
            foreach (var p in props) if (p != null && p.name != "Die" && p.name != "Coins") AnimCue.Fire(p.transform, youWon ? "Hit" : "Cheer", null);
        }

        // ---------------------------------------------------------------- your own table

        bool ownOpen;

        void SetUpOwn()
        {
            pot = Mathf.Clamp(100, 0, Gold);
            big.text = "";
            info.text = "Your table: you are the house. Put up a pot from your purse — the gamblers' winnings come out of it, their losses go in. <b>Ties are yours.</b> When it's dry the table closes; close it any time and the pot comes home with you.";
            Money();
            Buttons(("−50", () => Pot(-50)), ("−10", () => Pot(-10)), ("+10", () => Pot(10)), ("+50", () => Pot(50)), ("Open the table", OpenOwn), ("Stand up", Close));
        }

        void Pot(int d) { pot = Mathf.Clamp(pot + d, 0, Gold); Money(); }

        void OpenOwn()
        {
            if (pot <= 0 || Inv == null || !Inv.Bag.SpendGold(pot)) { info.text = "<color=#E0796A>You need a pot to open with.</color>"; return; }
            ownOpen = true;
            StartCoroutine(OwnNight());
        }

        IEnumerator OwnNight()
        {
            while (ownOpen && pot > 0)
            {
                // the next gambler sits down
                sitting = Gamblers[rng.Next(Gamblers.Length)];
                roundsLeft = rng.Next(2, 5);
                if (sitterVis != null) Destroy(sitterVis);
                sitterVis = Sitter(sitting.look, table.seats[2], sitting.name);
                if (sitterVis != null) props.Remove(sitterVis);
                big.text = "";
                info.text = "<b>" + sitting.name + "</b> sits down at your table.";
                yield return new WaitForSecondsRealtime(1.2f);
                while (roundsLeft-- > 0 && pot > 0)
                {
                    int bet = Mathf.Min(rng.Next(sitting.min, sitting.max + 1), Mathf.Max(1, pot));
                    busy = true; Buttons(("Close the table", CloseOwn));
                    var pile = Coins(table.seats[2], bet);
                    int a = BonesGame.Die(rng), b = BonesGame.Die(rng);
                    if (sitterVis != null) AnimCue.Fire(sitterVis.transform, "Interact");
                    yield return Throw(table.seats[2], a, b);
                    int them = a + b;
                    bool raise = sitting.manner == "reckless" || (sitting.manner == "rich" && them >= 8) || (sitting.manner == "steady" && them >= 9) || (sitting.manner == "cautious" && them >= 11);
                    bool fold = !raise && ((sitting.manner == "cautious" && them <= 6) || (sitting.manner == "rich" && them <= 4) || (sitting.manner == "steady" && them <= 5));
                    big.text = sitting.name + ": " + them;
                    info.text = sitting.name + " threw <b>" + them + "</b> on " + bet + " g — and " + (fold ? "<b>folds</b>." : raise ? "<b>raises</b> to " + bet * 2 + " g!" : "<b>stays</b>.") + (fold ? "" : " Your throw.");
                    if (raise) Coins(table.seats[2], bet);
                    busy = false;
                    if (fold)
                    {
                        pot += Mathf.CeilToInt(bet / 2f);
                        Money(); yield return new WaitForSecondsRealtime(1.6f); ClearDice(); continue;
                    }
                    bool thrown = false;
                    Buttons(("Throw!", () => thrown = true), ("Close the table", CloseOwn));
                    while (!thrown && ownOpen) yield return null;
                    if (!ownOpen) yield break;
                    busy = true; Buttons();
                    int c = BonesGame.Die(rng), d = BonesGame.Die(rng);
                    AnimCue.Fire(Hero.Current.transform, "Interact");
                    yield return Throw(table.seats[0], c, d);
                    int you = c + d;
                    bool theyWin = BonesGame.GamblerWins(them, you);
                    int pay = BonesGame.Payout(bet, raise, false, theyWin);
                    pot -= pay;
                    big.text = sitting.name + ": " + them + "   ·   You: " + you + "\n<size=40>" + (theyWin ? "<color=#E0796A>THE TABLE PAYS " + pay + " GOLD</color>" : "<color=#FFD75A>THE TABLE TAKES " + (-pay) + " GOLD</color>") + "</size>";
                    Audio.AudioDirector.Play(theyWin ? Audio.SfxKind.UiClose : Audio.SfxKind.Coin, 0.8f);
                    BonesGame.Played();
                    Money();
                    yield return new WaitForSecondsRealtime(2.2f);
                    ClearDice();
                }
                if (sitterVis != null) { Destroy(sitterVis); sitterVis = null; }
            }
            if (pot <= 0)
            {
                pot = 0; ownOpen = false;
                big.text = "<color=#E0796A>THE POT'S DRY</color>";
                info.text = "Your table's closed for the night.";
                Buttons(("Stand up", Close));
            }
        }

        void CloseOwn()
        {
            if (!ownOpen) return;
            ownOpen = false;
            StopAllCoroutines();
            Inv?.Bag.AddGold(pot, false);
            info.text = "You close the table and sweep " + pot + " g back into your purse.";
            pot = 0; ClearDice(); Money(); busy = false;
            if (sitterVis != null) { Destroy(sitterVis); sitterVis = null; }
            Buttons(("Open again", SetUpOwn), ("Stand up", Close));
        }

        // ---------------------------------------------------------------- dice and coins

        readonly List<GameObject> dice = new List<GameObject>();

        void ClearDice()
        {
            foreach (var d in dice) if (d != null) Destroy(d);
            dice.Clear();
            foreach (var p in props.ToArray()) if (p != null && p.name == "Coins") { props.Remove(p); Destroy(p); }
        }

        /// <summary>Two dice out of a hand at this seat, tumbling across the felt to land showing a and b.</summary>
        IEnumerator Throw(Transform seat, int a, int b)
        {
            Vector3 centre = table.transform.position + Vector3.up * 0.67f;
            Vector3 from = seat.position + Vector3.up * 0.95f + (centre - seat.position).normalized * 0.35f;
            var ds = new[] { Die(), Die() };
            var ends = new[] { centre + new Vector3((float)rng.NextDouble() * 0.3f - 0.25f, 0f, (float)rng.NextDouble() * 0.3f - 0.15f), centre + new Vector3((float)rng.NextDouble() * 0.3f + 0.0f, 0f, (float)rng.NextDouble() * 0.3f - 0.15f) };
            var finals = new[] { Quaternion.Euler(0f, rng.Next(360), 0f) * Face(a), Quaternion.Euler(0f, rng.Next(360), 0f) * Face(b) };
            var spins = new[] { Random.onUnitSphere * 900f, Random.onUnitSphere * 900f };
            Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.5f, 1.4f);
            const float dur = 1.1f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                for (int i = 0; i < 2; i++)
                {
                    if (ds[i] == null) continue;
                    Vector3 p = Vector3.Lerp(from, ends[i], k);
                    p.y += Mathf.Sin(k * Mathf.PI) * 0.45f * (1f - k) + Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.08f * (1f - k);
                    ds[i].transform.position = p;
                    if (k < 0.75f) ds[i].transform.Rotate(spins[i] * Time.unscaledDeltaTime, Space.World);
                    else ds[i].transform.rotation = Quaternion.Slerp(ds[i].transform.rotation, finals[i], (k - 0.75f) / 0.25f);
                }
                if (Mathf.Abs(Mathf.Sin(t * 9f)) < 0.05f) Audio.AudioDirector.Play(Audio.SfxKind.Place, 0.3f, 1.8f);
                yield return null;
            }
            for (int i = 0; i < 2; i++) if (ds[i] != null) { ds[i].transform.position = ends[i]; ds[i].transform.rotation = finals[i]; }
            Audio.AudioDirector.Play(Audio.SfxKind.Place, 0.5f, 1.6f);
            yield return new WaitForSecondsRealtime(0.35f);
        }

        GameObject Die()
        {
            var d = table.diePrefab != null ? Instantiate(table.diePrefab) : null;
            if (d == null) return null;
            d.name = "Die";
            foreach (var c in d.GetComponentsInChildren<Collider>()) Destroy(c);
            dice.Add(d);
            return d;
        }

        /// <summary>The turn that brings a face up (the die: 1 up, 6 down, 2 front, 5 back, 3 right, 4 left).</summary>
        public static Quaternion Face(int n)
        {
            switch (n)
            {
                case 6: return Quaternion.Euler(180f, 0f, 0f);
                case 2: return Quaternion.Euler(-90f, 0f, 0f);
                case 5: return Quaternion.Euler(90f, 0f, 0f);
                case 3: return Quaternion.Euler(0f, 0f, 90f);
                case 4: return Quaternion.Euler(0f, 0f, -90f);
                default: return Quaternion.identity;
            }
        }

        GameObject Coins(Transform seat, int amount)
        {
            if (table.coinsPrefab == null || seat == null) return null;
            Vector3 centre = table.transform.position + Vector3.up * 0.67f;
            Vector3 at = Vector3.Lerp(new Vector3(seat.position.x, centre.y, seat.position.z), centre, 0.45f) + new Vector3((float)rng.NextDouble() * 0.12f, 0f, (float)rng.NextDouble() * 0.12f);
            var c = Instantiate(table.coinsPrefab, at, Quaternion.Euler(0f, rng.Next(360), 0f));
            c.name = "Coins";
            float s = Mathf.Clamp(0.6f + Mathf.Log10(Mathf.Max(1, amount)) * 0.35f, 0.6f, 1.5f);
            c.transform.localScale = new Vector3(1f, s, 1f);
            props.Add(c);
            return c;
        }
    }
}
