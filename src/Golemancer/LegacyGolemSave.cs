using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json;
using static WotrClassMod.Common.BlueprintUtil;

namespace Golemancer
{
    // Keep the old serialized type and IDs so removing a feature does not break saves.
    public sealed class UnitPartGolemFusion : UnitPart
    {
        [JsonProperty] public bool HiddenByUs;
        [JsonProperty] public string PetId;
    }

    public sealed class SharedImmunityGrantData
    {
        [JsonProperty] public List<UnitFact> Added = new List<UnitFact>();
    }

    public sealed class SharedImmunityGrant : UnitBuffComponentDelegate<SharedImmunityGrantData>
    {
        protected override void OnDeactivate()
        {
            foreach (var fact in Data.Added.ToArray())
                if (fact != null && Owner.Facts.List.Contains(fact)) Owner.Descriptor.RemoveFact(fact);
            Data.Added.Clear();
        }
    }

    internal static class LegacyGolemSave
    {
        static readonly HashSet<BlueprintGuid> retired = new HashSet<BlueprintGuid>();

        static BlueprintBuff OldBuff(string id)
        {
            var b = Create<BlueprintBuff>("GolemancerRetiredBuff_" + id, id, x =>
            {
                Taunt.NoNames(x);
                EmptyFxOnRemove(x);
                SetField(x, "m_Flags", Enum.Parse(FindField(typeof(BlueprintBuff), "m_Flags").FieldType, "HiddenInUi"));
            });
            retired.Add(b.AssetGuid);
            return b;
        }

        internal static void Build()
        {
            var features = MaterialCatalog.Keys.Select(MaterialCatalog.FusionStatFeature)
                .Concat(new[] {Guids.FusionFeature, Guids.SharedImmunityFeature});
            foreach (string id in features)
                retired.Add(Create<BlueprintFeature>("GolemancerRetiredFeature_" + id, id, x =>
                {
                    Taunt.NoNames(x);
                    x.HideInUI = true;
                    x.HideInCharacterSheetAndLevelUp = true;
                }).AssetGuid);
            OldBuff(Guids.FusionControlBuff);
            retired.Add(Create<BlueprintActivatableAbility>("GolemancerRetiredToggle", Guids.FusionToggle, x =>
            {
                Taunt.NoNames(x);
                x.HiddenInUI = true;
                SetField(x, "m_Buff", Ref<BlueprintBuffReference>(Guids.FusionControlBuff));
            }).AssetGuid);
            foreach (string id in new[] {Guids.SharedImmunityAdamantine, Guids.SharedImmunityGreaterGold, Guids.SharedImmunityMithral})
                AddComponents(OldBuff(id), new SharedImmunityGrant());
            foreach (string key in MaterialCatalog.Keys)
            {
                var formerForm = OldBuff(MaterialCatalog.FusionFormGuid(key));
                // A serialized active form must let the engine restore its original body and view on removal.
                var shape = CloneKit.Copy(Materials.BuffOf(key).GetComponent<Polymorph>());
                SetField(shape, "m_Facts", new BlueprintUnitFactReference[0]);
                AddComponents(formerForm, shape);
            }
        }

        internal static bool RestoreHidden(UnitPartGolemFusion old, UnitPartGolemMaster owner, Func<string, bool> unhide)
        {
            if (old == null || !old.HiddenByUs) return true;
            string id = string.IsNullOrEmpty(old.PetId) ? owner.GolemId : old.PetId;
            if (string.IsNullOrEmpty(id) || !unhide(id)) return false;
            old.HiddenByUs = false;
            owner.Called = true;
            return true;
        }

        internal static void Restore(UnitEntityData master, UnitPartGolemMaster owner)
        {
            if (owner.LegacyRecoveryComplete || !string.IsNullOrEmpty(master.PreviewOf.Id)) return;
            var old = master.Get<UnitPartGolemFusion>();
            bool petRestored = RestoreHidden(old, owner, id =>
            {
                var pet = master.Pets.Select(p => p.Entity).FirstOrDefault(p => p != null && p.UniqueId == id && GolemMaster.IsOurGolem(p));
                var companion = pet?.Get<UnitPartPet>();
                if (companion == null) return false;
                companion.SetHidden(false);
                return true;
            });
            foreach (var fact in master.Facts.List.OfType<UnitFact>().Where(f => retired.Contains(f.Blueprint.AssetGuid)).ToArray())
                if (master.Facts.List.Contains(fact)) master.Descriptor.RemoveFact(fact);
            foreach (var buff in SlamLimbs.OursOn(master).Concat(Overdrive.EffectsOn(master)).ToArray())
                buff.Remove();
            master.Buffs.RemoveFact(Taunt.AreaBuff);
            master.Buffs.RemoveFact(Taunt.MarkerBuff);
            if (!petRestored) return;
            if (old != null) master.Remove<UnitPartGolemFusion>();
            owner.LegacyRecoveryComplete = true;
        }
    }
}
