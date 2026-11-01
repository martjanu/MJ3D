using Ashvale.Npc;

namespace Ashvale.City
{
    /// <summary>
    /// The market square's hours (the user, 2026-11-01): a stallholder's day is selling, with two set breaks (the
    /// builder's schedule, staggered so about five in eight are at their stalls). On the festival's days nobody takes
    /// a break: every stall is kept from 7 to 20 and you can see what they sell. Registered by the Vellmark manager.
    /// </summary>
    public static class MarketHours
    {
        public const string StallholderPrefix = "npc_c5_merchant_";
        public const float Open = 7f, Close = 20f;

        public static void Register() => NpcBrain.AdjustSchedule = Adjust;
        public static void Unregister() { if (NpcBrain.AdjustSchedule == Adjust) NpcBrain.AdjustSchedule = null; }

        static ScheduleEntry Adjust(NpcDefinition def, float hour, ScheduleEntry entry)
        {
            if (def == null || def.id == null || !def.id.StartsWith(StallholderPrefix) || hour < Open || hour >= Close) return entry;
            if (RulersDay.Current < RulersDay.Phase.Day1 || def.schedule == null) return entry;
            foreach (var e in def.schedule) if (e.spot != null && e.spot.StartsWith("vm_stall_")) return e;   // the festival: at the stall
            return entry;
        }
    }
}
