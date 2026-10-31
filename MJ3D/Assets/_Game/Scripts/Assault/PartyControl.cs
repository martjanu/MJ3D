using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Save;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Playing as one of the Three (Chapter XI's missions, and the wardens' fight): the hero's own body is lent out.
    /// <see cref="Become"/> takes a copy of the hero's state (as a save would), puts the member's fixed kit on him
    /// (<see cref="PartyKit"/>) and dresses him in the member's model; <see cref="ReturnToHero"/> loads the copy back.
    /// The camera, the HUD, the enemies and everything else that follows <see cref="Hero.Current"/> keep working.
    /// <para>The save never holds a kit: saving is refused while a member is played, and even a save written past
    /// that (a chapter's end) gets the hero's own state through <see cref="PatchCapture"/>. Loading a save puts the
    /// hero back as he was (<see cref="Forget"/>).</para>
    /// </summary>
    public static class PartyControl
    {
        static SaveData own;
        static GameObject look, heroLook;
        static Animator heroAnimator;

        /// <summary>Who the player is now.</summary>
        public static PartyMember Playing { get; private set; } = PartyMember.Hero;
        /// <summary>A member is played: the hero's own state is held here, not on his body.</summary>
        public static bool Lent => own != null;
        /// <summary>The hero's own state while a member is played (null otherwise).</summary>
        public static SaveData OwnState => own;
        public static event System.Action<PartyMember> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { own = null; look = heroLook = null; heroAnimator = null; Playing = PartyMember.Hero; Changed = null; }

        /// <summary>Put <paramref name="m"/>'s kit and model on the hero's body (from the hero, or from another member).</summary>
        public static bool Become(PartyMember m)
        {
            var hero = Hero.Current;
            if (hero == null) return false;
            if (m == PartyMember.Hero) { ReturnToHero(); return true; }
            Services.TryGet(out GameDatabase db);
            if (own == null) own = GameStateMapper.Capture(hero, null, null, null);   // once: switching member to member keeps the hero's
            var kit = PartyKit.Build(m, own, hero.Config.pointsPerLevel, hero.Config.startingAttribute);
            GameStateMapper.ApplyHero(kit, hero, db);
            hero.RestoreAll();
            Dress(hero, m);
            Playing = m;
            Changed?.Invoke(m);
            return true;
        }

        /// <summary>The hero back in his own body: his state as it was when he lent it out (health included).</summary>
        public static void ReturnToHero()
        {
            var hero = Hero.Current;
            if (own == null) { Undress(hero); Playing = PartyMember.Hero; return; }
            Services.TryGet(out GameDatabase db);
            var back = own;
            own = null;
            if (hero != null) GameStateMapper.ApplyHero(back, hero, db);
            Undress(hero);
            Playing = PartyMember.Hero;
            Changed?.Invoke(PartyMember.Hero);
        }

        /// <summary>A save being written: the hero's own state, never the kit (a no-op while the hero is himself).</summary>
        public static void PatchCapture(SaveData d) => PatchCapture(d, own);

        /// <summary>The rule itself: <paramref name="d"/> gets <paramref name="ownState"/>'s hero, bag and needs (null: kept).</summary>
        public static void PatchCapture(SaveData d, SaveData ownState)
        {
            if (ownState == null || d == null) return;
            d.hero = ownState.hero;
            d.inventory = ownState.inventory;
            d.survival = ownState.survival;
        }

        /// <summary>A save is being loaded onto the hero: drop the lent state (the load is the truth) and the model.</summary>
        public static void Forget()
        {
            own = null;
            Undress(Hero.Current);
            if (Playing != PartyMember.Hero) { Playing = PartyMember.Hero; Changed?.Invoke(PartyMember.Hero); }
        }

        // ---------------- the model

        static void Dress(Hero hero, PartyMember m)
        {
            var ca = hero.GetComponent<CharacterAnimator>();
            if (heroLook == null)
            {
                heroAnimator = ca != null ? ca.Animator : hero.GetComponentInChildren<Animator>();
                heroLook = heroAnimator != null ? heroAnimator.gameObject : null;
            }
            if (look != null) Object.Destroy(look);
            look = null;
            var prefab = Resources.Load<GameObject>("Visuals/" + PartyKit.Visual(m)) ?? CharacterVisuals.ForName(PartyKit.NpcId(m));
            if (prefab == null) { Debug.LogWarning("[PartyControl] No model for " + m + ": the hero's own is kept."); return; }
            if (heroLook != null) heroLook.SetActive(false);
            look = Object.Instantiate(prefab, hero.transform);
            look.name = "Party Look (" + m + ")";
            look.transform.localPosition = heroLook != null ? heroLook.transform.localPosition : Vector3.zero;
            look.transform.localRotation = Quaternion.identity;
            foreach (var c in look.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            var a = look.GetComponentInChildren<Animator>();
            if (a != null)
            {
                if (heroAnimator != null && a.runtimeAnimatorController == null) a.runtimeAnimatorController = heroAnimator.runtimeAnimatorController;
                if (ca != null) ca.Bind(a);
            }
        }

        static void Undress(Hero hero)
        {
            if (look != null) Object.Destroy(look);
            look = null;
            if (heroLook != null) heroLook.SetActive(true);
            if (hero != null && heroAnimator != null && hero.TryGetComponent(out CharacterAnimator ca)) ca.Bind(heroAnimator);
            heroLook = null; heroAnimator = null;
        }
    }
}
