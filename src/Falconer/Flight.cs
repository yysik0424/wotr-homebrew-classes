using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.EntitySystem.Persistence;
using HarmonyLib;
using Kingmaker.View;
using Kingmaker.Visual.Animation;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Visual.Animation.Kingmaker;
using Newtonsoft.Json;
using UnityEngine;
using WotrClassMod.Common;

namespace Falconer
{
    public sealed class HawkState : OldStyleUnitPart
    {
        [JsonProperty]
        public bool Spent, PrecisionSpent;
        [JsonProperty]
        public long AvailableAt;
        [NonSerialized]
        internal UnitEntityData Bird;
        [NonSerialized]
        internal HawkFlight View;
    }

    // The bird is a rules actor with natural weapons, never an animal companion or a party member.
    internal static class Flight
    {
        static float next;
        internal static int Level(UnitEntityData owner) => owner.Descriptor.Progression.GetClassLevel(Blueprints.Ranger);
        internal static UnitEntityData Pet(UnitEntityData owner) => owner.GetPet(PetType.AnimalCompanion);
        internal static void Tick(float dt)
        {
            if (Blueprints.Archetype == null || Time.unscaledTime < next)
                return;
            next = Time.unscaledTime + .25f;
            var game = Game.Instance;
            if (LoadingProcess.Instance?.IsLoadingInProcess == true || game?.Player == null || game.LoadedAreaState?.MainState == null || game.CurrentlyLoadedArea?.HideParty != false)
                return;
            foreach (var owner in game.Player.Party)
                if (owner.IsInGame && owner.View != null && !owner.State.IsDead && owner.Descriptor.HasFact(Blueprints.Hawk))
                    Ensure(owner).SyncSpells();
        }

        internal static HawkFlight Ensure(UnitEntityData owner)
        {
            var state = owner.Ensure<HawkState>();
            if (state.View != null && state.Bird != null && !state.Bird.IsDisposed && !state.Bird.DestroyMark && (state.Bird.HoldingState == null || state.Bird.HoldingState == Game.Instance.LoadedAreaState.MainState))
                return state.View;
            Remove(owner);
            var area = Game.Instance.LoadedAreaState.MainState;
            var bird = Game.Instance.EntityCreator.SpawnUnit(Blueprints.Bird, owner.Position, Quaternion.identity, area, null);
            bird.Ensure<UnitPartTrapActor>();
            try
            {
                bird.Descriptor.EnsureOwnInventory();
                bird.Descriptor.CustomName = Strings.Resolve(ModContext.StringPrefix + "Hawk.name");
                bird.View.ActivateColliders(false);
                bird.View.MovementAgent.enabled = false;
                var view = bird.View.gameObject.AddComponent<HawkFlight>();
                view.Init(owner, bird);
                state.View = view;
                state.Bird = bird;
                return view;
            }
            catch
            {
                bird.MarkForDestroy();
                throw;
            }
        }

        internal static void Remove(UnitEntityData owner)
        {
            var s = owner.Get<HawkState>();
            if (s == null)
                return;
            if (s.Bird != null && !s.Bird.IsDisposed && !s.Bird.DestroyMark)
                s.Bird.MarkForDestroy();
            s.Bird = null;
            s.View = null;
        }
    }

    public sealed class HawkFlight : MonoBehaviour
    {
        internal UnitEntityData Owner, Bird;
        readonly Dictionary<Buff, Buff> mirrors = new Dictionary<Buff, Buff>();
        // Attack03 is the third Claw entry in Eagle_AnimationSet. Its airborne strike lasts 1.57 seconds.
        const float Approach = .65f, LeaveTarget = 1.05f, ReturnHome = 1.85f;
        const int FlyingClaw = 2;
        Vector3 baseScale, launch, impact, approachDirection;
        UnitEntityData quarry;
        float diveTime = ReturnHome;
        Transform perchRig, shoulder;
        float nextPerchLookup;
        internal bool IsDiving => diveTime < ReturnHome;
        Behaviour outline;
        float nextOutlineCheck;

        internal void Init(UnitEntityData owner, UnitEntityData bird)
        {
            Owner = owner;
            Bird = bird;
            baseScale = transform.localScale;
            bird.View.DoNotAdjustScale = true;
            ApplyModelScale();
            SetWorldPosition(PerchPosition());
            HideOutline();
        }

        void SetWorldPosition(Vector3 position)
        {
            // UnitEntityData.Position changes the rules actor. Its setter does not move the rendered view.
            transform.position = position;
            Bird.Position = position;
        }

