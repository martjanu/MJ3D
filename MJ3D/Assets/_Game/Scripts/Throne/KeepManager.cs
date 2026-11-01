using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Assault;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// Chapter XII in the Keep (Scenes/Chapter12 Keep/Keep.unity; build plan §3–§7): the gardens at dawn, the Great Hall,
    /// and the four levels from the approved sheets, each built side by side in the scene and joined by stairs (a fade).
    /// Each level holds its fight and opens its stairs when that is won; a checkpoint save on arriving at each, and at the
    /// final fight's start. A game loaded half way picks up at the level it was saved on. Ezra and Nyx walk with the hero
    /// (<see cref="KeepAlly"/>) except where they fight their own duels; the crewmate follows from the archives.
    /// After Ezra dies: the save before the epilogue, and the Epilogue scene.
    /// </summary>
    public class KeepManager : MonoBehaviour
    {
        public static KeepManager Current { get; private set; }

        [Header("Places (one per level: gardens, great hall, war, law, magic, throne)")]
        public Transform[] arrive = new Transform[6];
        public KeepPoint[] stairs = new KeepPoint[0];
        public EnemyAI enemyPrefab;

        [Header("The gardens")]
        public MissionWaves avenue;
        public BalconyShooter[] balconies = new BalconyShooter[0];
        public EnemyDefinition guardCaptain;
        public Transform captainAt, greatDoors;
        public GameObject doorsWhole, doorsBroken;

        [Header("The Great Hall")]
        public MissionWaves hallWaves;

        [Header("Level 1, War")]
        public EnemyDefinition stroud, elite;
        public Transform stroudAt;
        public Transform[] barracksDoors = new Transform[0];

        [Header("Level 2, Law")]
        public EnemyDefinition graive, juror, archiveGuard;
        public Transform graiveAt, crewmateDesk, courtTrigger;
        public Transform[] jurorPosts = new Transform[0], archivePatrol = new Transform[0];
        public GameObject vaultDoor;
        public Corpse vaultChest;

        [Header("Level 3, Magic")]
        public EnemyDefinition kestrel, mire, wardCrystal, mireCrystal, battleMage;
        public Transform kestrelAt, mireAt, observatoryTrigger;
        public Transform[] chamberCrystals = new Transform[0];

        [Header("Level 4, the Throne")]
        public EnemyDefinition vane, royalGuard;
        public Transform vaneAt;
        public Transform[] guardSpots = new Transform[0];
        public ShadowHost host;
        public Transform sanctumDoor;

        [Header("Her past (the 3D history sets, off to one side)")]
        public Transform historyPalace, historyVillage, historyCrypt, historyMine;

        public KeepAlly Ezra { get; private set; }
        public KeepAlly Nyx { get; private set; }
        public KeepCrewmate Crewmate { get; private set; }
        public int Level { get; private set; }
        /// <summary>Kestrel's crystals still standing (her shield).</summary>
        public bool KestrelShielded { get { wardCrystals.RemoveAll(c => c == null || c.IsDead); return wardCrystals.Count > 0; } }

        readonly List<EnemyAI> fightingNow = new List<EnemyAI>();
        readonly List<EnemyAI> wardCrystals = new List<EnemyAI>();
        EnemyAI boss;
        bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; UI.BossBar.ScriptedOn = false; Audio.AudioDirector.MusicOverride = null; }

        IEnumerator Start()
        {
            yield return null;
            var s = GameSession.Current;
            Level = s != null ? Mathf.Clamp(s.Flags.Number(ThroneStory.LevelKey), 0, 5) : 0;
            if (s != null && Hero.Current != null)
            {
                if (s.ArrivalId == GameSession.ArriveLoad) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
                else
                {
                    var sp = !string.IsNullOrEmpty(s.ArrivalId) ? SpawnPoint.Find(s.ArrivalId) : null;
                    var mark = sp != null ? sp.transform : arrive[Level];
                    if (mark != null) GameSession.PlaceHero(mark.position, mark.eulerAngles.y);
                }
            }
            if (s != null) s.Arrived("The Keep", ThroneStory.LevelNames[Level]);
            foreach (var b in balconies) if (b != null) b.Active = false;
            if (Cinematics.CutsceneGallery.Testing || s == null || World.TitleScene.Active) yield break;   // (the title's backdrop: a set, nothing more)
            // the save before the epilogue: loading it replays the epilogue (design part 6)
            if (ThroneStory.Has(ThroneStory.EpilogueSaved)) { s.Travel(GameSession.EpilogueScene, ThroneStory.ArriveEpilogue); yield break; }
            Vector3 at = Hero.Current != null ? Hero.Current.transform.position : arrive[Level].position;
            Ezra = KeepAlly.Spawn(PartyMember.Ezra, at - Vector3.right * 1.6f - Vector3.forward * 1.5f, transform);
            Nyx = KeepAlly.Spawn(PartyMember.Nyx, at + Vector3.right * 1.6f - Vector3.forward * 1.5f, transform);
            if (host != null) host.UseAllies(Ezra, Nyx);
            if (ThroneStory.Has(ThroneStory.CrewmateFound)) { Crewmate = KeepCrewmate.Spawn(transform, at - Vector3.forward * 3f, at); Crewmate.Warp(at - Vector3.forward * 3f); Crewmate.Following = !ThroneStory.Has(ThroneStory.ClerkSeen); }
            if (ThroneStory.Has(ThroneStory.ClerkSeen) && Crewmate != null) Crewmate.gameObject.SetActive(false);
            if (ThroneStory.Has(ThroneStory.GraiveDown)) OpenVaultDoor(false);
            SetDoors();
            yield return Enter(Level, true);
        }

        void SetDoors()
        {
            bool open = ThroneStory.Has(ThroneStory.DoorsOpen);
            if (doorsWhole != null) doorsWhole.SetActive(!open);
            if (doorsBroken != null) doorsBroken.SetActive(open);
        }

        // ================================================================= levels

        /// <summary>A level begins (arrived by the stairs, or loaded there): its fight, if not yet won.</summary>
        IEnumerator Enter(int level, bool loaded)
        {
            Level = level;
            var s = GameSession.Current;
            if (s != null) s.Flags.SetNumber(ThroneStory.LevelKey, level);
            Audio.AudioDirector.MusicOverride = level <= ThroneStory.War ? Audio.MusicKind.Keep : level <= ThroneStory.Magic ? Audio.MusicKind.KeepRising : Audio.MusicKind.KeepSummit;
            foreach (var a in new[] { Ezra, Nyx }) if (a != null) { a.Held = false; a.Heal(); }
            switch (level)
            {
                case ThroneStory.Gardens: yield return Gardens(); break;
                case ThroneStory.GreatHall: yield return GreatHall(); break;
                case ThroneStory.War: yield return War(); break;
                case ThroneStory.Law: yield return Law(); break;
                case ThroneStory.Magic: yield return Magic(); break;
                case ThroneStory.Throne: yield return Throne(); break;
            }
        }

        bool Open(int level) => level == ThroneStory.Gardens ? ThroneStory.Has(ThroneStory.DoorsOpen)
                              : level == ThroneStory.GreatHall ? ThroneStory.Has(ThroneStory.HallCleared)
                              : level == ThroneStory.War ? ThroneStory.Has(ThroneStory.StroudDown)
                              : level == ThroneStory.Law ? ThroneStory.Has(ThroneStory.GraiveDown)
                              : level == ThroneStory.Magic ? ThroneStory.Has(ThroneStory.MireDown) : false;

        /// <summary>A Keep point used.</summary>
        public void Use(KeepPoint p)
        {
            if (busy || p == null) return;
            switch (p.kind)
            {
                case KeepPoint.Kind.Stairs:
                    if (!Open(Level)) { UIMessageEvent.Show(Level == ThroneStory.Law && !ThroneStory.Has(ThroneStory.CrewmateFound) ? "Up there is the Magic floor. First the Chancellor — and somebody here knows where she is." : "Not with the floor still held.", MenuStyleGold); return; }
                    StartCoroutine(Climb(p.toLevel));
                    break;
                case KeepPoint.Kind.CrewmateDesk:
                    if (!ThroneStory.Has(ThroneStory.CrewmateFound)) StartCoroutine(FindCrewmate());
                    break;
                case KeepPoint.Kind.VaultDoor:
                    if (!ThroneStory.Has(ThroneStory.CrewmateFound)) { UIMessageEvent.Show("Just a wall of ledgers. Though the floor in front of it is worn in an arc...", MenuStyleGold); return; }
                    if (!ThroneStory.Has(ThroneStory.VaultOpened)) StartCoroutine(OpenVault());
                    break;
                case KeepPoint.Kind.SanctumDoor:
                    if (!ThroneStory.Has(ThroneStory.VaneDown)) { UIMessageEvent.Show("Vane first.", MenuStyleGold); return; }
                    if (!ThroneStory.Has(ThroneStory.ClerkSeen)) StartCoroutine(TheClerk());
                    break;
            }
        }

        static readonly Color MenuStyleGold = new Color(0.95f, 0.85f, 0.55f);

        IEnumerator Climb(int to)
        {
            busy = true;
            EventBus.Publish(new FadeRequestEvent { dark = true });
            Audio.AudioDirector.Play(Audio.SfxKind.Stairs, 0.8f, 1f);
            yield return new WaitForSeconds(0.9f);
            Place(to);
            var s = GameSession.Current;
            if (s != null) { s.Flags.SetNumber(ThroneStory.LevelKey, to); yield return null; s.SaveCheckpoint(); }
            EventBus.Publish(new FadeRequestEvent { dark = false });
            if (s != null) EventBus.Publish(new SceneEnteredEvent { title = "The Keep", subtitle = ThroneStory.LevelNames[to] });
            busy = false;
            yield return Enter(to, false);
        }

        /// <summary>Everyone to a level's arrival point.</summary>
        void Place(int level)
        {
            var at = arrive[level];
            if (at == null) return;
            GameSession.PlaceHero(at.position, at.eulerAngles.y);
            if (Ezra != null) Ezra.Warp(at.position - at.right * 1.6f - at.forward * 1.4f);
            if (Nyx != null) Nyx.Warp(at.position + at.right * 1.6f - at.forward * 1.4f);
            if (Crewmate != null && Crewmate.gameObject.activeSelf) Crewmate.Warp(at.position - at.forward * 3f);
        }

        // ---------------- the gardens at dawn

        IEnumerator Gardens()
        {
            if (ThroneStory.Has(ThroneStory.DoorsOpen)) yield break;
            var s = GameSession.Current;
            bool opening = s != null && s.LastArrivalId == ThroneStory.ArriveGardens;
            if (opening || !ThroneStory.Has(ThroneStory.GardensDone))
            {
                // a save that reached XI's end without Vaelor's death sees it first, as a memory (the user, 2026-10-31)
                if (!Assault.AssaultStory.Has(Assault.AssaultStory.VaelorFell)) yield return Scene(next => Cinematics.TravellersLastFoldScene.Memory(next));
                if (opening) yield return Scene(next => Cinematics.DawnInTheGardensScene.Play(next));
                if (s != null && opening) { yield return null; s.SaveCheckpoint(); }
            }
            if (!ThroneStory.Has(ThroneStory.GardensDone))
            {
                foreach (var b in balconies) if (b != null) b.Active = true;
                UIMessageEvent.Show("The Royal Guard holds the avenue. Cut through to the Great Doors.", MenuStyleGold);
                if (avenue != null) { avenue.Begin(); while (!avenue.Done) yield return null; }
                // the captain at the doors
                boss = Spawn(guardCaptain, captainAt);
                yield return Boss(boss, "CAPTAIN ORRIN VELL  ·  THE ROYAL GUARD");
                foreach (var b in balconies) if (b != null) b.Leave();
                ThroneStory.Mark(ThroneStory.GardensDone);
            }
            yield return Scene(next => Cinematics.TheGreatDoorsScene.Play(next));
            ThroneStory.Mark(ThroneStory.DoorsOpen);
            SetDoors();
            yield return Climb(ThroneStory.GreatHall);
        }

        // ---------------- the Great Hall

        IEnumerator GreatHall()
        {
            if (ThroneStory.Has(ThroneStory.HallCleared)) yield break;
            UIMessageEvent.Show("They pour in from the guard hall and the quarters. Clear the hall — the Grand Staircase is beyond.", MenuStyleGold);
            if (hallWaves != null) { hallWaves.Begin(); while (!hallWaves.Done) yield return null; }
            ThroneStory.Mark(ThroneStory.HallCleared);
            UIMessageEvent.Show("The hall is yours. The Grand Staircase: up to the War floor.", MenuStyleGold);
        }

        // ---------------- Level 1, War

        IEnumerator War()
        {
            if (ThroneStory.Has(ThroneStory.StroudDown)) yield break;
            yield return Scene(next => Cinematics.TheWarCouncilScene.Play(next));
            if (Ezra != null) { Ezra.Held = true; Ezra.gameObject.SetActive(false); }   // to the Hall of Banners: Caddoc
            if (Nyx != null) { Nyx.Held = true; Nyx.Warp(arrive[ThroneStory.War].position); }   // she holds the landing
            boss = Spawn(stroud, stroudAt);
            yield return Boss(boss, "MARSHAL GARRAN STROUD  ·  THE WAR GOVERNOR");
            ClearFight();
            if (Ezra != null) Ezra.gameObject.SetActive(true);
            yield return Scene(next => Cinematics.EzraAndCaddocScene.Play(next));
            ThroneStory.Mark(ThroneStory.StroudDown); ThroneStory.Mark(ThroneStory.CaddocSeen);
            Regroup();
            Give(ThroneStory.StroudHammer);
            UIMessageEvent.Show("The War floor is taken. The stairs in the south bastion go up to the Treasury and Law.", MenuStyleGold);
        }

        /// <summary>Stroud's call to the Elite Barracks (at two marks of his health).</summary>
        public void StroudCallsMen(int wave)
        {
            int n = wave == 1 ? 3 : 4;
            for (int i = 0; i < n; i++)
            {
                var door = barracksDoors.Length > 0 ? barracksDoors[i % barracksDoors.Length] : stroudAt;
                var e = Spawn(elite, door, Random.insideUnitSphere * 1.5f);
                if (e != null) fightingNow.Add(e);
            }
        }

        // ---------------- Level 2, Treasury and Law

        IEnumerator Law()
        {
            if (ThroneStory.Has(ThroneStory.GraiveDown)) yield break;
            // the archives are patrolled
            if (!ThroneStory.Has(ThroneStory.CrewmateFound))
            {
                for (int i = 0; i < archivePatrol.Length; i++) { var e = Spawn(archiveGuard, archivePatrol[i]); if (e != null) fightingNow.Add(e); }
                UIMessageEvent.Show("The archives: shelves to the ceiling, and somebody's lamp still lit at a desk among them.", MenuStyleGold);
            }
            // the court: walking in starts it
            while (courtTrigger != null && Hero.Current != null && (Hero.Current.transform.position - courtTrigger.position).sqrMagnitude > 7f * 7f) yield return null;
            yield return Scene(next => Cinematics.TheCourtScene.Play(next));
            if (Nyx != null) { Nyx.Held = true; Nyx.gameObject.SetActive(false); }   // to the Interrogation rooms: Severine
            if (Ezra != null) { Ezra.Held = true; Ezra.Warp(arrive[ThroneStory.Law].position); }
            if (Crewmate != null) Crewmate.Following = false;
            boss = Spawn(graive, graiveAt);
            yield return Boss(boss, "LORD CHANCELLOR CASSIUS GRAIVE  ·  TREASURY AND LAW");
            ClearFight();
            if (Nyx != null) Nyx.gameObject.SetActive(true);
            yield return Scene(next => Cinematics.NyxAndSeverineScene.Play(next));
            ThroneStory.Mark(ThroneStory.GraiveDown); ThroneStory.Mark(ThroneStory.SeverineSeen);
            Regroup();
            if (Crewmate != null) Crewmate.Following = true;
            Give(ThroneStory.GraiveRobe);
            UIMessageEvent.Show(ThroneStory.Has(ThroneStory.CrewmateFound) ? "The court is empty. The governor's stair goes up to the Magic floor." : "The court is empty. But where is she? Somebody in these archives must know.", MenuStyleGold);
        }

        IEnumerator FindCrewmate()
        {
            busy = true;
            foreach (var e in fightingNow) if (e != null && !e.IsDead) { busy = false; UIMessageEvent.Show("Not with the guards still on you.", MenuStyleGold); yield break; }
            yield return Scene(next => Cinematics.TheArchivesScene.Play(next));
            ThroneStory.Mark(ThroneStory.CrewmateFound);
            Vector3 at = crewmateDesk != null ? crewmateDesk.position : Hero.Current.transform.position;
            Crewmate = KeepCrewmate.Spawn(transform, at, Hero.Current.transform.position);
            Crewmate.Warp(at);
            Crewmate.Following = true;
            if (crewmateDesk != null) { var d = crewmateDesk.GetComponent<KeepPoint>(); if (d != null) d.gameObject.SetActive(false); }
            busy = false;
        }

        IEnumerator OpenVault()
        {
            busy = true;
            yield return Scene(next => Cinematics.TheVaultScene.Play(next));
            ThroneStory.Mark(ThroneStory.VaultOpened);
            OpenVaultDoor(true);
            busy = false;
        }

        void OpenVaultDoor(bool sound)
        {
            if (!ThroneStory.Has(ThroneStory.VaultOpened)) return;
            if (vaultDoor != null) vaultDoor.SetActive(false);
            if (sound) Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.9f, 0.6f, vaultDoor != null ? vaultDoor.transform.position : transform.position);
        }

        /// <summary>Graive's court of spectral jurors (they hold his shield while any stands).</summary>
        public List<EnemyAI> GraiveSummonsCourt()
        {
            var list = new List<EnemyAI>();
            foreach (var p in jurorPosts) { var e = Spawn(juror, p); if (e != null) { list.Add(e); fightingNow.Add(e); VFX.SpellVfx.Burst(p.position + Vector3.up, 1.2f, new Color(0.8f, 0.85f, 1f)); } }
            return list;
        }

        // ---------------- Level 3, Magic

        IEnumerator Magic()
        {
            if (ThroneStory.Has(ThroneStory.MireDown)) yield break;
            if (!ThroneStory.Has(ThroneStory.KestrelDown))
            {
                yield return Scene(next => Cinematics.TheStairsScene.Play(next));
                foreach (var a in new[] { Ezra, Nyx }) if (a != null) { a.Held = true; a.Warp(arrive[ThroneStory.Magic].position + Random.insideUnitSphere.normalized * 1.5f); }
                if (Crewmate != null) Crewmate.Following = false;
                // the Crystal Chamber: her crystals shield her
                wardCrystals.Clear();
                foreach (var p in chamberCrystals) { var c = Spawn(wardCrystal, p); if (c != null) { wardCrystals.Add(c); fightingNow.Add(c); } }
                boss = Spawn(kestrel, kestrelAt);
                UIMessageEvent.Show("Kestrel Dunne, in a ring of violet crystals. While they stand, nothing touches her.", MenuStyleGold);
                yield return Boss(boss, "KESTREL DUNNE  ·  THE ARCHMAGISTER'S BLADE");
                ClearFight();
                ThroneStory.Mark(ThroneStory.KestrelDown);
                Give(ThroneStory.KestrelStaff);
            }
            // the Observatory
            while (observatoryTrigger != null && Hero.Current != null && (Hero.Current.transform.position - observatoryTrigger.position).sqrMagnitude > 9f * 9f) yield return null;
            yield return Scene(next => Cinematics.TheObservatoryScene.Play(next));
            boss = Spawn(mire, mireAt);
            yield return Boss(boss, "ARCHMAGISTER LUCAN MIRE  ·  THE MAGIC GOVERNOR");
            ClearFight();
            ThroneStory.Mark(ThroneStory.MireDown);
            Regroup();
            if (Crewmate != null) Crewmate.Following = true;
            Give(ThroneStory.MireAmulet);
            UIMessageEvent.Show("The Wardstones go dark. The way up to the Throne is open.", MenuStyleGold);
        }

        /// <summary>Mire's crystals, round where he stands; they fire at the hero, and while two stand he hides.</summary>
        public List<EnemyAI> MireGrowsCrystals(Vector3 around)
        {
            var list = new List<EnemyAI>();
            for (int i = 0; i < 3; i++)
            {
                float a = (i / 3f + Random.value * 0.1f) * Mathf.PI * 2f;
                Vector3 p = around + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 5f;
                var e = Spawn(mireCrystal, null, p - (mireAt != null ? mireAt.position : around));
                if (e != null) { list.Add(e); fightingNow.Add(e); ThroneProps.CrystalSpike(e.transform.position, 3f); }
            }
            return list;
        }

        // ---------------- Level 4, the Throne

        IEnumerator Throne()
        {
            if (ThroneStory.Has(ThroneStory.ClerkSeen))
            {
                // loaded at the fight's start: the pillars stand, the shadows come again
                if (Crewmate != null) Crewmate.gameObject.SetActive(false);
                Place(ThroneStory.Throne);
                if (host != null) { host.Ended += AfterFight; host.BeginShadows(); }
                yield break;
            }
            if (!ThroneStory.Has(ThroneStory.VaneDown))
            {
                foreach (var p in guardSpots) { var e = Spawn(royalGuard, p); if (e != null) fightingNow.Add(e); }
                boss = Spawn(vane, vaneAt);
                UIMessageEvent.Show("Aurelian Vane on his throne, behind a wall of the Royal Guard.", MenuStyleGold);
                yield return Boss(boss, "HIGH SOVEREIGN AURELIAN VANE", false);
                ClearFight();
                yield return Scene(next => Cinematics.TheFaceScene.Play(next));
                ThroneStory.Mark(ThroneStory.VaneDown);
                Regroup();
            }
            UIMessageEvent.Show("The door behind the throne. It doesn't open — not for you.", MenuStyleGold);
        }

        IEnumerator TheClerk()
        {
            busy = true;
            if (Crewmate == null) { busy = false; UIMessageEvent.Show("It won't open. Only a clerk's key opens it — and you know one clerk.", MenuStyleGold); yield break; }
            Crewmate.Following = false;
            yield return Scene(next => Cinematics.TheClerkScene.Play(next));
            ThroneStory.Mark(ThroneStory.ClerkSeen);
            Crewmate.gameObject.SetActive(false);
            var s = GameSession.Current;
            Place(ThroneStory.Throne);
            if (s != null) { yield return null; s.SaveCheckpoint(); }   // the fight's start
            busy = false;
            if (host != null) { host.Ended += AfterFight; host.BeginShadows(); }
        }

        void AfterFight() => StartCoroutine(ToEpilogue());

        IEnumerator ToEpilogue()
        {
            // the crown and Ezra have played (the host's chain of scenes): the save before the epilogue, then the epilogue
            var s = GameSession.Current;
            GiveGravesong();
            GameEnd.SaveBeforeEpilogue();
            yield return new WaitForSeconds(0.5f);
            if (s != null) s.Travel(GameSession.EpilogueScene, ThroneStory.ArriveEpilogue);
        }

        /// <summary>Gravesong and the crown go into the pack (the pre-epilogue save holds them).</summary>
        void GiveGravesong()
        {
            Give(ThroneStory.Gravesong);
            Give(ThroneStory.CrownItem);
        }

        // ================================================================= helpers

        static IEnumerator Scene(System.Action<System.Action> play)
        {
            // the scene hands on by its callback; if it never started (nothing to show), go on after a moment
            bool done = false;
            play(() => done = true);
            for (float t = 0f; !done; t += Time.unscaledDeltaTime)
            {
                if (t > 2f && !Cinematics.Cutscene.Active) break;
                yield return null;
            }
        }

        EnemyAI Spawn(EnemyDefinition def, Transform at, Vector3 offset = default)
        {
            if (def == null || enemyPrefab == null) return null;
            Vector3 p = (at != null ? at.position : transform.position) + offset;
            var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, def, p, at != null ? at.eulerAngles.y : 0f, transform, null);
            if (e != null) e.Notice(false);
            return e;
        }

        /// <summary>A boss fight: its bar, and wait for it to fall (a death reloads the level's checkpoint).</summary>
        IEnumerator Boss(EnemyAI e, string label, bool bar = true)
        {
            if (e == null) yield break;
            if (bar) { UI.BossBar.ScriptedLabel = label; UI.BossBar.ScriptedOn = true; }
            fightingNow.Add(e);
            while (e != null && !e.IsDead)
            {
                if (bar) UI.BossBar.ScriptedValue = e.Damageable.Health.Ratio;
                yield return null;
            }
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.Play(Audio.SfxKind.Victory, 0.7f, 1f);
            yield return new WaitForSeconds(1.2f);
        }

        void ClearFight()
        {
            foreach (var e in fightingNow) if (e != null && !e.IsDead) e.Damageable.Kill();
            fightingNow.Clear();
        }

        void Regroup()
        {
            foreach (var a in new[] { Ezra, Nyx })
                if (a != null) { a.gameObject.SetActive(true); a.Held = false; a.Heal(); if (Hero.Current != null) a.Warp(Hero.Current.transform.position - Hero.Current.transform.forward * 2f); }
        }

        static void Give(string id) => JungleManager.Give(id);
    }
}
