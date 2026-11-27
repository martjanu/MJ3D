using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.Audio
{
    /// <summary>
    /// Persistent audio brain: picks music and ambience from the scene, time of day and boss state,
    /// crossfades between them, honours the volume settings and plays SFX for game events.
    /// Lives on its own DontDestroyOnLoad object so the title screen has music too.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Current { get; private set; }

        /// <summary>Music / ambience forced by a cutscene; null = choose by scene as usual.</summary>
        public static MusicKind? MusicOverride { get; set; }
        public static AmbienceKind? AmbienceOverride { get; set; }

        AudioSource musicA, musicB, ambience;
        AudioSource[] sfxPool;
        int nextSfx;
        MusicKind music = MusicKind.None;
        AmbienceKind amb = AmbienceKind.None;
        float seaGain = 1f;
        /// <summary>0..1: how close the hero is to the water (Saltreach sets it; 1 elsewhere). Scales the sea's sound.</summary>
        public static float SeaProximity = 1f;
        bool bossFight;
        float musicFade = 1f;
        AudioSource musicFront, musicBack;
        float nextCheck, nextFires;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (Current != null) return;
            var go = new GameObject("Audio Director");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioDirector>();
        }

        void Awake()
        {
            if (Current != null && Current != this) { Destroy(gameObject); return; }
            Current = this;
            musicA = Source("Music A", true, 0f); musicB = Source("Music B", true, 0f);
            ambience = Source("Ambience", true, 0f);
            musicFront = musicA; musicBack = musicB;
            sfxPool = new AudioSource[10];
            for (int i = 0; i < sfxPool.Length; i++) sfxPool[i] = Source("Sfx " + i, false, 0f);
        }

        AudioSource Source(string name, bool loop, float spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = spatial; s.dopplerLevel = 0f;
            return s;
        }

        void OnEnable()
        {
            EventBus.Subscribe<DamageEvent>(OnDamage);
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<ItemPickedUpEvent>(OnPickup);
            EventBus.Subscribe<LevelUpEvent>(OnLevelUp);
            EventBus.Subscribe<QuestUpdatedEvent>(OnQuest);
            EventBus.Subscribe<FloorEnteredEvent>(OnFloor);
            EventBus.Subscribe<BossEvent>(OnBoss);
            EventBus.Subscribe<OpenLootEvent>(OnLoot);
            EventBus.Subscribe<ChapterEndedEvent>(OnChapterEnd);
            SceneManager.activeSceneChanged += OnSceneChanged;
            GameSettings.Changed += ApplyVolumes;
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<ItemPickedUpEvent>(OnPickup);
            EventBus.Unsubscribe<LevelUpEvent>(OnLevelUp);
            EventBus.Unsubscribe<QuestUpdatedEvent>(OnQuest);
            EventBus.Unsubscribe<FloorEnteredEvent>(OnFloor);
            EventBus.Unsubscribe<BossEvent>(OnBoss);
            EventBus.Unsubscribe<OpenLootEvent>(OnLoot);
            EventBus.Unsubscribe<ChapterEndedEvent>(OnChapterEnd);
            SceneManager.activeSceneChanged -= OnSceneChanged;
            GameSettings.Changed -= ApplyVolumes;
        }

        void OnSceneChanged(Scene a, Scene b) { bossFight = false; currentFloor = 0; nextCheck = 0f; }

        void Start() => StartCoroutine(Prewarm());

        /// <summary>Synthesize every clip early so no scene change or first hit stalls: the sample maths runs on a worker
        /// thread (it used to cost the title screen ~0.7–1.3 s per track on the main thread), then the clips are made
        /// from the finished samples one per frame. Whatever is asked for sooner (the title's own music) is made at once.</summary>
        System.Collections.IEnumerator Prewarm()
        {
            var bake = System.Threading.Tasks.Task.Run(SynthClips.BakeAll);
            while (!bake.IsCompleted) yield return null;
            if (bake.IsFaulted) Debug.LogWarning("[Audio] Background synthesis failed, clips are made when first needed: " + bake.Exception?.GetBaseException().Message);
            foreach (MusicKind k in System.Enum.GetValues(typeof(MusicKind))) { SynthClips.Music(k); yield return null; }
            foreach (AmbienceKind k in System.Enum.GetValues(typeof(AmbienceKind))) { SynthClips.Ambience(k); yield return null; }
            foreach (SfxKind k in System.Enum.GetValues(typeof(SfxKind))) { SynthClips.Sfx(k); yield return null; }
        }

        // ---------------- music & ambience ----------------

        /// <summary>A scene's own music level (1 = as set): the Pit's track grows quieter the deeper he is
        /// (<see cref="Pit.PitScenes"/>). Eased; back to 1 when the scene that set it is gone.</summary>
        public static float SceneMusicGain { get; set; } = 1f;
        float sceneGain = 1f;

        void Update()
        {
            if (Time.unscaledTime >= nextCheck || (MusicOverride.HasValue && MusicOverride.Value != music))
            {
                nextCheck = Time.unscaledTime + 0.5f;
                Decide();
            }
            // crossfade
            musicFade = Mathf.MoveTowards(musicFade, 1f, Time.unscaledDeltaTime / 2.5f);
            sceneGain = Mathf.MoveTowards(sceneGain, SceneMusicGain, Time.unscaledDeltaTime * 0.25f);
            float mv = GameSettings.MasterVolume * GameSettings.MusicVolume * sceneGain;
            musicFront.volume = mv * musicFade;
            musicBack.volume = mv * (1f - musicFade);
            if (musicFade >= 1f && musicBack.isPlaying) musicBack.Stop();
            // the sea's wash only near the water (Saltreach sets how near); aboard ship it's all round you
            bool sea = amb == AmbienceKind.Sea || amb == AmbienceKind.SeaNight;
            seaGain = Mathf.MoveTowards(seaGain, sea ? Mathf.Clamp01(SeaProximity) : 1f, Time.unscaledDeltaTime * 0.6f);
            ambience.volume = GameSettings.MasterVolume * GameSettings.EffectsVolume * 0.8f * seaGain;
            // the fires near the hero crackle
            if (Time.unscaledTime >= nextFires)
            {
                nextFires = Time.unscaledTime + 0.2f;
                var hero = Player.Hero.Current;
                var at = hero != null ? hero.transform.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
                FireSound.UpdateAll(at, GameSettings.MasterVolume * GameSettings.EffectsVolume);
                WaterSound.UpdateAll(at, GameSettings.MasterVolume * GameSettings.EffectsVolume);   // and the running water
                PeopleSounds.Tick(at, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);   // someone laughs, someone coughs
            }
        }

        void Decide()
        {
            string scene = SceneManager.GetActiveScene().name;
            MusicKind m; AmbienceKind a;
            var s = GameSession.Current;
            bool night = s != null && s.Clock != null && s.Clock.IsNight;
            bool dayParity = s != null && s.Clock != null && (s.Clock.Day % 2 == 0);
            if (scene == GameSession.DungeonScene) { m = bossFight ? MusicKind.Boss : (currentFloor >= 3 ? MusicKind.CaveDeep : MusicKind.Cave); a = AmbienceKind.Cave; }
            else if (scene == GameSession.TownScene) { m = night ? MusicKind.TownNight : (dayParity ? MusicKind.TownDay2 : MusicKind.TownDay); a = night ? AmbienceKind.Night : AmbienceKind.Village; }
            else if (scene == GameSession.AshvaleRuinsScene) { m = MusicKind.AshvaleRuined; a = AmbienceKind.Night; }   // Chapter IX: Ashvale's own tune, broken, over an empty town (no voices)
            else if (scene == GameSession.TitleScene)
            {
                // the rule: the title plays the chapter the save is in (Chapter IV: the galleon's own dirge over the sea)
                // (Chapter IX: damaged Ashvale in the evening — Ashvale's own tune, its night version, slow and sad)
                // (Chapter XI: the jungle's edge with no music, the user's rule for the jungle: only the rain and the jungle)
                m = TitleIsEnd() ? MusicKind.FinalTheme : TitleIsKeep() ? MusicKind.Keep : TitleIsJungle() ? MusicKind.None : TitleIsCanopy() ? MusicKind.Canopy : TitleIsAshvale() ? MusicKind.AshvaleRuined : TitleIsGreyspine() ? MusicKind.Greyspine : TitleIsWildwood() ? MusicKind.Wildwood : TitleIsPit() ? MusicKind.Pit : TitleIsHomestead() ? MusicKind.TitleHomestead : TitleIsVellmark() ? MusicKind.TitleVellmark : TitleIsGalleon() ? MusicKind.GhostShip : TitleIsCoast() ? MusicKind.TitleCoast : TitleIsDesert() ? MusicKind.TitleDesert : MusicKind.Title;
                a = TitleIsEnd() ? AmbienceKind.DesertWind : TitleIsKeep() ? AmbienceKind.Village : TitleIsJungle() ? AmbienceKind.Rain : TitleIsCanopy() ? AmbienceKind.Forest : TitleIsAshvale() ? AmbienceKind.Night : TitleIsGreyspine() ? AmbienceKind.DesertWind : TitleIsWildwood() ? AmbienceKind.ForestNight : TitleIsPit() ? AmbienceKind.Pit : TitleIsHomestead() ? AmbienceKind.Village : TitleIsVellmark() ? AmbienceKind.Night : TitleIsGalleon() ? AmbienceKind.Sea : TitleIsCoast() ? AmbienceKind.SeaNight : AmbienceKind.Night;
            }
            else if (scene == GameSession.HomesteadScene)
            {
                // Chapter IX's base has its own quiet tune; Chapter 0 keeps the farm's
                bool ninth = GameSession.Current != null && World.ChapterItems.Current(GameSession.Current.Flags) == 9;
                m = ninth ? (night ? MusicKind.HomeBaseNight : MusicKind.HomeBase) : night ? MusicKind.HomesteadNight : MusicKind.HomesteadDay;
                a = night ? AmbienceKind.Night : AmbienceKind.Village;
            }
            else if (scene == GameSession.DesertScene) { m = night ? MusicKind.DesertNight : MusicKind.DesertDay; a = night ? AmbienceKind.Night : AmbienceKind.DesertWind; }
            else if (scene == GameSession.CoastScene)
            {
                bool rain = Coast.CoastWeather.Current != null && Coast.CoastWeather.Current.Raining;
                m = night ? MusicKind.CoastNight : MusicKind.CoastDay;
                a = rain ? AmbienceKind.Rain : night ? AmbienceKind.SeaNight : AmbienceKind.Sea;
            }
            else if (scene == GameSession.VoyageScene)
            {
                var ph = Voyage.VoyageAttack.State;
                if (ph == Voyage.VoyageAttack.Phase.Hold || ph == Voyage.VoyageAttack.Phase.Escape || ph == Voyage.VoyageAttack.Phase.KrakenIntro || ph == Voyage.VoyageAttack.Phase.Abandon || ph == Voyage.VoyageAttack.Phase.Drowned) m = MusicKind.Kraken;
                else if (ph == Voyage.VoyageAttack.Phase.Waves || ph == Voyage.VoyageAttack.Phase.Boss || ph == Voyage.VoyageAttack.Phase.Nightfall || ph == Voyage.VoyageAttack.Phase.BossIntro) m = MusicKind.VoyageBattle;
                else if (ph == Voyage.VoyageAttack.Phase.Ending) m = MusicKind.None;
                else m = night ? MusicKind.VoyageNight : MusicKind.Voyage;
                a = night || ph != Voyage.VoyageAttack.Phase.Calm ? AmbienceKind.SeaNight : AmbienceKind.SeaVoyage;
            }
            else if (scene == GameSession.GhostShipScene) { m = MusicKind.GhostShip; a = AmbienceKind.SeaNight; }
            else if (scene == GameSession.HoldScene) { m = MusicKind.GhostShip; a = AmbienceKind.Cave; }   // the galleon's own dirge, down in the dark
            else if (scene == GameSession.VellmarkScene || scene == City.VellmarkInteriors.Scene)
            {
                bool indoors = scene == City.VellmarkInteriors.Scene;   // a building's room: its district's tune, quieter air
                // each district its own air, crossfaded as you walk from one to the next (the Old Town keeps the
                // market tune by day and the hushed lamp-lit walk at night)
                var vm = City.VellmarkManager.Current;
                var d = vm != null ? vm.MusicDistrict : City.VellmarkInteriors.Current != null ? City.VellmarkInteriors.Current.District : City.VellmarkMap.District.OldTown;
                switch (d)
                {
                    case City.VellmarkMap.District.Harbour: m = MusicKind.VmHarbour; break;
                    case City.VellmarkMap.District.GuildQuarter: m = MusicKind.VmGuild; break;
                    case City.VellmarkMap.District.CrownHill: m = MusicKind.VmCrownHill; break;
                    case City.VellmarkMap.District.LanternGardens: m = MusicKind.VmGardens; break;
                    case City.VellmarkMap.District.Lowtown: m = MusicKind.VmLowtown; break;
                    case City.VellmarkMap.District.Rookery: m = MusicKind.VmRookery; break;
                    default: m = night ? MusicKind.VellmarkNight : MusicKind.VellmarkDay; break;
                }
                if (indoors && City.VellmarkInteriors.Current != null) m = RoomMusic(City.VellmarkInteriors.Current.RoomId, m);   // each kind of building its own air
                // indoors: voices in the inns, the flophouse and the Guild's hall; outdoors by day the crowd's murmur
                // (the harbour keeps its sea)
                string room = indoors && City.VellmarkInteriors.Current != null ? City.VellmarkInteriors.Current.RoomId : null;
                bool voices = room == "harbour_inn" || room == "market_inn" || room == "guild_inn" || room == "flophouse" || room == "guild";
                a = indoors ? (voices ? AmbienceKind.Tavern : AmbienceKind.None) : d == City.VellmarkMap.District.Harbour ? (night ? AmbienceKind.SeaNight : AmbienceKind.Sea) : night ? AmbienceKind.Night : AmbienceKind.Crowd;
            }
            else if (scene == "Temple" || scene == "Canyon" || scene == City.CatacombsJob.Scene)
            {
                var boss = UI.BossBar.Expedition;
                bool fight = boss != null && !boss.IsDead && boss.IsAggro;
                m = scene == City.CatacombsJob.Scene ? (fight ? MusicKind.Boss : MusicKind.CaveDeep) : fight ? MusicKind.DesertBoss : scene == "Temple" ? MusicKind.Temple : MusicKind.Canyon;
                a = AmbienceKind.Cave;
            }
            else if (scene == World.GameSession.PitScene)
            {
                // the Pit's own tracks: one for each depth zone, darker the deeper, floor 0's (the guards) and below the
                // last floor's; the drums from the rising slab out
                var pit = Pit.PitManager.Current;
                m = pit != null && pit.Escaping ? MusicKind.PitEscape : PitMusic(pit);
                a = AmbienceKind.Pit;
            }
            else if (scene == World.GameSession.WildwoodScene || scene == World.GameSession.WestlandsScene)
            {
                // Chapter VII: the forest's music rises with the search stars (and Varek's fight); in the hamlet under
                // the hill only its calm part. The rain is heard over everything
                var ww = Wildwood.WildwoodManager.Current;
                bool wet = ww != null && ww.Rain > 0.2f;
                bool hamlet = ww != null && !Wildwood.WildwoodStory.Ch9 && ww.Region >= Wildwood.WildwoodStory.Village;
                int stars = ww != null && ww.Search != null && !hamlet ? ww.Search.Stars : 0;
                int layer = forestMusic.Update(stars, ww != null && ww.BossFight, Time.unscaledTime - lastDecide);
                m = layer == Wildwood.WildwoodMusic.Hunt ? MusicKind.WildwoodHunt : layer == Wildwood.WildwoodMusic.Tense ? MusicKind.WildwoodTense : MusicKind.Wildwood;
                a = wet ? AmbienceKind.Rain : hamlet ? AmbienceKind.Village : night ? AmbienceKind.ForestNight : AmbienceKind.Forest;
            }
            else if (scene == World.GameSession.CanopyScene)
            {
                // Chapter X: the camp by day and by night; below the camp the low branches' own dark music; the fire
                // night and the fall theirs. The jungle by day and night, and the rain heard over everything when it comes
                var hero = Player.Hero.Current;
                bool below = hero != null && hero.transform.position.y < Canopy.CanopyMap.DeckY - 8f && !Canopy.TreeFall.Running;
                m = Canopy.FireNight.Running || Canopy.TreeFall.Running ? MusicKind.TreeFall : below ? MusicKind.LowBranches : night ? MusicKind.CanopyNight : MusicKind.Canopy;
                a = Canopy.CanopyWeather.Rain > 0.2f ? AmbienceKind.Rain : night ? AmbienceKind.ForestNight : AmbienceKind.Forest;
            }
            else if (scene == World.GameSession.JungleScene)
            {
                // Chapter XI's jungle: no music at all (the user, 2026-10-30), only the jungle itself: insects and birds by
                // day, frogs and insects by night, the rain over everything when it comes. The camps have their quiet guitar
                m = Assault.JungleManager.AtCampByNight ? MusicKind.JungleCamp : MusicKind.None;
                a = Assault.JungleManager.Raining ? AmbienceKind.Rain : night ? AmbienceKind.JungleNight : AmbienceKind.Jungle;
            }
            else if (scene == World.GameSession.ShoreScene)
            {
                // Chapter XI's shore: the jungle's sounds by day; the cold camp's quiet guitar at night
                bool campNight = night && !Assault.AssaultStory.Has(Assault.AssaultStory.ReedNightDone);
                m = campNight ? MusicKind.JungleCamp : MusicKind.None;
                a = night ? AmbienceKind.JungleNight : AmbienceKind.Jungle;
            }
            else if (scene == World.GameSession.CapitalScene)
            {
                // Chapter XI's night: each mission its own tense piece (the user: Nyx shadowy, Ezra fighting, Vaelor
                // puzzle-like, the hero a sewer's dungeon sound); the wardens' fight its heroic one. The rain over all of it
                var run = Assault.MissionRun.Current;
                var wf = Assault.WardensFight.Current;
                m = wf != null && wf.Running ? MusicKind.Wardens
                  : run == null ? MusicKind.None
                  : run.member == Assault.PartyMember.Nyx ? MusicKind.MissionNyx : run.member == Assault.PartyMember.Ezra ? MusicKind.MissionEzra
                  : run.member == Assault.PartyMember.Vaelor ? MusicKind.MissionVaelor : MusicKind.MissionHero;
                a = AmbienceKind.Rain;
            }
            else if (scene == World.GameSession.KeepScene)
            {
                // Chapter XII: the Keep's music rises floor by floor (the manager sets it; the fight its own); morning outside
                m = MusicKind.Keep;
                a = AmbienceKind.Village;
            }
            else if (scene == World.GameSession.EpilogueScene)
            {
                m = MusicKind.Montage;   // (each part of the epilogue sets its own)
                a = AmbienceKind.None;
            }
            else if (scene == World.GameSession.GreyspineScene)
            {
                // Chapter VIII: calm open mountain music (night its own); the wind over everything, louder in the snow
                // (no night insects up here in the snow: the wind, day and night)
                m = night ? MusicKind.GreyspineNight : MusicKind.Greyspine;
                a = AmbienceKind.DesertWind;
            }
            else if (scene == Mountain.MineEntrance.Scene)
            {
                var boss = UI.BossBar.Expedition;
                bool fight = boss != null && !boss.IsDead && boss.IsAggro;
                m = fight ? MusicKind.Boss : currentFloor >= 3 ? MusicKind.CaveDeep : MusicKind.Cave;
                a = AmbienceKind.Cave;
            }
            else { m = MusicKind.None; a = AmbienceKind.None; }
            if (MusicOverride.HasValue) m = MusicOverride.Value;
            if (AmbienceOverride.HasValue) a = AmbienceOverride.Value;
            lastDecide = Time.unscaledTime;
            SetMusic(m);
            SetAmbience(a);
        }

        // the title screen plays the chapter the saved game is in (read once per visit to the title)
        string titleChecked; bool titleDesert, titleCoast, titleGalleon, titleVellmark, titleHomestead, titlePit, titleWildwood, titleGreyspine, titleAshvale, titleCanopy, titleJungle, titleKeep, titleEnd;
        bool TitleIsGreyspine() { TitleIsDesert(); return titleGreyspine; }
        bool TitleIsAshvale() { TitleIsDesert(); return titleAshvale; }
        bool TitleIsCanopy() { TitleIsDesert(); return titleCanopy; }
        bool TitleIsJungle() { TitleIsDesert(); return titleJungle && Application.CanStreamedLevelBeLoaded(GameSession.ShoreScene); }
        bool TitleIsKeep() { TitleIsDesert(); return titleKeep && Application.CanStreamedLevelBeLoaded(GameSession.KeepScene); }
        bool TitleIsEnd() { TitleIsDesert(); return titleEnd && Application.CanStreamedLevelBeLoaded(GameSession.EpilogueScene); }
        bool TitleIsWildwood() { TitleIsDesert(); return titleWildwood; }
        bool TitleIsPit() { TitleIsDesert(); return titlePit; }
        bool TitleIsHomestead() { TitleIsDesert(); return titleHomestead; }
        bool TitleIsCoast() { TitleIsDesert(); return titleCoast; }
        bool TitleIsVellmark() { TitleIsDesert(); return titleVellmark; }
        bool TitleIsGalleon() { TitleIsDesert(); return titleGalleon; }
        bool TitleIsDesert()
        {
            string key = World.TitleScene.Loaded ? "loaded" : "loading";
            if (titleChecked != key) { titleChecked = key; titleDesert = World.TitleScene.SaveInChapter2(); titleHomestead = World.TitleScene.SaveInChapter0(); titleCoast = World.TitleScene.SaveInChapter3(); titleGalleon = World.TitleScene.SaveInChapter4(); titleVellmark = World.TitleScene.SaveInChapter5(); titlePit = World.TitleScene.SaveInChapter6(); titleWildwood = World.TitleScene.SaveInChapter7(); titleGreyspine = World.TitleScene.SaveInChapter8(); titleAshvale = World.TitleScene.SaveInChapter9(); titleJungle = World.TitleScene.SaveInChapter11(); titleCanopy = World.TitleScene.SaveInChapter10() || titleJungle; titleKeep = World.TitleScene.SaveInChapter12(); titleEnd = World.TitleScene.SaveIsComplete(); }
            return titleDesert;
        }

        readonly Wildwood.WildwoodMusic forestMusic = new Wildwood.WildwoodMusic();
        float lastDecide;

        /// <summary>The forest's three layers are one piece: a change between them picks up at the same moment of the
        /// loop, so the cross-fade sounds like players coming in or dropping out.</summary>
        static bool Layered(MusicKind k) => k == MusicKind.Wildwood || k == MusicKind.WildwoodTense || k == MusicKind.WildwoodHunt;

        void SetMusic(MusicKind kind)
        {
            if (kind == music) return;
            bool sync = Layered(kind) && Layered(music) && musicFront.isPlaying;
            music = kind;
            var clip = RecordedClips.Music(kind) ?? SynthClips.Music(kind);
            var tmp = musicFront; musicFront = musicBack; musicBack = tmp;
            musicFade = 0f;
            musicFront.clip = clip;
            if (clip == null) { musicFront.Stop(); return; }
            musicFront.timeSamples = sync && musicBack.clip != null && musicBack.clip.samples == clip.samples ? musicBack.timeSamples : 0;
            musicFront.Play();
        }

        void SetAmbience(AmbienceKind kind)
        {
            if (kind == amb) return;
            amb = kind;
            var clip = RecordedClips.Ambience(kind) ?? SynthClips.Ambience(kind);
            ambience.clip = clip;
            if (clip != null) ambience.Play(); else ambience.Stop();
        }

        void ApplyVolumes() { nextCheck = 0f; }

        // ---------------- sfx ----------------

        public static void Play(SfxKind kind, float volume = 1f, float pitch = 1f, Vector3? position = null)
        {
            if (Current == null) return;
#if UNITY_EDITOR
            if (Trace != null) Trace(kind, volume);
#endif
            Current.PlayInternal(kind, volume, pitch, position);
        }