        Vector3 PerchPosition()
        {
            var view = Owner.View;
            var rig = view.CharacterAvatar != null ? view.CharacterAvatar.transform : view.transform;
            if (rig != perchRig || (shoulder == null && Time.unscaledTime >= nextPerchLookup))
            {
                perchRig = rig;
                // L_Up_arm starts at the outer end of L_Clavicle in the native humanoid skeleton.
                shoulder = Kingmaker.Visual.CharacterSystem.Character.FindBone(rig, "L_Up_arm");
                nextPerchLookup = Time.unscaledTime + 1f;
            }
            float scale = Mathf.Abs(rig.lossyScale.y);
            if (shoulder != null)
                return shoulder.position + Vector3.up * (.06f * scale);
            // Unusual/polymorphed rigs can lack the humanoid arm. Follow the body at shoulder height.
            return Owner.EyePosition - view.transform.right * (.24f * scale) - Vector3.up * (.13f * scale);
        }

        internal static Vector3 DivePosition(float time, Vector3 start, Vector3 contact, Vector3 home)
        {
            if (time < Approach)
            {
                float t = Mathf.Clamp01(time / Approach);
                return Vector3.Lerp(start, contact, t) + Vector3.up * (.6f * Mathf.Sin(Mathf.PI * t));
            }
            if (time <= LeaveTarget)
                return contact;
            float back = Mathf.Clamp01((time - LeaveTarget) / (ReturnHome - LeaveTarget));
            return Vector3.Lerp(contact, home, back) + Vector3.up * (.7f * Mathf.Sin(Mathf.PI * back));
        }

        internal void DiveAt(UnitEntityData foe)
        {
            launch = Bird.Position;
            quarry = foe;
            var toward = foe.Position - launch;
            toward.y = 0;
            approachDirection = toward.sqrMagnitude > .001f ? toward.normalized : Owner.View.transform.forward;
            impact = foe.Position + Vector3.up - approachDirection * .55f;
            diveTime = 0f;
            Bird.ForceLookAt(foe.Position);
            var manager = Bird.View.AnimationManager;
            var swing = manager.CreateSpecialAttackHandle(UnitAnimationSpecialAttackType.Claw);
            if (swing != null)
            {
                swing.SpecialAttackCount = FlyingClaw;
                manager.Execute(swing);
            }
        }

        void HideOutline()
        {
            // MultiHighlighter can create or re-enable this renderer when the selection changes.
            if (outline == null && Time.unscaledTime >= nextOutlineCheck)
            {
                nextOutlineCheck = Time.unscaledTime + .5f;
                outline = GetComponent("Highlighter") as Behaviour;
            }
            if (outline != null && outline.enabled)
                outline.enabled = false;
        }

        void ApplyModelScale()
        {
            transform.localScale = baseScale * Rules.HawkModelScale(Flight.Level(Owner));
        }

        void LateUpdate()
        {
            if (Owner == null || Bird == null || Bird.DestroyMark)
                return;
            if (Owner.IsDisposed || !Owner.IsInGame || Owner.View == null || Owner.State.IsDead || !Owner.Descriptor.HasFact(Blueprints.Hawk) || (Bird.HoldingState != null && Bird.HoldingState != Game.Instance?.LoadedAreaState?.MainState))
            {
                Bird.MarkForDestroy();
                return;
            }
            HideOutline();
            ApplyModelScale();
            var dt = Game.Instance.TimeController.DeltaTime;
            var home = PerchPosition();
            var previous = Bird.Position;
            diveTime = Mathf.Min(ReturnHome, diveTime + dt);
            if (diveTime <= LeaveTarget && quarry != null && !quarry.IsDisposed && !quarry.DestroyMark)
                impact = quarry.Position + Vector3.up - approachDirection * .55f;
            var position = diveTime < ReturnHome ? DivePosition(diveTime, launch, impact, home) : home;
            // Hold the attack facing during contact. Taking flight again uses the actual return direction.
            if (IsDiving && (position - previous).sqrMagnitude > .0001f)
                Bird.ForceLookAt(position);
            SetWorldPosition(position);
            if (!IsDiving)
            {
                Bird.ForceLookAt(position + Owner.View.transform.forward);
                quarry = null;
            }
        }

        internal static bool IsBeneficialSpell(Buff b)
        {
            return !b.IsSuppressed && !b.Blueprint.Harmful && CanShareSpell(b.IsFromSpell, b.Context?.SourceAbility);
        }

