using System.Reflection;
using HarmonyLib;
using UnityModManagerNet;
using WotrClassMod.Common;




namespace ManaShifter
{
    public static class Main
    {
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModContext.Init(modEntry, "ManaShifter", Blueprints.BuildAll);
            Strings.Configure(StringsTable.Table, "cda0615668a6df14eb36ba19ee881af6");
            new Harmony(ModContext.HarmonyId).PatchAll(Assembly.GetExecutingAssembly());



            return true;
        }
    }
}