#if UNITY_EDITOR
        /// <summary>Editor only: told of every effect as it is asked for (to find out what a sound the user describes is).</summary>
        public static System.Action<SfxKind, float> Trace;
#endif

        /// <summary>One babble syllable for a letter, in a chapter's accent.</summary>
        public static void PlayVoice(int accent, char letter, float volume = 0.45f, float pitch = 1f)
        {
            if (Current == null) return;
            Current.PlayClip(SynthClips.Voice(accent, VoiceAccent.VowelIndex(letter)), volume, pitch, null);
        }

        /// <summary>A recording when the sound has some (<see cref="RecordedClips"/>), the synthesised one otherwise.</summary>
        void PlayInternal(SfxKind kind, float volume, float pitch, Vector3? position)
        {
            var rec = RecordedClips.Sfx(kind);
            if (rec != null) PlayClip(rec, volume * RecordedClips.Gain(kind), pitch, position);
            else PlayClip(SynthClips.Sfx(kind), volume, pitch, position);
        }

        void PlayClip(AudioClip clip, float volume, float pitch, Vector3? position)
        {
            if (clip == null) return;
            var s = sfxPool[nextSfx]; nextSfx = (nextSfx + 1) % sfxPool.Length;
            s.Stop();
            s.clip = clip;
            s.pitch = pitch * Random.Range(0.96f, 1.04f);
            s.volume = volume * GameSettings.MasterVolume * GameSettings.EffectsVolume;
            if (position.HasValue) { s.transform.position = position.Value; s.spatialBlend = 0.5f; s.minDistance = 6f; s.maxDistance = 40f; }
            else { s.transform.localPosition = Vector3.zero; s.spatialBlend = 0f; }
            s.Play();
        }

        float lastHit;

        void OnDamage(DamageEvent e)
        {
            if (e.immune) return;
            if (e.targetIsPlayer) { Play(SfxKind.HurtHero, 0.8f, 1f, e.position); return; }
            if (Time.unscaledTime - lastHit < 0.05f) return;   // AoE hits: one sound
            lastHit = Time.unscaledTime;
            if (e.type == DamageType.Physical) Play(e.crit ? SfxKind.HitCrit : SfxKind.HitPhysical, 0.9f, 1f, e.position);
            else Play(SfxKind.HitMagic, 0.8f, e.type == DamageType.Fire ? 0.9f : 1.1f, e.position);
        }

        void OnEnemyKilled(EnemyKilledEvent e) => Play(SfxKind.EnemyDie, 0.9f, e.enemyId.Contains("rat") || e.enemyId.Contains("spiderling") ? 1.4f : 1f, e.position);
        void OnPlayerDied(PlayerDiedEvent e) => Play(SfxKind.HeroDie);
        void OnPickup(ItemPickedUpEvent e) => Play(SfxKind.Pickup, 0.8f);
        void OnLevelUp(LevelUpEvent e) => Play(SfxKind.LevelUp);
        void OnQuest(QuestUpdatedEvent e) { if (e.objective < 0 && e.quest != null && e.quest.State == QuestState.Complete) Play(SfxKind.QuestDone); }
        int currentFloor;
        void OnFloor(FloorEnteredEvent e) { currentFloor = e.floor; nextCheck = 0f; Play(SfxKind.Stairs, 0.7f); }
        void OnLoot(OpenLootEvent e) => Play(SfxKind.UiOpen, 0.7f);
        void OnChapterEnd(ChapterEndedEvent e) => Play(SfxKind.Victory);

        void OnBoss(BossEvent e)
        {
            if (e.what == "wake") { bossFight = true; nextCheck = 0f; Play(SfxKind.BossRoar); }
            else if (e.what == "phase") Play(SfxKind.BossRoar, 0.8f, 1.15f);
            else if (e.what == "dead") { bossFight = false; nextCheck = 0f; Play(SfxKind.Victory); }
            else if (e.what == "gone") { bossFight = false; nextCheck = 0f; }   // it gave up (no victory fanfare)
        }

        /// <summary>The Pit's music for the floor in view (backlog, 2026-11-25): floor 0 (the guards), then one track for each
        /// depth zone, darker the deeper, and below the last floor its own. The zone comes from <see cref="Pit.PitWorld.Zone"/>.</summary>
        public static MusicKind PitMusic(Pit.PitManager pit) => pit == null ? MusicKind.PitLedge : PitMusic(pit.World, pit.ViewFloor);

        /// <summary>The Pit's music for <paramref name="floor"/> (see <see cref="PitMusic(Pit.PitManager)"/>).</summary>
        public static MusicKind PitMusic(Pit.PitWorld world, int floor)
        {
            if (world == null) return MusicKind.PitLedge;
            if (floor <= 0) return MusicKind.PitFloor0;
            switch (world.Zone(floor))
            {
                case Pit.PitZone.Ledge: return MusicKind.PitLedge;
                case Pit.PitZone.Drip: return MusicKind.PitDrip;
                case Pit.PitZone.Rot: return MusicKind.PitRot;
                case Pit.PitZone.Hungry: return MusicKind.PitHungry;
                default: return MusicKind.PitBelow;
            }
        }

        /// <summary>A Vellmark room's own tune by the kind of building (the user, 2026-11-01); else <paramref name="fallback"/>.</summary>
        public static MusicKind RoomMusic(string room, MusicKind fallback)
        {
            switch (room)
            {
                case "harbour_inn": case "market_inn": case "guild_inn": return MusicKind.VmInn;
                case "grand_hotel": return MusicKind.VmHotel;
                case "flophouse": return MusicKind.VmFlophouse;
                case "cathedral": return MusicKind.VmCathedral;
                case "cityhall": case "magistracy": return MusicKind.VmHall;
                case "warehouses": case "smithy": return MusicKind.VmWorks;
                case "guild": return MusicKind.VmGuildHall;
                default: return fallback;
            }
        }
    }
}
