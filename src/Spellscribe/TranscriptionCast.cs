using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using WotrClassMod.Common;

namespace Spellscribe
{
    // A runtime-only native conversion, attached to the actual prepared slot selected by
    // the player. The saved feature owns the recording; opening this menu never spends it.
    internal sealed class TranscriptionCast : AbilityData
    {
        static readonly PropertyInfo SlotParameter = AccessTools.Property(typeof(AbilityData), nameof(ParamSpellSlot));
        readonly TranscriptionObserver.Margin margin;
        readonly int revision;
        readonly Spellbook book;

        internal TranscriptionCast(SpellSlot slot, BlueprintAbility spell, TranscriptionObserver.Margin state)
            : base(slot.SpellShell, spell)
        {
            margin = state;
            revision = state.Revision;
            book = slot.SpellShell.Spellbook;
            // ParamSpellSlot also makes the generated action runtime-only in Owlcat's action bar.
            SlotParameter.SetValue(this, slot, null);
            MetamagicData = null;
            MagicHackData = null;
            OverrideSpellLevel = slot.SpellLevel;
        }

        internal static IEnumerable<AbilityData> Options(AbilityData source, Spellbook book, TranscriptionObserver.Margin state)
        {
            if (state.SpellId == null || state.Tier != source.SpellLevel || source.ConvertedFrom != null) yield break;
            var recorded = BlueprintUtil.Get<BlueprintAbility>(state.SpellId);
            if (state.Tier > book.MaxSpellLevel || book.GetSpontaneousSlots(state.Tier) <= 0) yield break;
            foreach (var slot in book.GetMemorizedSpellSlots(state.Tier))
                if (slot.Available && slot.IsMainSlot && slot.SpellShell != null && slot.SpellShell.Equals(source))
                {
                    yield return new TranscriptionCast(slot, recorded, state);
                    yield break;
                }
        }

        internal bool Ready()
        {
            return ReferenceEquals(margin, Transcription.FindMargin(Caster.Unit)) && IsCurrent();
        }

        internal bool IsCurrent()
        {
            return margin.Revision == revision && margin.SpellId == Blueprint.AssetGuid.ToString() &&
                margin.Tier == ParamSpellSlot.SpellLevel && margin.Tier <= book.MaxSpellLevel &&
                book.GetSpontaneousSlots(margin.Tier) > 0 && ParamSpellSlot.Available &&
                ReferenceEquals(ParamSpellSlot.SpellShell, ConvertedFrom) && ReferenceEquals(Spellbook, book) &&
                book.GetMemorizedSpellSlots(margin.Tier).Any(s => ReferenceEquals(s, ParamSpellSlot));
        }

        internal void Pay()
        {
            if (!IsCurrent()) throw new InvalidOperationException("Spellscribe: payment requested for an expired transcription or spell slot.");
            if (!book.Spend(ConvertedFrom)) throw new InvalidOperationException("Cannot spend the shared spell slot.");
            margin.Record(null, 0);
        }
    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetConversions))]
    static class TranscriptionOptions
    {
        static void Postfix(AbilityData __instance, ref IEnumerable<AbilityData> __result)
        {
            if (Blueprints.Book == null || __instance.SpellbookBlueprint != Blueprints.Book ||
                __instance.ConvertedFrom != null || __instance.Caster == null) return;
            var book = __instance.Spellbook;
            var margin = Transcription.FindMargin(__instance.Caster.Unit);
            if (book == null || margin?.SpellId == null || margin.Tier != __instance.SpellLevel) return;
            __result = __result.Concat(TranscriptionCast.Options(__instance, book, margin));
        }
    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.Name), MethodType.Getter)]
    static class TranscriptionChoiceName
    {
        static void Postfix(AbilityData __instance, ref string __result)
        {
            if (__instance is TranscriptionCast cast)
                __result = string.Format(Strings.L("Transcription.Cast").ToString(), __result,
                    cast.SpellLevel);
        }
    }

    [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetAvailableForCastCount))]
    static class TranscriptionAvailability
    {
        static void Postfix(AbilityData __instance, ref int __result)
        {
            if (__instance is TranscriptionCast cast)
                __result = cast.Ready() && __result != 0 ? 1 : 0;
        }
    }

    // Commit through the prepared source spell so the native arcanist book spends one shared use.
    [HarmonyPatch(typeof(AbilityData), "SpendFromSpellbook")]
    static class TranscriptionPayment
    {
        static bool Prefix(AbilityData __instance)
        {
            if (!(__instance is TranscriptionCast cast)) return true;
            cast.Pay();
            Transcription.Refresh();
            return false;
        }
    }
}
