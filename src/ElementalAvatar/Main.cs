using System.Reflection;
using HarmonyLib;
using UnityModManagerNet;
using WotrClassMod.Common;




namespace ElementalAvatar
{
    public static class Main
    {
        public static bool Load(UnityModManager.ModEntry entry)
        {
            ModContext.Init(entry, "ElementalAvatar", Blueprints.BuildAll);
            Strings.Configure(StringsTable.Table, Rules.Kineticist);
            new Harmony(ModContext.HarmonyId).PatchAll(Assembly.GetExecutingAssembly());



            return true;
        }
    }
}
