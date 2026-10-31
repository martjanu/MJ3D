using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Who wears what in Chapter XI's Capital: each new person's own model (Resources/Visuals/V5_c11_*) once the user has
    /// approved it, until then a stand-in from Chapter IX's army (the same government's soldiers).
    /// </summary>
    public static class CapitalLooks
    {
        public const string Spear = "V5_c11_guard_spear", Crossbow = "V5_c11_guard_crossbow", Sergeant = "V5_c11_guard_sergeant", BellGuard = "V5_c11_guard_bell",
                            Knight = "V5_c11_knight", BattleMage = "V5_c11_battle_mage", Captain = "V5_c11_iron_captain",
                            WardenKnight = "V5_c11_warden_knight", WardenMage = "V5_c11_warden_mage", WardenArcher = "V5_c11_warden_archer", Runner = "V5_c11_runner";

        /// <summary>The model to use for <paramref name="look"/> now: its own, or its stand-in.</summary>
        public static string Of(string look) => Resources.Load<GameObject>("Visuals/" + look) != null ? look : StandIn(look);

        public static string StandIn(string look)
        {
            switch (look)
            {
                case Crossbow: case WardenArcher: return "V5_c9_army_archer";
                case Sergeant: case Captain: case WardenKnight: return "V5_c9_commander";
                case BattleMage: case WardenMage: return "V5_c9_battle_mage";
                case BellGuard: return "V5_guard";
                case Runner: return "V5_messenger";
                default: return "V5_c9_soldier";
            }
        }
    }
}
