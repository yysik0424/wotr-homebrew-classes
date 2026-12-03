namespace Golemancer
{
    public static class GolemPresenceRules
    {
        public static bool KeepLegacyPet(bool combat, bool mounted, bool overdrive, bool needsRepair)
        {
            return combat || mounted || overdrive || needsRepair;
        }

        public static bool AllowsCombat(bool call, bool combat)
        {
            return call || !combat;
        }
    }
}
