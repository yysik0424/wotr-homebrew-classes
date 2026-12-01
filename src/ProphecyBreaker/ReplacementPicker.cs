using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UI.MVVM._ConsoleView.Common.MessageModal;
using Kingmaker.UI.MVVM._PCView.Common.MessageModal;
using Kingmaker.UI.MVVM._VM.MessageBox;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.MVVM;
using TMPro;
using UnityEngine;
using WotrClassMod.Common;

namespace ProphecyBreaker
{
    public sealed class ReplacementPicker
    {
        static ReplacementPicker current;
        static readonly AccessTools.FieldRef<MessageModalVM, Action<MessageModalBase.ButtonType>> closeHandler =
            AccessTools.FieldRefAccess<MessageModalVM, Action<MessageModalBase.ButtonType>>(
                typeof(MessageModalVM).GetField("m_OnClose", BindingFlags.Instance | BindingFlags.NonPublic));
        readonly BlueprintAbility incoming;
        readonly BlueprintAbility[] choices;
        readonly Func<bool> active;
        readonly string title;
        Action<BlueprintAbility> confirm;
        ResearchPickerInput input;
        int selected;

        ReplacementPicker(BlueprintAbility spell, BlueprintAbility[] choices, Func<bool> active,
            Action<BlueprintAbility> confirm, string title)
        {
            incoming = spell;
            this.choices = choices;
            this.active = active;
            this.confirm = confirm;
            this.title = title;
        }

        internal static bool Pending(BlueprintAbility spell) => current != null && current.incoming == spell;

        internal static void Open(int tier, BlueprintAbility spell, BlueprintAbility[] choices,
            Func<bool> active, Action<BlueprintAbility> confirm)
        {
            if (choices.Length == 0 || !active()) return;
            current?.input?.DeclineIfBound();
            var title = string.Format(Strings.Resolve(ModContext.StringPrefix + "Replace"), tier, PlainName(spell.Name));
            var picker = new ReplacementPicker(spell, choices, active, confirm, title);
            current = picker;
            UIUtility.ShowMessageBox(picker.Body(), MessageModalBase.ModalType.Dialog, picker.Closed,
                picker.Clicked, yesLabel: Strings.Resolve(ModContext.StringPrefix + "ConfirmReplacement"),
                noLabel: Strings.Resolve(ModContext.StringPrefix + "Cancel"));
        }

        static string PlainName(string name) => (name ?? string.Empty).Replace('<', '＜').Replace('>', '＞');

        string Body()
        {
            var text = new StringBuilder(title).AppendLine().AppendLine();
            // Ordinary tiers hold four spells. Older or modded books can contain more.
            int start = selected / Rules.Capacity * Rules.Capacity;
            int end = Math.Min(choices.Length, start + Rules.Capacity);
            for (int i = start; i < end; i++)
            {
                text.Append("<link=\"spell-").Append(i.ToString(CultureInfo.InvariantCulture)).Append("\">");
                if (i == selected) text.Append("<b><mark=#B38D4438>›  ");
                text.Append(PlainName(choices[i].Name));
                if (i == selected) text.Append("  </mark></b>");
                text.Append("</link>");
                if (i + 1 < end) text.AppendLine();
            }
            if (choices.Length > Rules.Capacity)
            {
                text.AppendLine().AppendLine();
                if (start > 0) text.Append("<link=\"prev\">◀</link>   ");
                text.Append(start / Rules.Capacity + 1).Append(" / ").Append((choices.Length - 1) / Rules.Capacity + 1);
                if (end < choices.Length) text.Append("   <link=\"next\">▶</link>");
            }
            return text.ToString();
        }

        internal bool Valid => ReferenceEquals(this, current) && active();

        internal void Select(int index)
        {
            if (index == selected || index < 0 || index >= choices.Length) return;
            selected = index;
            input?.Refresh(Body());
        }

        internal void Move(int delta) => Select(selected + delta);

        void Clicked(TMP_LinkInfo link) => SelectLink(link.GetLinkID());

