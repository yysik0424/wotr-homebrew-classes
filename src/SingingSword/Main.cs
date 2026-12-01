using System.Reflection;
using HarmonyLib;
using UnityModManagerNet;
using WotrClassMod.Common;




namespace SingingSword
{
    public static class Main
    {
        public static bool Load(UnityModManager.ModEntry entry)
        {
            ModContext.Init(entry, "SingingSword", Blueprints.BuildAll);
            Strings.Configure(StringsTable.Table, Rules.Skald);
            new Harmony(ModContext.HarmonyId).PatchAll(Assembly.GetExecutingAssembly());



            return true;
        }
    }
}
