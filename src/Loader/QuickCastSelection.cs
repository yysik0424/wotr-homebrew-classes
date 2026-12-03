using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using Kingmaker.UI.UnitSettings;
using UnityEngine;
using UnityEngine.UI;

namespace HomebrewClasses.Loader
{
    internal static class QuickCastSelection
    {
        const string Mod = "NWN2QuickCast";
        static Assembly pending;
        static FieldInfo spell;

        internal static void Watch()
        {
            AppDomain.CurrentDomain.AssemblyLoad += Loaded;
            var existing = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == Mod);
            if (existing != null) Interlocked.Exchange(ref pending, existing);
        }

        static void Loaded(object sender, AssemblyLoadEventArgs e)
        {
            if (e.LoadedAssembly.GetName().Name == Mod) Interlocked.Exchange(ref pending, e.LoadedAssembly);
        }

        internal static void Tick(Action<string> error)
        {
            var assembly = Interlocked.Exchange(ref pending, null);
            if (assembly == null) return;
            AppDomain.CurrentDomain.AssemblyLoad -= Loaded;
            var harmony = new Harmony("HomebrewClasses.QuickCastSelection");
            try
            {
                var vm = assembly.GetType(Mod + ".UI.MVVM.VMs.Elements.SpellElementBaseVM", true);
                spell = AccessTools.Field(vm, "Spell");
                if (spell?.FieldType != typeof(MechanicActionBarSlot)) throw new MissingFieldException(vm.FullName, "Spell");
                foreach (var name in new[] { "SpellElementPCView", "SpellConversionElementPCView" })
                {
                    var view = assembly.GetType(Mod + ".UI.MVVM.Views.Elements." + name, true);
                    var getter = AccessTools.PropertyGetter(view, "ViewModel");
                    var icon = AccessTools.Field(view, "_iconImage");
                    if (getter == null || !vm.IsAssignableFrom(getter.ReturnType) || icon?.FieldType != typeof(Image))
                        throw new MissingMemberException(view.FullName, "ViewModel/_iconImage");
                    harmony.Patch(AccessTools.DeclaredMethod(view, "BindViewImplementation"),
                        postfix: new HarmonyMethod(typeof(QuickCastSelection), nameof(Bind)));
                    harmony.Patch(AccessTools.DeclaredMethod(view, "DestroyViewImplementation"),
                        prefix: new HarmonyMethod(typeof(QuickCastSelection), nameof(Unbind)));
                }
            }
            catch (Exception e)
            {
                harmony.UnpatchAll(harmony.Id);
                error("QuickCast selection: " + e);
            }
        }

        static void Bind(object __instance, Image ____iconImage)
        {
            var getter = AccessTools.PropertyGetter(__instance.GetType(), "ViewModel");
            var model = getter.Invoke(__instance, null);
            if (____iconImage == null || model == null) return;
            var driver = ____iconImage.GetComponent<QuickCastSelectionIcon>() ??
                ____iconImage.gameObject.AddComponent<QuickCastSelectionIcon>();
            driver.Bind(spell.GetValue(model) as MechanicActionBarSlot);
        }

        static void Unbind(Image ____iconImage)
        {
            if (____iconImage != null) ____iconImage.GetComponent<QuickCastSelectionIcon>()?.Bind(null);
        }
    }

    public sealed class QuickCastSelectionIcon : MonoBehaviour
    {
        MechanicActionBarSlot slot;
        QuickCastCheck mark;
        float next;

        internal void Bind(MechanicActionBarSlot value)
        {
            slot = value;
            Refresh();
        }

        void Update()
        {
            if (slot != null && Time.unscaledTime >= next) Refresh();
        }

        void Refresh()
        {
            next = Time.unscaledTime + 0.15f;
            bool active = slot != null && slot.IsActive();
            if (active && mark == null)
            {
                var child = new GameObject("HomebrewClasses.Selection", typeof(RectTransform), typeof(CanvasRenderer), typeof(QuickCastCheck));
                var rect = (RectTransform)child.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = new Vector2(0.02f, 0.64f);
                rect.anchorMax = new Vector2(0.36f, 0.98f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                mark = child.GetComponent<QuickCastCheck>();
                mark.raycastTarget = false;
            }
            if (mark != null && mark.enabled != active) mark.enabled = active;
        }
    }

    public sealed class QuickCastCheck : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = GetPixelAdjustedRect();
            var gold = new Color32(255, 223, 121, 255);
            Quad(mesh, r, new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0), new Color32(29,22,12,245));
            Quad(mesh, r, new Vector2(.10f,.48f), new Vector2(.21f,.60f), new Vector2(.49f,.33f), new Vector2(.38f,.21f), gold);
            Quad(mesh, r, new Vector2(.38f,.21f), new Vector2(.26f,.33f), new Vector2(.77f,.84f), new Vector2(.89f,.72f), gold);
        }

        static void Quad(VertexHelper mesh, Rect r, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(Rect.NormalizedToPoint(r, a), color, Vector2.zero);
            mesh.AddVert(Rect.NormalizedToPoint(r, b), color, Vector2.zero);
            mesh.AddVert(Rect.NormalizedToPoint(r, c), color, Vector2.zero);
            mesh.AddVert(Rect.NormalizedToPoint(r, d), color, Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
            mesh.AddTriangle(i,i+2,i+3);
        }
    }
}
