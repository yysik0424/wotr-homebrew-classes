using System;
using System.Linq;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using UnityEngine;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace SingingSword
{
    internal static class Blueprints
    {
        internal static BlueprintCharacterClass Skald;
        internal static BlueprintArchetype Archetype;
        internal static BlueprintFeature[] StartingWeaponFeatures;
        internal static BlueprintFeature LinkedDances;
        internal static readonly BlueprintBuff[] Lingering = new BlueprintBuff[6];
        internal static BlueprintFeatureSelection FinesseTraining;
        internal static BlueprintAbilityResource Pool;
        internal static BlueprintBuff Opening, Slow, BrokenLine, HasteEffect;
        internal static readonly BlueprintBuff[,] Active = new BlueprintBuff[6,4];
        internal static readonly BlueprintFeature[] Features = new BlueprintFeature[6];
        internal static readonly BlueprintAbility[] StartCommands = new BlueprintAbility[6];
        internal static readonly int[] Levels = {1,1,3,6,10,14};

        static T Make<T>(string key, Action<T> init) where T : SimpleBlueprint,new() =>
            Create<T>("SingingSword_"+key,Rules.Id(key),init);
        static void Label(BlueprintUnitFact f,string text,Sprite icon)
        {
            SetField(f,"m_DisplayName",Strings.L(text+".name"));
            SetField(f,"m_Description",Strings.L(text+".desc"));
            SetField(f,"m_DescriptionShort",NoText());
            SetField(f,"m_Icon",icon);
            if (f is BlueprintAbility a) a.LocalizedDuration = a.LocalizedSavingThrow = NoText();
        }
        static BlueprintBuff Buff(string key,Sprite icon)
        {
            return Make<BlueprintBuff>(key,b=>{
                Label(b,key,icon);
                b.FxOnStart=new PrefabLink();
                EmptyFxOnRemove(b);
            });
        }
        static void AddBaseEffects(BlueprintBuff buff,Dance dance)
        {
            if (dance==Dance.Offensive)
                AddComponents(buff,new BuffMovementSpeed { Value=20, Descriptor=ModifierDescriptor.Enhancement, ContextBonus=0 });
            if (dance==Dance.Defensive) AddComponents(buff,new AddCondition { Condition=UnitCondition.CantMove });
        }
        static BlueprintAbility Command(string key,string text,Sprite icon,Dance dance,ActionKind use)
        {
            var command=Make<BlueprintAbility>(key,a=>{
                Label(a,text,icon);
                a.Type=AbilityType.Extraordinary;
                a.ActionType=use==ActionKind.Enter ? UnitCommand.CommandType.Swift :
                    use==ActionKind.Sweep || use==ActionKind.Push ? UnitCommand.CommandType.Standard : UnitCommand.CommandType.Free;
                a.Range=use==ActionKind.Enter ? AbilityRange.Personal : AbilityRange.Unlimited;
                a.CanTargetSelf=use==ActionKind.Enter;
                a.CanTargetEnemies=use!=ActionKind.Enter;
                a.CanTargetPoint=use==ActionKind.Step;
                a.SpellResistance=false;
            });
            AddComponents(command,new DanceCommand { Dance=dance, Use=use });
            return command;
        }
        static void Grant(BlueprintFeature feature,params BlueprintUnitFact[] facts)
        {
            var grant=new AddFacts();
            SetField(grant,"m_Facts",facts.Select(f=>Ref<BlueprintUnitFactReference>(f.AssetGuid.ToString())).ToArray());
            AddComponents(feature,grant);
        }
        static LevelEntry Row(int level,IEnumerable<BlueprintFeatureBase> feats)
        {
            var row=new LevelEntry { Level=level };
            row.SetFeatures(feats.ToArray());
            return row;
        }

        static void BuildPool(Sprite icon)
        {
            Pool=Make<BlueprintAbilityResource>("PerformanceUses",r=>{
                r.LocalizedName=Strings.L("Archetype.name");
                r.LocalizedDescription=Strings.L("Archetype.desc");
                SetField(r,"m_Icon",icon);
                var amount=Activator.CreateInstance(FindField(typeof(BlueprintAbilityResource),"m_MaxAmount").FieldType);
                SetField(amount,"BaseValue",1);
                SetField(amount,"IncreasedByLevelStartPlusDivStep",true);
                SetField(amount,"StartingLevel",1);
                SetField(amount,"LevelStep",4);
                SetField(amount,"PerStepIncrease",1);
                SetField(amount,"m_ClassDiv",new[]{Ref<BlueprintCharacterClassReference>(Rules.Skald)});
                SetField(amount,"m_Class",Array.Empty<BlueprintCharacterClassReference>());
                SetField(amount,"m_Archetypes",Array.Empty<BlueprintArchetypeReference>());
                SetField(amount,"m_ArchetypesDiv",Array.Empty<BlueprintArchetypeReference>());
                SetField(r,"m_MaxAmount",amount);
            });
            var give=new AddAbilityResources { RestoreAmount=true };
            SetField(give,"m_Resource",Ref<BlueprintAbilityResourceReference>(Pool.AssetGuid.ToString()));
            AddComponents(Features[0],give);
        }

        internal static void BuildAll()
        {
            Skald=Get<BlueprintCharacterClass>(Rules.Skald);
            var finesse=Get<BlueprintFeature>("90e54424d682d104ab36436bd527af09");
            var weaponTraining=Make<BlueprintFeature>("FinesseProficiencies",f=>{
                Label(f,"FinesseProficiencies",finesse.Icon);
                f.Ranks=1; f.IsClassFeature=true;
            });
            var weapons=Enum.GetValues(typeof(WeaponCategory)).Cast<WeaponCategory>()
                .Where(category=>category.HasSubCategory(WeaponSubCategory.Finessable)
                    && !category.HasSubCategory(WeaponSubCategory.Natural)
                    && category!=WeaponCategory.Touch && category!=WeaponCategory.KineticBlast).ToArray();
            AddComponents(weaponTraining,new AddProficiencies { WeaponProficiencies=weapons });
            StartingWeaponFeatures=new[]{finesse,weaponTraining};
            var rogueTraining=Get<BlueprintFeatureSelection>("b78d146cea711a84598f0acef69462ea");
            FinesseTraining=Make<BlueprintFeatureSelection>("FinesseTraining",selection=>{
                IntelligenceCasting.CopyData(rogueTraining,selection);
                Label(selection,"FinesseTraining",rogueTraining.Icon ?? finesse.Icon);
            });
            HasteEffect=Get<BlueprintBuff>("17113651fa8b40c2a7bbf9721462e646");
            var icons=Rules.Icons.Select(id=>Get<BlueprintAbility>(id).Icon).ToArray();
            LinkedDances=Make<BlueprintFeature>("LinkedDances",f=>{
                Label(f,"LinkedDances",icons[4]); f.Ranks=1; f.IsClassFeature=true;
            });
            Opening=Buff("Opening",icons[0]);
            Opening.Stacking=StackingType.Stack;
            Slow=Buff("Slow",icons[2]);
            BrokenLine=Buff("Silence",icons[5]);
            AddComponents(BrokenLine,new AddCondition { Condition=UnitCondition.DisableAttacksOfOpportunity });
            for (int i=0;i<6;++i)
            {
                var dance=(Dance)i;
                string key="Dance"+i;
                var f=Make<BlueprintFeature>(key,b=>{ Label(b,key,icons[i]); b.Ranks=1; b.IsClassFeature=true; });
                Features[i]=f;
                AddComponents(f,new DanceTraining { Dance=dance });
                var lingering=Buff("Lingering"+i,icons[i]);
                Lingering[i]=lingering;
                AddBaseEffects(lingering,dance);
                AddComponents(lingering,new LingeringWindow { Dance=dance });
                StartCommands[i]=Command(key+"Start",key,icons[i],dance,ActionKind.Enter);
                Grant(f,StartCommands[i]);
                for (int j=0;j<4;++j)
                {
                    var active=Buff("Active"+i+"_"+j,icons[i]);
                    Active[i,j]=active;
                    AddBaseEffects(active,dance);
                    AddComponents(active,new DanceWindow { Dance=dance, Stage=(Movement)j });
                }
            }
            Grant(Features[1],Command("Choose","Choose",icons[1],Dance.Defensive,ActionKind.Choose));
            Grant(Features[2],Command("Sweep","Sweep",icons[2],Dance.Whirlwind,ActionKind.Sweep));
            Grant(Features[3],Command("Step","Step",icons[3],Dance.Flow,ActionKind.Step));
            Grant(Features[5],Command("Push","Push",icons[5],Dance.Breaker,ActionKind.Push));
            AddComponents(Features[0],new DanceCombat());
            BuildPool(icons[0]);
            var book=IntelligenceCasting.Book(Skald.Spellbook);
            var cantrips=IntelligenceCasting.Cantrips(Get<BlueprintFeature>(IntelligenceCasting.NativeCantrips));
            var remove=new HashSet<string>(Rules.Removed,StringComparer.Ordinal);
            remove.Add(IntelligenceCasting.NativeCantrips);
            var found=new HashSet<string>();
            var rows=new List<LevelEntry>();
            foreach (var entry in Skald.Progression.LevelEntries)
            {
                var lost=entry.Features.Where(f=>remove.Contains(f.AssetGuid.ToString())).ToList();
                if (lost.Count==0) continue;
                rows.Add(Row(entry.Level,lost));
                foreach(var fact in lost) found.Add(fact.AssetGuid.ToString());
            }
            if (!found.SetEquals(remove)) throw new InvalidOperationException("Skald performance progression changed: "+string.Join(",",remove.Except(found)));
            Archetype=Make<BlueprintArchetype>("Archetype",a=>{
                SetField(a,"m_ParentClass",Skald);
                SetField(a,"m_ReplaceSpellbook",Ref<BlueprintSpellbookReference>(book.AssetGuid.ToString()));
                a.OverrideAttributeRecommendations=true;
                a.RecommendedAttributes=new[]{StatType.Dexterity,StatType.Intelligence};
                a.NotRecommendedAttributes=Array.Empty<StatType>();
                a.LocalizedName=Strings.L("Archetype.name");
                a.LocalizedDescription=a.LocalizedDescriptionShort=Strings.L("Archetype.desc");
                a.RemoveFeatures=rows.ToArray();
                var additions=new List<(int level,BlueprintFeature feature)> { (1,cantrips), (Rules.LinkLevel,LinkedDances) };
                additions.AddRange(StartingWeaponFeatures.Select(f=>(1,f)));
                additions.AddRange(Features.Select((f,i)=>(Levels[i],f)));
                additions.AddRange(Rules.TrainingLevels.Select(level=>(level,(BlueprintFeature)FinesseTraining)));
                a.AddFeatures=additions.GroupBy(row=>row.level).OrderBy(group=>group.Key)
                    .Select(group=>Row(group.Key,group.Select(row=>row.feature))).ToArray();
            });
            RequireOwnLocalizedStrings();
            RequireOwnBuffFx(true);
            var existing=(BlueprintArchetypeReference[])FindField(typeof(BlueprintCharacterClass),"m_Archetypes").GetValue(Skald);
            SetField(Skald,"m_Archetypes",existing.Concat(new[]{Ref<BlueprintArchetypeReference>(Archetype.AssetGuid.ToString())}).ToArray());
        }
    }
}
