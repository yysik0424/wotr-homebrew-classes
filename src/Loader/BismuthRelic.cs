using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Properties;
using Newtonsoft.Json;

namespace HomebrewClasses.Loader
{
    public sealed class StorytellerRestoration : EntityPart<ItemEntity>
    {
        [JsonProperty] public int Stage;
        [JsonProperty] public int SpentRest;
        [JsonProperty] public int PerceptionRest;
        [JsonIgnore] internal bool Purchasing;
    }

    internal static class BismuthRelic
    {
        internal const string Statue = "d8d32918de5e11246a048269e7e0bbb9", Pet = "cc9177cc8dccc1449be084e7784ff52d";
        const string LevelProperty = "24298931f90d4f4ba98305537584c753", NativeCelestial = "4b6adb315d57ebf44b0ad496705f5377";
        const string Smite = "bdfa4cec85cc4b22a3667dc60bdc1dc6", RestKey = "HomebrewClasses.Bismuth.Rest";
        const string LegacySummon = "13551e0cd7e4091499f9064b3f32ad50", Summon = "2ee7c2fbb02945b3b9ad0cde70905271";
        static readonly int[] Prices = { 0, 1000, 3000, 5000 };
        static readonly int[] LevelGaps = { 4, 2, 1, 0 };
        internal static BlueprintFeature Celestial, Horns;
        static Action<string> report;
        static bool ready;
        static readonly Action<AddPet> LevelPet = AccessTools.MethodDelegate<Action<AddPet>>(
            AccessTools.DeclaredMethod(typeof(AddPet), "TryLevelUpPet"));
        static readonly Func<AddPet, AddPetData> PetData = AccessTools.MethodDelegate<Func<AddPet, AddPetData>>(
            AccessTools.PropertyGetter(typeof(AddPet), "Data"));

        internal static void Install(Action<string> error)
        {
            report = error;
            var harmony = new Harmony("HomebrewClasses.Bismuth");
            try {
                foreach (var t in new[] { typeof(Initialize), typeof(Level), typeof(PetUpdated), typeof(Description),
                    typeof(SmiteRestriction), typeof(SmiteSpent), typeof(TigerRelic.Perception), typeof(TigerRelic.Rescue),
                    typeof(TigerRelic.RescueLog) }) harmony.CreateClassProcessor(t).Patch();
                EventBus.Subscribe(new RestObserver());
            } catch (Exception e) { harmony.UnpatchAll(harmony.Id); error("Bismuth initialization: " + e); }
        }

        [HarmonyPatch(typeof(BlueprintsCache), nameof(BlueprintsCache.Init), new Type[0])]
        static class Initialize
        {
            static void Postfix()
            {
                if (ready) return;
                try {
                    Celestial = BismuthDialogue.Get<BlueprintFeature>(NativeCelestial);
                    var horns = new BlueprintFeature { Ranks = 1, IsClassFeature = true };
                    AccessTools.Field(typeof(BlueprintFeature), "m_DisplayName").SetValue(horns, BismuthText.Key("charge"));
                    AccessTools.Field(typeof(BlueprintFeature), "m_Description").SetValue(horns, BismuthText.Key("charge.description"));
                    AccessTools.Field(typeof(BlueprintFeature), "m_DescriptionShort").SetValue(horns, new Kingmaker.Localization.LocalizedString());
                    AccessTools.Field(typeof(BlueprintFeature), "m_Icon").SetValue(horns, BismuthDialogue.Get<Kingmaker.Blueprints.Items.BlueprintItem>(Statue).Icon);
                    horns.ComponentsArray = new BlueprintComponent[] { new BismuthGore { name = "$BismuthGore" } };
                    Horns = BismuthDialogue.Register(horns, "111acf4920a94de39065ce77ae48e7fc", "RememberedHorns");
                    TigerRelic.Build();
                    BismuthDialogue.Build();
                    ready = true;
                } catch (Exception e) { report("Bismuth blueprint initialization: " + e); }
            }
        }

        internal static bool IsStatue(ItemEntity item) => item?.Blueprint?.AssetGuid.ToString() == Statue;
        internal static int Stage(ItemEntity item) => item?.Get<StorytellerRestoration>()?.Stage ?? 0;
        internal static int Price(int stage) => Prices[stage];
        internal static int PetLevel(int ownerLevel, int stage) => Math.Min(20, Math.Max(1, ownerLevel - LevelGaps[stage]));
        internal static bool Purchase(StorytellerRestoration part, int stage, Func<long, bool> spend)
        {
            if (stage < 1 || stage > 3 || part.Stage != stage - 1 || part.Purchasing) return false;
            part.Purchasing = true;
            try {
                if (!spend(Price(stage))) return false;
                part.Stage = stage;
                return true;
            } finally { part.Purchasing = false; }
        }

