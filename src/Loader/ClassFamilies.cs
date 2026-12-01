using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Localization;
using Kingmaker.UI.MVVM._VM.CharGen.Phases.Class;
using Kingmaker.UnitLogic.Class.LevelUp;

namespace HomebrewClasses.Loader
{
    internal enum ClassFamily { Core, Base, Hybrid, Other, Occult, Prestige }

    internal static class ClassFamilies
    {
        internal static readonly string[] English = { "Core", "Base", "Hybrid", "Other", "Occult", "Prestige" };
        internal static readonly string[] Korean = { "코어", "베이스", "하이브리드", "기타", "오컬트", "프레스티지" };

        // Normal classes in the shipped BlueprintRoot.Progression.m_CharacterClasses.
        // Mods can reuse blueprint names or supply their own translations, but new classes have distinct asset IDs.
        static readonly Dictionary<BlueprintGuid, ClassFamily> gameClasses = new Dictionary<BlueprintGuid, ClassFamily>
        {
            { BlueprintGuid.Parse("f7d7eb166b3dd594fb330d085df41853"), ClassFamily.Core }, // Barbarian
            { BlueprintGuid.Parse("772c83a25e2268e448e841dcd548235f"), ClassFamily.Core }, // Bard
            { BlueprintGuid.Parse("67819271767a9dd4fbfd4ae700befea0"), ClassFamily.Core }, // Cleric
            { BlueprintGuid.Parse("610d836f3a3a9ed42a4349b62f002e96"), ClassFamily.Core }, // Druid
            { BlueprintGuid.Parse("48ac8db94d5de7645906c7d0ad3bcfbd"), ClassFamily.Core }, // Fighter
            { BlueprintGuid.Parse("e8f21e5b58e0569468e420ebea456124"), ClassFamily.Core }, // Monk
            { BlueprintGuid.Parse("bfa11238e7ae3544bbeb4d0b92e897ec"), ClassFamily.Core }, // Paladin
            { BlueprintGuid.Parse("cda0615668a6df14eb36ba19ee881af6"), ClassFamily.Core }, // Ranger
            { BlueprintGuid.Parse("299aa766dee3cbf4790da4efb8c72484"), ClassFamily.Core }, // Rogue
            { BlueprintGuid.Parse("b3a505fb61437dc4097f43c3f8f9a4cf"), ClassFamily.Core }, // Sorcerer
            { BlueprintGuid.Parse("ba34257984f4c41408ce1dc2004e342e"), ClassFamily.Core }, // Wizard
            { BlueprintGuid.Parse("0937bec61c0dabc468428f496580c721"), ClassFamily.Base }, // Alchemist
            { BlueprintGuid.Parse("3adc3439f98cb534ba98df59838f02c7"), ClassFamily.Base }, // Cavalier
            { BlueprintGuid.Parse("f5b8c63b141b2f44cbb8c2d7579c34f5"), ClassFamily.Base }, // EldritchScion
            { BlueprintGuid.Parse("f1a70d9e1b0b41e49874e1fa9052a1ce"), ClassFamily.Base }, // Inquisitor
            { BlueprintGuid.Parse("45a4607686d96a1498891b3286121780"), ClassFamily.Base }, // Magus
            { BlueprintGuid.Parse("20ce9bf8af32bee4c8557a045ab499b1"), ClassFamily.Base }, // Oracle
            { BlueprintGuid.Parse("a406d6ebea5c46bba3160246be03e96f"), ClassFamily.Base }, // Shifter
            { BlueprintGuid.Parse("1b9873f1e7bfe5449bc84d03e9c8e3cc"), ClassFamily.Base }, // Witch
            { BlueprintGuid.Parse("52dbfd8505e22f84fad8d702611f60b7"), ClassFamily.Hybrid }, // Arcanist
            { BlueprintGuid.Parse("d77e67a814d686842802c9cfd8ef8499"), ClassFamily.Hybrid }, // Bloodrager
            { BlueprintGuid.Parse("34ecd1b5e1b90b9498795791b0855239"), ClassFamily.Hybrid }, // Hunter
            { BlueprintGuid.Parse("145f1d3d360a7ad48bd95d392c81b38e"), ClassFamily.Hybrid }, // Shaman
            { BlueprintGuid.Parse("6afa347d804838b48bda16acb0573dc0"), ClassFamily.Hybrid }, // Skald
            { BlueprintGuid.Parse("c75e0971973957d4dbad24bc7957e4fb"), ClassFamily.Hybrid }, // Slayer
            { BlueprintGuid.Parse("30b5e47d47a0e37438cc5a80c96cfb99"), ClassFamily.Hybrid }, // Warpriest
            { BlueprintGuid.Parse("42a455d9ec1ad924d889272429eb8391"), ClassFamily.Occult }, // Kineticist
        };