        internal static bool CanShareSpell(bool fromSpell, BlueprintAbility ability)
        {
            if (!fromSpell && ability?.Type != AbilityType.Spell)
                return false;
            // Some hostile spells leave the resulting buff's Harmful flag unset.
            return ability == null || (ability.EffectOnAlly != AbilityEffectOnUnit.Harmful &&
                (ability.EffectOnEnemy != AbilityEffectOnUnit.Harmful || ability.EffectOnAlly == AbilityEffectOnUnit.Helpful));
        }

        internal void SyncSpells()
        {
            var pet = Flight.Pet(Owner);
            var now = Game.Instance.TimeController.GameTime;
            var live = new HashSet<Buff>();
            if (pet != null)
                foreach (var buff in pet.Buffs.Enumerable)
                {
                    if (!IsBeneficialSpell(buff) || buff.Context?.MaybeCaster == null || Owner.IsEnemy(buff.Context.MaybeCaster))
                        continue;
                    // A copied parent creates its own child effects on the bird.
                    if (buff.SourceFact is Buff parent && parent.Owner == pet.Descriptor && IsBeneficialSpell(parent))
                        continue;
                    live.Add(buff);
                }
            foreach (var old in mirrors.Keys.Where(b => !live.Contains(b)).ToArray())
            {
                var copy = mirrors[old];
                if (copy != null && Bird.Buffs.Enumerable.Contains(copy))
                    copy.Remove();
                mirrors.Remove(old);
            }

            foreach (var source in live)
            {
                if (mirrors.TryGetValue(source, out var active))
                {
                    if (active != null && Bird.Buffs.Enumerable.Contains(active) && !source.IsPermanent && active.EndTime != source.EndTime)
                        active.SetEndTime(source.EndTime);
                    continue;
                }

                var existing = Bird.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint == source.Blueprint &&
                    b.Context?.MaybeCaster == source.Context.MaybeCaster &&
                    b.Context.SourceAbilityContext == source.Context.SourceAbilityContext);
                if (existing != null)
                {
                    mirrors.Add(source, null);
                    continue;
                }

                TimeSpan? left = source.IsPermanent ? (TimeSpan?)null : source.EndTime - now;
                if (left.HasValue && left.Value <= TimeSpan.Zero)
                    continue;
                var copy = Bird.Buffs.AddBuff(source.Blueprint, source.Context, left);
                if (copy != null)
                {
                    copy.IsFromSpell = source.IsFromSpell;
                    copy.IsNotDispelable = source.IsNotDispelable;
                }
                else ModContext.Log("Hawk resisted shared spell effect: " + source.Blueprint.name);
                mirrors.Add(source, copy);
            }
        }
    }

    [HarmonyPatch(typeof(Kingmaker.Controllers.Units.UnitPlaceOnGroundController), "TickUnit")]
    static class HawkGroundPlacement
    {
        // The native ground raycast otherwise overwrites both positions with the floor height.
        static bool Prefix(UnitEntityData data) => Blueprints.Bird == null || data.Blueprint != Blueprints.Bird;
    }

    [HarmonyPatch(typeof(UnitAnimationManager), nameof(UnitAnimationManager.Tick))]
    static class HawkWingbeats
    {
        // The disabled navmesh agent reports zero speed to the animation controller immediately before Tick.
        static void Prefix(UnitAnimationManager __instance)
        {
            if (Blueprints.Bird == null || __instance.View?.EntityData?.Blueprint != Blueprints.Bird) return;
            __instance.WalkSpeedType = UnitAnimationActionLocoMotion.WalkSpeedType.Normal;
            var flight = __instance.View.GetComponent<HawkFlight>();
            __instance.Speed = LocomotionSpeed(flight != null && flight.IsDiving);
        }

        internal static float LocomotionSpeed(bool diving)
        {
            // Zero selects the native Eagle Idle pose. Run supplies wingbeats during the round trip.
            return diving ? 3.3f : 0f;
        }
    }

    [HarmonyPatch(typeof(UnitAnimationCallbackReceiver), "PostEvent", typeof(string), typeof(float), typeof(bool))]
    static class HawkAnimationAudio
    {
        // Roc_Idle_Foley and Roc_Run_Foley are embedded in the clips separately from the voice bank.
        static bool Prefix(UnitEntityView ___m_UnitView)
        {
            return Blueprints.Bird == null || ___m_UnitView?.EntityData?.Blueprint != Blueprints.Bird;
        }
    }

}
