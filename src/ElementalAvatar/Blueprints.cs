using System;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using UnityEngine;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace ElementalAvatar
{
    internal static class Blueprints
    {
        internal static BlueprintCharacterClass Kineticist;
        internal static BlueprintArchetype Archetype;
        internal static BlueprintAbilityResource Pool;
        internal static BlueprintAbility FormMenu, Dismiss;
        internal static readonly BlueprintBuff[,] Active = new BlueprintBuff[7,3];
        internal static readonly BlueprintFeature[] Training = new BlueprintFeature[3];
        internal static readonly BlueprintAbility[] Commands = new BlueprintAbility[7];
        static BlueprintFeatureSelection focusSelection;
        internal static readonly BlueprintGuid[] FocusGuids = Rules.FocusIds.Select(BlueprintGuid.Parse).ToArray();
        // KEE can add its three choices after the mod's own blueprint callback.
        internal static BlueprintFeature[] OriginalFocus => FocusGuids.Select(id =>
            focusSelection.AllFeatures.OfType<BlueprintFeature>().FirstOrDefault(f => f.AssetGuid == id)).ToArray();

        static T Make<T>(string key, Action<T> init) where T : SimpleBlueprint,new() =>
            Create<T>("ElementalAvatar_" + key, Rules.Id(key), init);
        internal static T Reference<T>(SimpleBlueprint bp) where T : BlueprintReferenceBase,new() =>
            Ref<T>(bp.AssetGuid.ToString());

        static void Label(BlueprintUnitFact fact, string key, Sprite icon)
        {
            SetField(fact, "m_DisplayName", Strings.L(key + ".name"));
            SetField(fact, "m_Description", Strings.L(key + ".desc"));
            SetField(fact, "m_DescriptionShort", NoText());
            SetField(fact, "m_Icon", icon);
            if (fact is BlueprintAbility ability)
                ability.LocalizedDuration = ability.LocalizedSavingThrow = NoText();
        }
        static BlueprintAbility Ability(string key, Sprite icon, UnitCommand.CommandType actionType)
        {
            return Make<BlueprintAbility>(key, a => {
                Label(a, key, icon);
                a.Type = AbilityType.Supernatural;
                a.Range = AbilityRange.Personal;
                a.ActionType = actionType;
                a.CanTargetSelf = true;
                a.SpellResistance = false;
            });
        }
        static LevelEntry Row(int level, params BlueprintFeatureBase[] facts)
        {
            var entry = new LevelEntry { Level = level };
            entry.SetFeatures(facts);
            return entry;
        }

        static void BuildPool(Sprite icon)
        {
            Pool = Make<BlueprintAbilityResource>("Uses", r => {
                r.LocalizedName = Strings.L("Uses.name");
                r.LocalizedDescription = Strings.L("Uses.desc");
                SetField(r, "m_Icon", icon);
                var amount = Activator.CreateInstance(FindField(typeof(BlueprintAbilityResource),"m_MaxAmount").FieldType);
                // The pool supplies one use when earned at 6 and a second at 12. Elder casts cost zero.
                SetField(amount, "BaseValue", 1);
                SetField(amount, "IncreasedByLevelStartPlusDivStep", true);
                SetField(amount, "StartingLevel", 12);
                SetField(amount, "StartingIncrease", 1);
                SetField(amount, "LevelStep", 20);
                SetField(amount, "PerStepIncrease", 0);
                SetField(amount, "m_ClassDiv", new[]{Reference<BlueprintCharacterClassReference>(Kineticist)});
                SetField(amount, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
                SetField(amount, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
                SetField(amount, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
                SetField(r, "m_MaxAmount", amount);
            });
        }

        static readonly MethodInfo CloneMethod = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
        static T Copy<T>(T component) where T : BlueprintComponent => (T)CloneMethod.Invoke(component,null);
        // Copy the native protections onto the buff so their lifetime and source are the form itself.
        static void AddDefenses(BlueprintBuff buff, int element)
        {
            var subtype = Get<BlueprintFeature>("198fd8924dabcb5478d0f78bd453c586"); // SubtypeElemental
            foreach (var protection in subtype.GetComponent<AddFacts>().Facts)
                AddComponents(buff, protection.ComponentsArray.Select(c => Copy(c)).ToArray());
            AddComponents(buff, Copy(subtype.ComponentsArray.OfType<AddMechanicsFeature>().Single()),
                Copy(subtype.ComponentsArray.OfType<AddImmunityToPrecisionDamage>().Single()));

            BlueprintFeature extra = null;
            switch (element)
            {
                case 0: extra = Get<BlueprintFeature>("11ac3433adfa74642a93111624376070"); break; // FireImmunity
                case 1: extra = Get<BlueprintFeature>("9ae23798a9284e044ad2716a772a410e"); break; // ColdImmunity
                case 3:
                    extra = Get<BlueprintFeature>("c1b26f97b974aec469613f968439e7bb"); // TripImmune
                    var airborne = Get<BlueprintFeature>("70cffb448c132fa409e49156d013b175");
                    AddComponents(buff, Copy(airborne.ComponentsArray.OfType<SpellImmunityToSpellDescriptor>().Single()),
                        Copy(airborne.ComponentsArray.OfType<BuffDescriptorImmunity>().Single()));
                    break;
            }
            if (extra != null) AddComponents(buff, extra.ComponentsArray.Select(c => Copy(c)).ToArray());
        }

        static BlueprintBuff BuildBuff(int element, int tier, BlueprintBuff template, Sprite icon)
        {
            var model = Get<BlueprintUnit>(Rules.Model(element,tier));
            if (model.Prefab == null || string.IsNullOrEmpty(model.Prefab.AssetId))
                throw new InvalidOperationException("No elemental form view for " + model.name);
            var key = Rules.Elements[element] + Rules.Tiers[tier] + "Buff";
            var buff = Make<BlueprintBuff>(key, b => {
                Label(b, key, icon);
                b.IsClassFeature = true;
                b.FxOnStart = new PrefabLink();
                EmptyFxOnRemove(b);
            });
            // Only the physical bonuses, slam weapons and native transformation animation are inherited.
            // All changes target new component instances. Linked assets are read-only.
            var shape = Copy(template.ComponentsArray.OfType<Polymorph>().Single());
            var slams = new[] {shape.MainHand,shape.OffHand}.Where(w => w != null)
                .Concat(shape.AdditionalLimbs).Select(Reference<BlueprintItemWeaponReference>).ToArray();
            if (slams.Length == 0) throw new InvalidOperationException("No elemental slam in " + template.name);
            shape.Size = Kingmaker.Enums.Size.Medium;
            SetField(shape,"m_Prefab",model.Prefab);
            SetField(shape,"m_PrefabFemale",null);
            // Both native kinetic blade and gather power reject polymorphs without KeepSlots.
            // Additional limbs carry the slams so the equipped hands keep their normal rules.
            SetField(shape,"m_KeepSlots",true);
            SetField(shape,"m_MainHand",null);
            SetField(shape,"m_OffHand",null);
            SetField(shape,"m_AdditionalLimbs",slams);
            SetField(shape,"m_Facts",Array.Empty<BlueprintUnitFactReference>());
            AddComponents(buff,shape,Copy(template.ComponentsArray.OfType<SpellDescriptorComponent>().Single()),
                new AvatarBurnReduction { Element = element });
            AddDefenses(buff, element);
            AvatarViews.Register(buff, model, Get<BlueprintUnit>(Rules.Model(element,0)));
            return buff;
        }

        internal static void BuildAll()
        {
            Kineticist = Get<BlueprintCharacterClass>(Rules.Kineticist);
            focusSelection = Get<BlueprintFeatureSelection>(Rules.FocusSelection);
            for (int i=0;i<4;i++)
                if (!focusSelection.AllFeatures.Any(f => f.AssetGuid == FocusGuids[i]))
                    throw new InvalidOperationException("Missing first elemental focus: " + Rules.Elements[i]);
            var overflow = Get<BlueprintProgression>(Rules.OverflowProgression);
            var overflowBonus = Get<BlueprintFeature>(Rules.OverflowBonus);
            if (!Kineticist.Progression.LevelEntries.Single(r => r.Level == 1).Features.Contains(overflow) ||
                !Kineticist.Progression.LevelEntries.Single(r => r.Level == 3).Features.Contains(overflowBonus))
                throw new InvalidOperationException("Native Elemental Overflow progression has changed");
            var trainingIcons = Rules.TrainingIcons.Select(id => Get<BlueprintAbility>(id).Icon).ToArray();
            var icon = trainingIcons[0];
            BuildPool(icon);
            for (int tier=0;tier<3;tier++)
            {
                var key = Rules.Tiers[tier] + "Training";
                Training[tier] = Make<BlueprintFeature>(key,f => {
                    Label(f,key,trainingIcons[tier]); f.Ranks = 1; f.IsClassFeature = true;
                });
                AddComponents(Training[tier],new AvatarTraining { Tier = tier });
            }
            FormMenu = Ability("FormMenu", icon, UnitCommand.CommandType.Standard);
            Dismiss = Ability("Dismiss", Get<BlueprintAbility>(Rules.DismissIcon).Icon, UnitCommand.CommandType.Free);
            AddComponents(Dismiss,new AvatarFormCommand { Element = -1 });
            for (int e=0;e<Rules.Elements.Length;e++)
            {
                int donor = Rules.Donor(e);
                var first = Get<BlueprintBuff>(Rules.BodyBuffs[donor,0]);
                var formIcon = e < 4 ? first.Icon : Get<BlueprintAbility>(Rules.ExpandedIcons[e-4]).Icon;
                var command = Ability(Rules.Elements[e] + "Form", formIcon, UnitCommand.CommandType.Standard);
                SetField(command,"m_Parent",Reference<BlueprintAbilityReference>(FormMenu));
                Commands[e] = command;
                var cost = new AvatarFormCost { Amount = 1 };
                SetField(cost,"m_RequiredResource",Reference<BlueprintAbilityResourceReference>(Pool));
                SetField(cost,"m_IsSpendResource",true);
                AddComponents(command,cost,new AvatarFormCommand { Element = e });
                for (int tier=0;tier<3;tier++)
                    Active[e,tier] = BuildBuff(e,tier,Get<BlueprintBuff>(Rules.BodyBuffs[donor,tier]),formIcon);
            }
            var variants = new AbilityVariants();
            SetField(variants,"m_Variants",Commands.Select(Reference<BlueprintAbilityReference>).ToArray());
            AddComponents(FormMenu,variants);
            var resources = new AddAbilityResources { RestoreAmount = true };
            SetField(resources,"m_Resource",Reference<BlueprintAbilityResourceReference>(Pool));
            var grant = new AddFacts();
            SetField(grant,"m_Facts",new[]{Reference<BlueprintUnitFactReference>(FormMenu),Reference<BlueprintUnitFactReference>(Dismiss)});
            AddComponents(Training[0],resources,grant);
            Archetype = Make<BlueprintArchetype>("Archetype", a => {
                SetField(a,"m_ParentClass",Kineticist);
                a.LocalizedName = Strings.L("Archetype.name");
                a.LocalizedDescription = a.LocalizedDescriptionShort = Strings.L("Archetype.desc");
                a.OverrideAttributeRecommendations = true;
                a.RecommendedAttributes = new[]{StatType.Charisma,StatType.Dexterity};
                a.NotRecommendedAttributes = Array.Empty<StatType>();
                a.RemoveFeatures = new[]{Row(1,overflow), Row(3,overflowBonus)};
                a.AddFeatures = Training.Select((f,i) => Row(Rules.Levels[i],f)).ToArray();
            });
            RequireOwnLocalizedStrings();
            RequireOwnBuffFx(true);
            var existing = (BlueprintArchetypeReference[])FindField(typeof(BlueprintCharacterClass),"m_Archetypes").GetValue(Kineticist);
            SetField(Kineticist,"m_Archetypes",existing.Concat(new[]{Reference<BlueprintArchetypeReference>(Archetype)}).ToArray());
        }
    }
}
