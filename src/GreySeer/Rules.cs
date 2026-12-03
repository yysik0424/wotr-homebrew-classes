using System;

namespace GreySeer
{
    // One designation can purchase protection once and authorize at most one attack.
    internal sealed class StrikePayment
    {
        readonly bool guarded;
        internal bool Guarded => guarded;
        bool protectedCast;
        bool finished;

        internal StrikePayment(bool guarded) { this.guarded = guarded; }

        internal bool Protect(int slot, Func<int, bool> spend)
        {
            if (!guarded || finished) return false;
            if (protectedCast) return true;
            protectedCast = spend(Rules.ProtectedCost(slot));
            if (!protectedCast) finished = true;
            return protectedCast;
        }

        internal bool Finish(bool canStrike, Func<int, bool> spend)
        {
            if (finished) return false;
            finished = true;
            return canStrike && (protectedCast || spend(Rules.StrikeCost));
        }
    }

    // Owner-approved progression and reservoir bands, 2026-11-23.
    internal static class Rules
    {
        internal static readonly int[] ExchangeLevels = { 1, 3, 5, 7, 9, 11, 13, 15, 17, 19 };
        internal const int StrikeCost = 1;

        // Owner's 2026-11-27 progression: the three two-weapon feats and the level-19 improvement.
        internal static int LinkBonus(int arcanistLevel) =>
            arcanistLevel >= 19 ? 4 : arcanistLevel >= 13 ? 3 : arcanistLevel >= 7 ? 2 : arcanistLevel >= 1 ? 1 : 0;

        internal static int ProtectedCost(int slotLevel)
        {
            if (slotLevel < 0 || slotLevel > 9)
                throw new ArgumentOutOfRangeException("slotLevel", slotLevel, "Grey Seer expects an arcanist slot from 0 to 9.");
            return slotLevel < 4 ? StrikeCost : slotLevel < 7 ? 2 : 3;
        }
    }
}
