using System;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Designers.Mechanics.Facts;
using WotrClassMod.Common;
using static WotrClassMod.Common.BlueprintUtil;

namespace SingingSword
{
    internal static class IntelligenceCasting
    {
        internal const string NativeCantrips="aea30d43abf590142a750e72db08df7b";
        // Copy serialized book/feature data while keeping the new blueprint identity. Components
        // need a separate owner, including the disabled legacy Charisma binding on Skald cantrips.
        internal static void CopyData(BlueprintScriptableObject source,BlueprintScriptableObject target)
        {
            for(var t=source.GetType(); t!=typeof(BlueprintScriptableObject); t=t.BaseType)
                foreach(var field in t.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))
                    if (!field.IsInitOnly && !field.IsNotSerialized) field.SetValue(target,field.GetValue(source));
        }
        static void Components(BlueprintScriptableObject source,BlueprintScriptableObject target)
        {
            foreach(var component in source.ComponentsArray)
            {
                var copy=(BlueprintComponent)Memberwise.Invoke(component,null);
                if(copy is BindAbilitiesToClass binding) binding.Stat=StatType.Intelligence;
                AddComponents(target,copy);
            }
        }
        static readonly MethodInfo Memberwise=typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic);
        internal static BlueprintSpellbook Book(BlueprintSpellbook source)
        {
            var book=Create<BlueprintSpellbook>("SingingSword_Book",Rules.Id("Book"),b=>{
                CopyData(source,b);
                b.Name=Strings.L("Book.name");
                b.CastingAttribute=StatType.Intelligence;
            });
            Components(source,book);
            return book;
        }
        internal static BlueprintFeature Cantrips(BlueprintFeature source)
        {
            var feature=Create<BlueprintFeature>("SingingSword_Cantrips",Rules.Id("Cantrips"),f=>{
                CopyData(source,f);
                SetField(f,"m_DisplayName",Strings.L("Cantrips.name"));
                SetField(f,"m_Description",Strings.L("Cantrips.desc"));
                SetField(f,"m_DescriptionShort",NoText());
            });
            Components(source,feature);
            return feature;
        }
    }
}
