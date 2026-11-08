namespace Ashvale.Player
{
    /// <summary>
    /// The cutscene moves (2026-11-06): Mixamo clips retargeted onto the KayKit rig (Blender/tools/mixamo_retarget.py),
    /// for cutscenes only. Gameplay keeps the KayKit moves and their triggers. Each move is a state and a trigger of the
    /// same name in every KayKit person's controller (Editor/KayKitAnimations). Fire them with <see cref="AnimCue.Fire(UnityEngine.Animator,string,string)"/>
    /// and a KayKit fallback, so a controller without them still does something sensible.
    /// </summary>
    public static class CutsceneMoves
    {
        // going down and staying down (a death, a faint, a knock-down); Revive gets up again
        public const string DeathBack = "Mx_DeathBack", DeathForward = "Mx_DeathForward", DeathKnees = "Mx_DeathKnees",
            DeathSide = "Mx_DeathSide", DeathFlyBack = "Mx_DeathFlyBack", DeathLying = "Mx_DeathLying",
            Faint = "Mx_Faint", KnockDown = "Mx_KnockDown";
        // lying (loops) and getting up
        public const string LieHurt = "Mx_LieHurt", Sleep = "Mx_Sleep", GetUpBack = "Mx_GetUpBack", GetUpFront = "Mx_GetUpFront";
        // hits (one-off, back to standing)
        public const string HitHead = "Mx_HitHead", HitBody = "Mx_HitBody";
        // kneeling: down, then a kneeling loop until Stand, then up
        public const string KneelDown = "Mx_KneelDown", KneelIdle = "Mx_KneelIdle", KneelInspect = "Mx_KneelInspect", Pray = "Mx_Pray", KneelUp = "Mx_KneelUp";
        // sitting (loops; Stand gets up the KayKit way)
        public const string SitIdle = "Mx_SitIdle", SitTalk = "Mx_SitTalk";
        // standing loops until Stand
        public const string Talk = "Mx_Talk", Argue = "Mx_Argue", Dizzy = "Mx_Dizzy", LookAround = "Mx_LookAround", Cry = "Mx_Cry", Think = "Mx_Think";
        // one-off gestures
        // the game's own moves (Blender/tools/own_moves.py, 2026-11-08): loops until Stand, the cloak a one-off
        public const string TakeHand = "Mx_TakeHand", Hug = "Mx_Hug", HoldBehind = "Mx_HoldBehind", HandOverEye = "Mx_HandOverEye",
            Fish = "Mx_Fish", Carry = "Mx_Carry", Swim = "Mx_Swim", ClimbUp = "Mx_ClimbUp", CloakOff = "Mx_CloakOff";
        public const string Angry = "Mx_Angry", Bow = "Mx_Bow", Charge = "Mx_Charge", Clap = "Mx_Clap", No = "Mx_No", Yes = "Mx_Yes",
            Point = "Mx_Point", Relief = "Mx_Relief", Salute = "Mx_Salute", Wave = "Mx_Wave";

        /// <summary>Down and held: the body ends on the ground and stays there.</summary>
        public static readonly string[] Downs = { DeathBack, DeathForward, DeathKnees, DeathSide, DeathFlyBack, DeathLying, Faint, KnockDown };
        /// <summary>Of <see cref="Downs"/>, the ones that leave the body face down (Revive gets up from the front).</summary>
        public static readonly string[] FaceDown = { DeathForward, DeathKnees };
        public static readonly string[] Lying = { LieHurt, Sleep };
        public static readonly string[] GetUps = { GetUpBack, GetUpFront };
        public static readonly string[] Hits = { HitHead, HitBody };
        public static readonly string[] Kneeling = { KneelIdle, KneelInspect, Pray };
        public static readonly string[] Seated = { SitIdle, SitTalk };
        public static readonly string[] StandingLoops = { Talk, Argue, Dizzy, LookAround, Cry, Think, Wave, TakeHand, Hug, HoldBehind, HandOverEye, Fish, Carry, Swim, ClimbUp };   // the Mixamo wave is one short swing: it loops
        public static readonly string[] Gestures = { Angry, Bow, Charge, Clap, No, Yes, Point, Relief, Salute, CloakOff };

        /// <summary>Deaths to vary a crowd falling at once: the <paramref name="i"/>-th of a back, side, knees, forward cycle.</summary>
        public static string Death(int i) => Varied[((i % Varied.Length) + Varied.Length) % Varied.Length];
        static readonly string[] Varied = { DeathBack, DeathSide, DeathKnees, DeathForward };

        /// <summary>Every move, in one list.</summary>
        public static readonly string[] All =
        {
            DeathBack, DeathForward, DeathKnees, DeathSide, DeathFlyBack, DeathLying, Faint, KnockDown,
            LieHurt, Sleep, GetUpBack, GetUpFront, HitHead, HitBody,
            KneelDown, KneelIdle, KneelInspect, Pray, KneelUp, SitIdle, SitTalk,
            Talk, Argue, Dizzy, LookAround, Cry, Think,
            Angry, Bow, Charge, Clap, No, Yes, Point, Relief, Salute, Wave,
            TakeHand, Hug, HoldBehind, HandOverEye, Fish, Carry, Swim, ClimbUp, CloakOff,
        };

        /// <summary>The clips that loop.</summary>
        public static readonly string[] Loops = { LieHurt, Sleep, KneelIdle, KneelInspect, Pray, SitIdle, SitTalk, Talk, Argue, Dizzy, LookAround, Cry, Think, Wave, TakeHand, Hug, HoldBehind, HandOverEye, Fish, Carry, Swim, ClimbUp };
    }
}