        internal void SelectLink(string id)
        {
            if (!Valid) return;
            int page = selected / Rules.Capacity;
            if (id == "prev") Select((page - 1) * Rules.Capacity);
            else if (id == "next") Select((page + 1) * Rules.Capacity);
            else if (id != null && id.StartsWith("spell-", StringComparison.Ordinal) &&
                int.TryParse(id.Substring(6), NumberStyles.None, CultureInfo.InvariantCulture, out int index) &&
                index / Rules.Capacity == page) Select(index);
        }

        void Closed(MessageModalBase.ButtonType result)
        {
            var commit = result == MessageModalBase.ButtonType.Yes && Valid ? confirm : null;
            var outgoing = choices[selected];
            Release();
            commit?.Invoke(outgoing);
        }

        void Release()
        {
            if (ReferenceEquals(this, current)) current = null;
            confirm = null;
            if (input != null) { input.Detach(); input = null; }
        }

        internal static void Bind(ViewBase<MessageModalVM> view, TextMeshProUGUI label)
        {
            var vm = (MessageModalVM)view.GetViewModel();
            if (!(closeHandler(vm)?.Target is ReplacementPicker picker)) return;
            // Input-mode changes rebind the same model to a different native prefab.
            if (picker.input != null) picker.input.Detach();
            picker.input = label.gameObject.AddComponent<ResearchPickerInput>();
            picker.input.Bind(picker, view, vm, label);
            picker.input.Refresh(picker.Body());
        }

        internal static void Disposed(MessageModalVM vm) => (closeHandler(vm)?.Target as ReplacementPicker)?.Release();
    }

    public sealed class ResearchPickerInput : MonoBehaviour
    {
        ReplacementPicker picker;
        ViewBase<MessageModalVM> view;
        MessageModalVM model;
        TextMeshProUGUI label;
        int openedFrame;

        internal void Bind(ReplacementPicker owner, ViewBase<MessageModalVM> view, MessageModalVM model, TextMeshProUGUI label)
        {
            picker = owner;
            this.view = view;
            this.model = model;
            this.label = label;
            openedFrame = Time.frameCount;
        }

        internal void Refresh(string text) { label.text = text; }
        internal void Detach() { picker = null; Destroy(this); }

        internal void DeclineIfBound()
        {
            if (picker != null && view.isActiveAndEnabled && ReferenceEquals(view.GetViewModel(), model))
                model.OnDeclinePressed();
        }

        void Update()
        {
            if (picker == null || !view.isActiveAndEnabled || !ReferenceEquals(view.GetViewModel(), model)) return;
            if (!picker.Valid) { model.OnDeclinePressed(); return; }
            if (openedFrame == Time.frameCount) return;
            if (view is MessageModalConsoleView)
            {
                var player = GamePad.Instance.Player;
                if (player.GetButtonDown(RewiredConsts.Action.DPadUp)) picker.Move(-1);
                else if (player.GetButtonDown(RewiredConsts.Action.DPadDown)) picker.Move(1);
                return;
            }
            float wheel = Input.mouseScrollDelta.y;
            if (wheel > 0 || Input.GetKeyDown(KeyCode.UpArrow)) picker.Move(-1);
            else if (wheel < 0 || Input.GetKeyDown(KeyCode.DownArrow)) picker.Move(1);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) model.OnAcceptPressed();
        }
    }

    [HarmonyPatch]
    internal static class ResearchPickerView
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(MessageModalPCView), "BindViewImplementation");
            yield return AccessTools.DeclaredMethod(typeof(MessageModalConsoleView), "BindViewImplementation");
        }
        static void Postfix(ViewBase<MessageModalVM> __instance, TextMeshProUGUI ___m_MessageText) =>
            ReplacementPicker.Bind(__instance, ___m_MessageText);
    }

    [HarmonyPatch(typeof(MessageModalVM), "DisposeImplementation")]
    internal static class ResearchPickerDisposed
    {
        static void Postfix(MessageModalVM __instance) => ReplacementPicker.Disposed(__instance);
    }
}