        internal static ClassFamily Find(BlueprintCharacterClass characterClass)
        {
            if (characterClass.PrestigeClass) return ClassFamily.Prestige;
            ClassFamily family;
            return gameClasses.TryGetValue(characterClass.AssetGuid, out family) ? family : ClassFamily.Other;
        }

        internal static ClassFamily? Toggle(ClassFamily? open, ClassFamily clicked)
        {
            return open == clicked ? (ClassFamily?)null : clicked;
        }
    }

    // The game builds one root list per phase, including unavailable prestige classes.
    internal sealed class ClassFamilyList
    {
        static readonly ConditionalWeakTable<CharGenClassPhaseVM, ClassFamilyList> lists =
            new ConditionalWeakTable<CharGenClassPhaseVM, ClassFamilyList>();
        static readonly System.Reflection.FieldInfo controllerField = AccessTools.Field(typeof(CharGenClassPhaseVM), "m_LevelUpController");
        readonly Dictionary<BlueprintCharacterClass, ClassFamily> families = new Dictionary<BlueprintCharacterClass, ClassFamily>();
        internal readonly bool[] Available = new bool[ClassFamilies.English.Length];
        internal readonly bool Korean;
        internal readonly ClassFamily First;
        internal bool Usable { get { return families.Count > 0; } }

        ClassFamilyList(CharGenClassPhaseVM phase)
        {
            var controller = (LevelUpController)controllerField.GetValue(phase);
            if (phase.Mode == LevelUpState.CharBuildMode.Mythic || controller == null || controller.Unit == null || controller.Unit.IsPet) return;
            Korean = LocalizationManager.CurrentLocale.ToString() == "koKR";
            CharGenClassSelectorItemVM highest = null;
            foreach (var row in phase.ExtractNestedEntities().OfType<CharGenClassSelectorItemVM>())
            {
                if (row.Class == null || row.Class.IsMythic) continue;
                var family = ClassFamilies.Find(row.Class);
                families[row.Class] = family;
                Available[(int)family] = true;
                if (row.DisplayName != null && row.DisplayName.Any(ch => ch >= '가' && ch <= '힣')) Korean = true;
                if (row.Level > 0 && (highest == null || row.Level > highest.Level)) highest = row;
            }
            if (!Usable) return;
            var initial = phase.SelectedClassVM.Value ?? highest;
            if (initial == null || !families.TryGetValue(initial.Class, out First))
                First = (ClassFamily)Array.IndexOf(Available, true);
        }
        internal bool FamilyOf(CharGenClassSelectorItemVM row, out ClassFamily family)
        {
            family = ClassFamily.Base;
            return row != null && row.Class != null && families.TryGetValue(row.Class, out family);
        }
        internal string Label(ClassFamily family) { return (Korean ? ClassFamilies.Korean : ClassFamilies.English)[(int)family]; }
        internal static ClassFamilyList For(CharGenClassPhaseVM phase)
        {
            if (phase == null) return null;
            var list = lists.GetValue(phase, p => new ClassFamilyList(p));
            if (!list.Usable) lists.Remove(phase);
            return list;
        }
    }
}
