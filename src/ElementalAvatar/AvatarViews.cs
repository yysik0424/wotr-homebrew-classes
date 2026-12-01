using System;
using System.Collections.Generic;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.View;
using UnityEngine;

namespace ElementalAvatar
{
    // Polymorph.TryReplaceView disables normal size scaling after it spawns the donor.
    // Normalize only the new instance, before the native transition and agent attach.
    [HarmonyPatch(typeof(Polymorph),"CreatePolymorphView",new[]{typeof(UnitEntityData)})]
    internal static class AvatarViews
    {
        sealed class Model
        {
            internal Size SourceSize;
            internal BlueprintUnit Medium;
        }
        static readonly Dictionary<BlueprintBuff, Model> Models = new Dictionary<BlueprintBuff, Model>();
        static readonly AccessTools.FieldRef<UnitEntityView,Vector3> OriginalScale =
            AccessTools.FieldRefAccess<UnitEntityView,Vector3>("m_OriginalScale");
        static readonly AccessTools.FieldRef<UnitEntityView,float> Corpulence =
            AccessTools.FieldRefAccess<UnitEntityView,float>("m_Corpulence");

        internal static void Register(BlueprintBuff buff, BlueprintUnit source, BlueprintUnit medium)
        {
            if (medium.Size != Size.Medium || source.Size < Size.Medium)
                throw new InvalidOperationException("Unexpected avatar model size: " + source.name + " / " + medium.name);
            Models.Add(buff,new Model { SourceSize = source.Size, Medium = medium });
        }

        internal static float MediumScale(Size source, float reductionStep) =>
            Mathf.Pow(reductionStep, (int)source - (int)Size.Medium);

        static void Postfix(Polymorph __instance, UnitEntityView __result)
        {
            if (!(__instance.OwnerBlueprint is BlueprintBuff buff) || !Models.TryGetValue(buff,out var model)
                || __result == null || model.SourceSize == Size.Medium) return;
            var mediumView = model.Medium.Prefab.Load();
            if (mediumView == null)
                throw new InvalidOperationException("Missing medium avatar view: " + model.Medium.name);
            // Awake captures original local scale. UpdateScaleImmediately reapplies that baseline
            // after load/visibility changes. Corpulence is read separately for reach and pathing.
            var scale = __result.transform.localScale * MediumScale(model.SourceSize,__result.ResultReduceSizeScaleStep);
            OriginalScale(__result) = scale;
            __result.transform.localScale = scale;
            Corpulence(__result) = Corpulence(mediumView);
        }
    }
}
