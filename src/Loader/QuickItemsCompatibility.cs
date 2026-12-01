using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using TurnBased.Controllers;

namespace HomebrewClasses.Loader
{
    internal static class QuickItemsCompatibility
    {
        const string Mod = "NWN2QuickItems";
        static Assembly pending;
        static Action<string> log;

        internal static void Watch(Action<string> info)
        {
            log = info;
            AppDomain.CurrentDomain.AssemblyLoad += AssemblyLoaded;
            var existing = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == Mod);
            if (existing != null) Interlocked.Exchange(ref pending, existing);
        }

        static void AssemblyLoaded(object sender, AssemblyLoadEventArgs e)
        {
            if (e.LoadedAssembly.GetName().Name == Mod) Interlocked.Exchange(ref pending, e.LoadedAssembly);
        }

        internal static void Tick(Action<string> error)
        {
            var assembly = Interlocked.Exchange(ref pending, null);
            if (assembly == null) return;
            AppDomain.CurrentDomain.AssemblyLoad -= AssemblyLoaded;
            var harmony = new Harmony("HomebrewClasses.QuickItems");
            try
            {
                var type = assembly.GetType(Mod + ".UI.MVVM.VMs.Elements.SpellElementBaseVM", true);
                var click = AccessTools.DeclaredMethod(type, "Click", new[] { typeof(bool) });
                var hover = AccessTools.DeclaredMethod(type, "OnHover", new[] { typeof(bool) });
                if (click == null || hover == null || AccessTools.Field(type, "ItemSlot")?.FieldType != typeof(MechanicActionBarSlotItem))
                    throw new MissingMemberException(type.FullName, "Click/OnHover/ItemSlot");
                harmony.Patch(hover, prefix: new HarmonyMethod(typeof(QuickItemsCompatibility), nameof(BindHoverActor)));
                harmony.Patch(click, prefix: new HarmonyMethod(typeof(QuickItemsCompatibility), nameof(Drink)));
                log("NWN2 QuickItems: potion and hover handlers installed.");
            }
            catch (Exception ex)
            {
                harmony.UnpatchAll(harmony.Id);
                error("NWN2 QuickItems compatibility: " + ex);
            }
        }

        static UnitEntityData Selected()
        {
            var selection = Game.Instance?.SelectionCharacter;
            if (selection == null || !selection.IsSingleSelected) return null;
            var actor = selection.CurrentSelectedCharacter;
            return actor != null && actor.IsDirectlyControllable ? actor : null;
        }

        static bool BindHoverActor(bool __0, MechanicActionBarSlotItem ___ItemSlot)
        {
            if (___ItemSlot?.Item == null) return false;
            // On exit clear the preview for the same unit that received the enter event.
            var actor = __0 ? Selected() : ___ItemSlot.Unit ?? Selected();
            if (actor == null) return false;
            ___ItemSlot.Unit = actor;
            return true;
        }

        static bool Drink(bool __0, MechanicActionBarSlotItem ___ItemSlot)
        {
            var item = ___ItemSlot?.Item;
            if (__0 || item?.Blueprint.Type != UsableItemType.Potion) return true;
            var ability = item.Blueprint.Ability;
            if (ability == null || (!ability.CanTargetSelf && ability.Range != AbilityRange.Personal)) return true;

            var actor = Selected();
            if (actor == null)
                return Block("물약을 마실 캐릭터 한 명을 선택하세요.", "Select one character to drink the potion.");
            if (!item.IsIdentified || item.Count <= 0 || item.Collection == null ||
                (item.Collection != Game.Instance.Player.Inventory && item.Collection != actor.Inventory) ||
                (item.HoldingSlot != null && item.HoldingSlot.Owner != actor.Descriptor))
                return Block("선택한 캐릭터가 사용할 수 있는 물약이 아닙니다.", "This potion is unavailable to the selected character.");

            if (!Game.Instance.Player.IsInCombat)
            {
                // Match the stock inventory Use button, including its caster and target rules.
                var user = item.IsUsableFromInventory ? item.GetBestAvailableUser() : null;
                int before = actor.Damage;
                if (user == null || !item.TryUseFromInventory(user, actor))
                    return Block("현재 이 물약을 마실 수 없습니다.", "This potion cannot be used right now.");
                log($"NWN2 QuickItems: used {item.Blueprint.name} on {actor.UniqueId}, wounds {before} -> {actor.Damage} at inventory dispatch.");
                EventBus.RaiseEvent<IUIUnitStatsRefresh>(h => h.Refresh());
                return false;
            }

            if (CombatController.IsInTurnBasedCombat() && !actor.IsCurrentUnit())
                return Block("현재 턴인 캐릭터를 선택하세요.", "Select the character whose turn it is.");
            var slots = actor.Body.QuickSlots;
            ItemEntityUsable equipped = item;
            if (item.HoldingSlot == null)
            {
                var available = slots.Where(s => s != null && s.Active && s.CanInsertItem(item));
                var belt = available.FirstOrDefault(s => s.MaybeItem == null) ?? available.LastOrDefault();
                if (belt == null || !belt.InsertItem(item))
                    return Block("물약을 장착할 수 있는 허리띠 칸이 없습니다.", "No available belt slot can equip this potion.");
                // InsertItem splits a stack. The native action must reference the belt's single bottle.
                equipped = belt.MaybeItem as ItemEntityUsable;
                if (equipped == null || equipped.Blueprint != item.Blueprint)
                    return Block("허리띠의 물약을 확인할 수 없습니다.", "The equipped potion could not be found.");
            }
            else if (!slots.Any(s => s == item.HoldingSlot && s.Active))
                return Block("이 물약은 활성 허리띠 칸에 있어야 합니다.", "This potion must be in an active belt slot.");
            new MechanicActionBarSlotItem { Item = equipped, Unit = actor }.OnClick();
            return false;
        }

        static bool Block(string korean, string english)
        {
            var message = ActionChecks.Hangul(Kingmaker.Blueprints.Root.Strings.UIStrings.Instance.TurnBasedTexts.NotEnoughActionsMessage) ? korean : english;
            EventBus.RaiseEvent<IWarningNotificationUIHandler>(h => h.HandleWarning(message, true));
            return false;
        }
    }
}
