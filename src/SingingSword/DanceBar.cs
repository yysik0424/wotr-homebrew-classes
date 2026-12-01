using System;
using System.Collections.Generic;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.MVVM._PCView.ActionBar;
using Kingmaker.UI.MVVM._VM.ActionBar;
using Kingmaker.UI.UnitSettings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WotrClassMod.Common;

namespace SingingSword
{
    // Keep the extra row outside the native hotbar inventory. Its slots belong to this view only.
    internal sealed class DanceBar : MonoBehaviour
    {
        const float CellWidth=68f, CellHeight=64f, CaptionHeight=20f, Gap=3f;
        const float Width=6*(CellWidth+Gap)+Gap;
        static readonly Color Back=new Color(.08f,.07f,.06f,.93f);
        static readonly Color Gold=new Color(.83f,.66f,.33f,1f);
        static readonly Color Muted=new Color(.43f,.43f,.43f,1f);
        readonly Vector3[] corners=new Vector3[4];
        readonly Button[] buttons=new Button[6];
        readonly Image[] frames=new Image[6], icons=new Image[6];
        readonly TextMeshProUGUI[] labels=new TextMeshProUGUI[6], unlocks=new TextMeshProUGUI[6];
        readonly MechanicActionBarSlotAbility[] slots=new MechanicActionBarSlotAbility[6];
        RectTransform window, mainRow;
        List<ActionBarBaseSlotView> nativeSlots;
        TMP_FontAsset font;
        TextMeshProUGUI caption;
        ActionBarVM model;
        UnitEntityData displayed;
        float nextRefresh;
        Kingmaker.Localization.LocalizedString nextLabel;
        string nextFormat,activeFormat,lockedFormat;
        readonly string[] names=new string[6];


