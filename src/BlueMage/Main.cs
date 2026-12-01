using System.Reflection;
using HarmonyLib;
using UnityModManagerNet;
using WotrClassMod.Common;




namespace BlueMage
{
    public static class Main
    {
        public static bool Load(UnityModManager.ModEntry entry)
        {
            ModContext.Init(entry, "BlueMage", Blueprints.BuildAll);
            Strings.Configure(StringsTable.Table, Rules.Druid);
            new Harmony(ModContext.HarmonyId).PatchAll(Assembly.GetExecutingAssembly());



            return true;
        }
    }
}
