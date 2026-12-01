using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Mechanics;
using WotrClassMod.Common;

namespace DivineVessel
{
    internal static class Faith
    {
        internal const string DeityChoice = "59e7a76987fe3b547b9cce045f4db3e4";
        const string LichCommander = "b4153b422d02d4f48b3f8f0ceb6a10eb";
        static BlueprintFeatureSelection choice;
        static readonly Dictionary<BlueprintGuid, Alignment> alignments = new Dictionary<BlueprintGuid, Alignment>();

        // Keys are deity identities, not their followers' allowed alignment masks. The installed
        // deity list gives Pulura a misleading selection prerequisite and Godclaw a whole-axis mask.
        static void Map(Alignment alignment, params string[] ids)
        {
            foreach (var id in ids) alignments.Add(BlueprintGuid.Parse(id), alignment);
        }

        internal static void Build()
        {
            choice = BlueprintUtil.Get<BlueprintFeatureSelection>(DeityChoice);
            alignments.Clear();
            Map(Alignment.LawfulGood, "772e2673945e4583a804ae01f67efea0", "afc775188deb7a44aa4cbde03512c671",
                "88d5da04361b16746bf5b65795e0c38c", "d2d5c5a58885a6b489727467e13c3337"); // Apsu, Erastil, Iomedae, Torag
            Map(Alignment.NeutralGood, "c1c4f7f64842e7e48849e5e67be11a1b","b382afa31e4287644b77a8b30ed4aa0b"); // Sarenrae, Shelyn
            Map(Alignment.ChaoticGood,"300e212868bca984687c92bcb66d381b","2c0a3b9971327ba4d9d85354d16998c1",
                "ebb0b46f95dbac74681c78aae895dbd0"); // Cayden, Desna, Pulura
            Map(Alignment.LawfulNeutral,"6122dacf418611540a3c91e67197ee4e","583a26e88031d0a4a94c8180105692a5",
                "23a77a5985de08349820429ce1b5a234"); // Abadar, Godclaw, Irori
            Map(Alignment.TrueNeutral,"4af983eec2d821b40a3065eb5e8c3a72","99a7a8f13c1300c42878558fa9471e2f",
                "6262cfce7c31626458325ca0909de997","458750bc214ab2e44abdeae404ab22e9"); // Gozreh, Green Faith, Nethys, Pharasma
            Map(Alignment.ChaoticNeutral,"c7531715a3f046d4da129619be63f44c","8f49a5d8528a82c44b8c117a89f6b68c"); // Calistria, Gorum
            Map(Alignment.LawfulEvil,"a3189d5b7c4d4d91beaa8bfffac3e38e","a3a5ccc9c670e6f4ca4a686d23b89900",
                "f7eed400baa66a744ad361d4df0e6f1b"); // Achaekek, Asmodeus, Zon-Kuthon
            Map(Alignment.NeutralEvil,"805b6bdc8c96f4749afc687a003f9628","812f6c07148088e41a9ac94b56ac2fc8"); // Norgorber, Urgathoa
            Map(Alignment.ChaoticEvil,"d714ecb5d5bb89a42957de0304e459c9","bd72ca8ffcfec5745899ac56c93f12c5",
                "8f7118d68f6e44dea94dddb51f38cbdd","ddf913858bdf43b4da3b731e082fbcc0","8b535b6842e063d48a571a042c3c6e8f",
                "f12c1ccc9d600c04f8887cd28a8f45a5","f86bc8fbf13221f4f9041608a1fb8585","04bc2b62273ab744092d992ed72bff41");
            // Areshkagal, Baphomet, Dahak, Deskari, Gyronna, Kabriri, Lamashtu, Rovagug.
            BlueprintUtil.AddComponents(Blueprints.Archetype,new VesselDeityPrerequisite());
            FaithBlessings.Build();
        }

        internal static void AddStrings(Dictionary<string,(string ko,string en)> table)
        {
            table.Add("Faith.Requirement",("성향이 확인된 신격을 섬겨야 합니다.","Must worship a deity with a known alignment."));
            FaithBlessings.AddStrings(table);
        }