        internal void Bind(ActionBarVM vm,RectTransform anchor,List<ActionBarBaseSlotView> slots,TMP_FontAsset uiFont)
        {
            Unbind();
            model=vm; mainRow=anchor; nativeSlots=slots; font=uiFont;
            nextRefresh=0;
        }
        internal void Unbind()
        {
            model=null; displayed=null; Array.Clear(slots,0,slots.Length);
            mainRow=null; nativeSlots=null;
            if(window!=null) { window.gameObject.SetActive(false); Destroy(window.gameObject); }
            window=null;
        }
        internal static bool HasArchetype(UnitEntityData unit) =>
            Blueprints.Archetype!=null && unit?.Progression?.GetClassData(Blueprints.Skald)?.Archetypes.Contains(Blueprints.Archetype)==true;
        internal static MechanicActionBarSlotAbility Slot(UnitEntityData unit,int index,MechanicActionBarSlotAbility cached=null)
        {
            var blueprint=Blueprints.StartCommands[index];
            var ability=unit.Abilities.GetAbility(blueprint);
            if(ability==null) return null;
            if(cached!=null && cached.Unit==unit && cached.Ability==ability.Data) return cached;
            return new MechanicActionBarSlotAbility { Unit=unit, Ability=ability.Data };
        }
        internal static bool CanPress(UnitEntityData unit,int index,MechanicActionBarSlotAbility slot) =>
            slot!=null && slot.Unit==unit && slot.Ability.Blueprint==Blueprints.StartCommands[index] &&
            slot.Ability.Blueprint.GetComponent<DanceCommand>().IsCasterRestrictionPassed(unit) && slot.IsPossibleActive();
        internal static bool Press(UnitEntityData displayed,UnitEntityData selected,int index,MechanicActionBarSlotAbility cached)
        {
            if(selected==null || selected!=displayed || !HasArchetype(selected)) return false;
            var slot=Slot(selected,index,cached);
            if(!CanPress(selected,index,slot)) return false;
            slot.OnClick();
            return true;
        }
        void Click(int index)
        {
            Press(displayed,model?.SelectedUnit.Value,index,slots[index]);
            nextRefresh=0;
        }
        static RectTransform Box(string name,Transform parent)
        {
            var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            return rect;
        }
        static void Stretch(RectTransform rect,float left,float bottom,float right,float top)
        {
            rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(left,bottom); rect.offsetMax=new Vector2(-right,-top);
        }
        TextMeshProUGUI Label(RectTransform parent,float size)
        {
            var rect=Box("Label",parent); Stretch(rect,1,0,1,0);
            var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
            if(font!=null) label.font=font;
            label.fontSize=size; label.alignment=TextAlignmentOptions.Center;
            label.enableWordWrapping=false; label.raycastTarget=false;
            return label;
        }
        void Build()
        {
            window=Box("Singing Sword dances",transform);
            window.pivot=new Vector2(.5f,0f);
            window.anchorMin=window.anchorMax=((RectTransform)transform).pivot;
            window.sizeDelta=new Vector2(Width,CellHeight+CaptionHeight+Gap*2);
            var panel=window.gameObject.AddComponent<Image>(); panel.color=Back; panel.raycastTarget=false;
            window.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            caption=Label(window,15); Stretch(caption.rectTransform,2,CellHeight+Gap,2,1);
            for(int i=0;i<buttons.Length;i++)
            {
                int index=i;
                var cell=Box("Dance "+(i+1),window);
                cell.anchorMin=cell.anchorMax=cell.pivot=Vector2.zero;
                cell.anchoredPosition=new Vector2(Gap+i*(CellWidth+Gap),Gap);
                cell.sizeDelta=new Vector2(CellWidth,CellHeight);
                frames[i]=cell.gameObject.AddComponent<Image>();
                buttons[i]=cell.gameObject.AddComponent<Button>();
                buttons[i].targetGraphic=frames[i];
                buttons[i].onClick.AddListener(()=>Click(index));
                var icon=Box("Icon",cell); Stretch(icon,3,17,3,3);
                icons[i]=icon.gameObject.AddComponent<Image>(); icons[i].preserveAspect=true; icons[i].raycastTarget=false;
                labels[i]=Label(cell,12); Stretch(labels[i].rectTransform,1,0,1,CellHeight-17);
                unlocks[i]=Label(cell,15); Stretch(unlocks[i].rectTransform,1,17,1,2);
            }
        }
        void Localize(string format)
        {
            nextFormat=format;
            activeFormat=Strings.L("Bar.active").ToString();
            lockedFormat=Strings.L("Bar.locked").ToString();
            for(int i=0;i<names.Length;i++) names[i]=Strings.L("Bar.dance"+i).ToString();

        }
        void Position()
        {
            // Reserve the space occupied by visible native slots, including extra horizontal rows.
            // Side columns outside the width of the dance row do not affect its height.
            var parent=(RectTransform)transform;
            mainRow.GetWorldCorners(corners);
            var left=parent.InverseTransformPoint(corners[0]);
            var right=parent.InverseTransformPoint(corners[2]);
            float center=(left.x+right.x)*.5f, top=right.y;
            if(nativeSlots!=null) foreach(var native in nativeSlots)
            {
                if(native==null || !native.gameObject.activeInHierarchy) continue;
                var rect=native.transform as RectTransform;
                if(rect==null) continue;
                rect.GetWorldCorners(corners);
                var a=parent.InverseTransformPoint(corners[0]); var b=parent.InverseTransformPoint(corners[2]);
                if(a.x<center+Width*.5f && b.x>center-Width*.5f) top=Mathf.Max(top,b.y);
            }
            window.localPosition=new Vector3(center,top+Gap,0f);
        }
        void LateUpdate()
        {
            if(model==null || mainRow==null) return;
            var unit=model.SelectedUnit.Value;
            if(unit==displayed && Time.unscaledTime<nextRefresh) return;
            nextRefresh=Time.unscaledTime+.20f;
            if(displayed!=unit) Array.Clear(slots,0,slots.Length);
            displayed=unit;
            if(!HasArchetype(unit) || !mainRow.gameObject.activeInHierarchy)
            {
                if(window!=null) window.gameObject.SetActive(false);
                return;
            }
            if(window==null) Build();
            if(nextLabel==null) nextLabel=Strings.L("Bar.next");
            var format=nextLabel.ToString();
            if(nextFormat!=format) Localize(format);
            var state=unit.Get<Performance>();
            bool active=state?.Playing==true;
            var next=Rules.Next(active?state.Stage:Movement.Prelude,active);
            caption.text=active ? string.Format(activeFormat,names[(int)state.Dance],StringsTable.Stage[(int)state.Stage],StringsTable.Stage[(int)next])
                : string.Format(nextFormat,StringsTable.Stage[(int)next]);
            for(int i=0;i<buttons.Length;i++)
            {
                var slot=slots[i]=Slot(unit,i,slots[i]);
                bool available=CanPress(unit,i,slot);
                frames[i].color=active && (int)state.Dance==i ? Gold : Back;
                icons[i].sprite=Blueprints.StartCommands[i].Icon;
                icons[i].color=available ? Color.white : Muted;
                labels[i].text=names[i];
                unlocks[i].text=slot==null ? string.Format(lockedFormat,Blueprints.Levels[i]) : string.Empty;
                buttons[i].interactable=available;
            }
            Position(); window.gameObject.SetActive(true);
        }
    }

    [HarmonyPatch(typeof(ActionBarPCView),"BindViewImplementation")]
    internal static class BindDanceBar
    {
        static void Postfix(ActionBarPCView __instance,RectTransform ___m_MainSlotsContainer,
            TextMeshProUGUI ___m_PageLabel,List<ActionBarBaseSlotView> ___m_Slots)
        {
            var bar=__instance.GetComponent<DanceBar>() ?? __instance.gameObject.AddComponent<DanceBar>();
            bar.Bind(__instance.GetViewModel() as ActionBarVM,___m_MainSlotsContainer,___m_Slots,___m_PageLabel?.font);
        }
    }
    [HarmonyPatch(typeof(ActionBarBaseView),"DestroyViewImplementation")]
    internal static class UnbindDanceBar
    {
        static void Prefix(ActionBarBaseView __instance)
        {
            if(__instance is ActionBarPCView) __instance.GetComponent<DanceBar>()?.Unbind();
        }
    }
}
