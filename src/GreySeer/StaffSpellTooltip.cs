using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UI.MVVM._VM.Tooltip.Bricks;
using Kingmaker.UI.MVVM._VM.Tooltip.Templates;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Owlcat.Runtime.UI.Tooltips;
using WotrClassMod.Common;

namespace GreySeer
{
    internal static class StaffSpellTooltip
    {
        static BlueprintAbility Stored(Buff buff, string staffId = null)
        {
            if (buff == null || buff.Blueprint != StaffStorage.Loaded) return null;
            foreach (var component in buff.SelectComponentsWithRuntime<ChargedStaff>())
            {
                var state = component.GetData<ChargedStaff.State>();
                if (!string.IsNullOrEmpty(state?.StaffId) && (staffId == null || staffId == state.StaffId))
                    return state.Spell?.Blueprint;
            }
            return null;
        }

        static BlueprintAbility OnStaff(ItemEntity staff)
        {
            if (StaffStorage.Loaded == null || !Weapons.IsStaff(staff) || string.IsNullOrEmpty(staff.UniqueId)) return null;
            var wielder = (staff.HoldingSlot as HandSlot)?.Owner?.Unit;
            return Stored(wielder?.Buffs.GetBuff(StaffStorage.Loaded), staff.UniqueId);
        }

        static void Show(BlueprintAbility spell, ref IEnumerable<ITooltipBrick> body)
        {
            if (spell == null) return;
            var label = string.Format(Strings.Resolve(WotrClassMod.Common.ModContext.StringPrefix + "staffLoaded.spell"), spell.Name);
            body = new ITooltipBrick[] { new TooltipBrickText(label, TooltipTextType.Bold) }.Concat(body);
        }

        [HarmonyPatch(typeof(TooltipTemplateItem), nameof(TooltipTemplateItem.GetBody))]
        static class ItemTooltip
        {
            static void Postfix(ItemEntity ___m_Item, ref IEnumerable<ITooltipBrick> __result) =>
                Show(OnStaff(___m_Item), ref __result);
        }

        [HarmonyPatch(typeof(TooltipTemplateBuff), nameof(TooltipTemplateBuff.GetBody))]
        static class BuffTooltip
        {
            static void Postfix(Buff ___Buff, ref IEnumerable<ITooltipBrick> __result) =>
                Show(Stored(___Buff), ref __result);
        }
    }
}