        internal static Alignment? AlignmentOf(BlueprintFeature deity)
        {
            if (deity == null) return null;
            if (alignments.TryGetValue(deity.AssetGuid,out var a)) return a;
            if (deity.AssetGuid == BlueprintGuid.Parse(LichCommander))
                return Game.Instance?.Player?.MainCharacter.Value?.Alignment?.ValueRaw;
            return null;
        }

        internal static BlueprintFeature Deity(UnitDescriptor owner)
        {
            if (owner == null || choice == null) return null;
            return choice.AllFeatures.FirstOrDefault(f => f != null && owner.HasFact(f))
                ?? owner.Progression.Features.Enumerable.Select(f => f.Blueprint)
                       .FirstOrDefault(f => f.Groups?.Contains(FeatureGroup.Deities) == true);
        }

        internal static bool IsVessel(UnitDescriptor unit)
            => Blueprints.Archetype != null && unit?.Progression?.IsArchetype(Blueprints.Archetype) == true;

        internal static bool AllowsAura(UnitEntityData owner, string axis)
        {
            if (owner == null) return false;
            var deity = AlignmentOf(Deity(owner.Descriptor));
            if (!deity.HasValue) return false;
            return AllowedAxis(deity.Value,owner.Alignment.ValueRaw,axis);
        }

        internal static bool AllowedAxis(Alignment deity, Alignment follower, string axis)
        {
            AlignmentMaskType required, opposite;
            switch (axis)
            {
                case "Good": required = AlignmentMaskType.Good; opposite = AlignmentMaskType.Evil; break;
                case "Evil": required = AlignmentMaskType.Evil; opposite = AlignmentMaskType.Good; break;
                case "Law": required = AlignmentMaskType.Lawful; opposite = AlignmentMaskType.Chaotic; break;
                case "Chaos": required = AlignmentMaskType.Chaotic; opposite = AlignmentMaskType.Lawful; break;
                default: throw new ArgumentOutOfRangeException(nameof(axis));
            }
            return deity == Alignment.TrueNeutral
                ? (follower.ToMask() & opposite) == 0
                : (deity.ToMask() & required) != 0;
        }

        internal static void Apply(UnitEntityData caster, UnitEntityData[] allies, UnitEntityData designatedEnemy, MechanicsContext context)
        {
            var deity = AlignmentOf(Deity(caster.Descriptor));
            if (!deity.HasValue) throw new InvalidOperationException("Divine Vessel: channel has no supported deity.");
            FaithBlessings.Apply(caster,allies,deity.Value,context);
        }

        internal static bool CanEnter(UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null || choice == null) return false;
            var deity = Deity(unit);
            if (deity != null) return AlignmentOf(deity).HasValue;
            return !unit.HasFact(choice) && (unit.Progression.CharacterLevel == 0 || state?.IsFirstCharacterLevel == true);
        }

        [HarmonyPatch(typeof(BlueprintFeatureSelection),nameof(BlueprintFeatureSelection.CanSelect),
            new[]{typeof(UnitDescriptor),typeof(LevelUpState),typeof(FeatureSelectionState),typeof(IFeatureSelectionItem)})]
        internal static class DeityChoiceGate
        {
            static void Postfix(BlueprintFeatureSelection __instance,UnitDescriptor __0,IFeatureSelectionItem __3,ref bool __result)
            {
                if (__result && __instance == choice && IsVessel(__0) && !AlignmentOf(__3?.Feature).HasValue) __result=false;
            }
        }
    }

    public sealed class VesselDeityPrerequisite : Prerequisite
    {
        protected override bool CheckInternal(FeatureSelectionState selectionState,UnitDescriptor unit,LevelUpState state)
            => Faith.CanEnter(unit,state);
        protected override string GetUITextInternal(UnitDescriptor unit) => Strings.L("Faith.Requirement").ToString();
    }
}