        static ItemEntity Equipped(UnitEntityData owner)
        {
            var slots = owner?.Body?.QuickSlots;
            if (slots == null) return null;
            ItemEntity candidate = null;
            foreach (var slot in slots) {
                var item = slot?.MaybeItem;
                if (!IsStatue(item)) continue;
                if (item.ActivatableAbility?.IsOn == true) return item;
                if (candidate == null) candidate = item;
            }
            return candidate;
        }
        static bool StatueSummon(AddPet source)
        {
            var id = source.OwnerBlueprint?.AssetGuid.ToString();
            return id == Summon || id == LegacySummon;
        }
        internal static void Refresh(UnitEntityData owner, ItemEntity item)
        {
            if (Equipped(owner) != item) return;
            foreach (var fact in owner.Facts.List.ToArray()) {
                foreach (var comp in fact.SelectComponentsWithRuntime<AddPet>()) {
                    var source = comp.Component;
                    if (!StatueSummon(source) || comp.GetData<AddPetData>().SpawnedPetRef.Value == null) continue;
                    using (comp.RequestEventContext()) LevelPet(source);
                }
            }
        }
        [HarmonyPatch(typeof(BlueprintUnitProperty), nameof(BlueprintUnitProperty.GetInt))]
        static class Level
        {
            static void Postfix(BlueprintUnitProperty __instance, UnitEntityData __0, ref int __result)
            {
                if (!ready || __instance.AssetGuid != PropertyId) return;
                int stage = Stage(Equipped(__0));
                if (stage > 0) __result = PetLevel(__0.Progression.CharacterLevel, stage);
            }
            static readonly BlueprintGuid PropertyId = BlueprintGuid.Parse(LevelProperty);
        }
        [HarmonyPatch(typeof(AddPet), "TryLevelUpPet")]
        static class PetUpdated
        {
            static void Postfix(AddPet __instance)
            {
                if (!ready || !StatueSummon(__instance)) return;
                var pet = PetData(__instance).SpawnedPetRef.Value;
                if (pet?.Blueprint.AssetGuid.ToString() != Pet) return;
                var item = Equipped(pet.Master);
                int stage = Stage(item);
                if (stage >= 2 && !pet.HasFact(Horns)) pet.AddFact(Horns);
                if (stage >= 3 && !pet.HasFact(Celestial)) pet.AddFact(Celestial);
                if (stage == 3 && Spent(item.Get<StorytellerRestoration>(), RestNumber)) {
                    var res = BismuthDialogue.Get<BlueprintAbilityResource>("b4274c5bb0bf2ad4190eb7c44859048b");
                    int amount = pet.Descriptor.Resources.GetResourceAmount(res);
                    if (amount > 0) pet.Descriptor.Resources.Spend(res, amount);
                }
            }
        }
        [HarmonyPatch(typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateItem), "GetBody")]
        static class Description
        {
            static void Postfix(ItemEntity ___m_Item, ref IEnumerable<Owlcat.Runtime.UI.Tooltips.ITooltipBrick> __result)
            {
                if (!ready || (!IsStatue(___m_Item) && !TigerRelic.IsCat(___m_Item))) return;
                var text = BismuthText.Line(Stage(___m_Item), TigerRelic.IsCat(___m_Item));
                var brick = new Kingmaker.UI.MVVM._VM.Tooltip.Bricks.TooltipBrickText(text, Kingmaker.UI.MVVM._VM.Tooltip.Bricks.TooltipTextType.Bold);
                __result = new Owlcat.Runtime.UI.Tooltips.ITooltipBrick[] { brick }.Concat(__result);
            }
        }

        internal static int RestNumber => Game.Instance.Player.SettingsList.TryGetValue(RestKey, out var value) ? Convert.ToInt32(value) : 1;
        internal static bool Spent(StorytellerRestoration part, int rest) => part != null && part.SpentRest == rest;
        sealed class RestObserver : IRestFinishedHandler, IGlobalSubscriber
        {
            public void HandleRestFinished(RestStatus status)
            {
                if (ready && status.RestSucceeded) Game.Instance.Player.SettingsList[RestKey] = checked(RestNumber + 1);
            }
        }
        static StorytellerRestoration SmiteSource(AbilityData ability)
        {
            if (!ready || ability?.Blueprint.AssetGuid.ToString() != Smite) return null;
            var pet = ability.Caster?.Unit;
            if (pet?.Blueprint.AssetGuid.ToString() != Pet) return null;
            var part = Equipped(pet.Master)?.Get<StorytellerRestoration>();
            return part?.Stage == 3 ? part : null;
        }
        [HarmonyPatch(typeof(AbilityResourceLogic), nameof(AbilityResourceLogic.IsAbilityRestrictionPassed))]
        static class SmiteRestriction
        {
            static void Postfix(AbilityData __0, ref bool __result)
            {
                if (__result && SmiteSource(__0) is StorytellerRestoration part && Spent(part, RestNumber)) __result = false;
            }
        }
        [HarmonyPatch(typeof(AbilityResourceLogic), nameof(AbilityResourceLogic.Spend))]
        static class SmiteSpent
        {
            static void Prefix(AbilityData __0, AbilityResourceLogic __instance, out int __state)
            {
                __state = SmiteSource(__0) != null ? __0.Caster.Resources.GetResourceAmount(__instance.RequiredResource) : -1;
            }
            static void Postfix(AbilityData __0, AbilityResourceLogic __instance, int __state)
            {
                if (__state > 0 && __0.Caster.Resources.GetResourceAmount(__instance.RequiredResource) < __state &&
                    SmiteSource(__0) is StorytellerRestoration part) part.SpentRest = RestNumber;
            }
        }
    }
}
