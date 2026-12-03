using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using Newtonsoft.Json;
using WotrClassMod.Common;

namespace SingingSword
{
    public enum ActionKind { Enter, Sweep, Step, Push, Choose }

    public sealed class Performance : OldStyleUnitPart
    {
        [JsonProperty] public bool Playing, Changed, StageUsed, Moved, Riposted, CanStep;
        [JsonProperty] public Dance Dance;
        [JsonProperty] public Dance? Lingering;
        internal bool HasBase(Dance dance) => Playing && (Dance==dance || Lingering==dance);
        void ClearLingering(UnitEntityData owner)
        {
            if (!Lingering.HasValue) return;
            var previous=Lingering.Value;
            Lingering=null;
            owner.Buffs.GetBuff(Blueprints.Lingering[(int)previous])?.Remove();
        }
        [JsonProperty] public Movement Stage;
        [JsonProperty] public string Designated, PierceNext, PierceNow;
        [JsonProperty] public bool EmpowerNext, EmpowerNow;
        [JsonProperty] public HashSet<string> Openings = new HashSet<string>();
        internal bool Is(Dance d,Movement s) => Playing && Dance==d && Stage==s;
        internal bool Open(UnitEntityData target) => target!=null && Openings.Contains(target.UniqueId);
        internal void Mark(UnitEntityData owner,UnitEntityData target)
        {
            if (target==null || target.State.IsDead || !Openings.Add(target.UniqueId)) return;
            target.Buffs.AddBuff(Blueprints.Opening,owner,new Rounds(Rules.Duration*4).Seconds);
        }
        internal void ClearMarks(UnitEntityData owner)
        {
            if (Openings.Count>0 && Game.Instance?.State!=null)
                foreach (var unit in Game.Instance.State.Units.Where(u=>Openings.Contains(u.UniqueId)).ToArray())
                    foreach (var buff in unit.Buffs.Enumerable.Where(b=>b.Blueprint==Blueprints.Opening && b.Context?.MaybeCaster==owner).ToArray())
                        buff.Remove();
            Openings.Clear();
        }
        internal void Round() { Changed=false; Moved=false; Riposted=false; CanStep=false; }
        internal void Finish(UnitEntityData owner)
        {
            Playing=false;
            ClearLingering(owner);
            ClearMarks(owner);
            Designated=PierceNow=PierceNext=null;
            StageUsed=EmpowerNext=EmpowerNow=CanStep=false;
        }
        internal void Stop(UnitEntityData owner)
        {
            var old=Playing ? owner.Buffs.GetBuff(Blueprints.Active[(int)Dance,(int)Stage]) : null;
            Finish(owner);
            old?.Remove();
        }
        internal void Start(UnitEntityData owner,Dance dance,AbilityExecutionContext ctx)
        {
            if (Changed || !owner.IsInCombat) return;
            var next=Rules.Next(Stage,Playing);
            if (next==Movement.Prelude && owner.Resources.GetResourceAmount(Blueprints.Pool)<1) return;
            var old=Playing ? owner.Buffs.GetBuff(Blueprints.Active[(int)Dance,(int)Stage]) : null;
            var buff=owner.Buffs.AddBuff(Blueprints.Active[(int)dance,(int)next],ctx,new Rounds(Rules.Duration).Seconds);
            if (buff==null) return;
            if (next==Movement.Prelude) { ClearMarks(owner); owner.Resources.Spend(Blueprints.Pool,1); }
            var previous=Dance;
            if (next==Movement.Prelude || previous!=dance) ClearLingering(owner);
            if (old!=null && next!=Movement.Prelude && previous!=dance && owner.HasFact(Blueprints.LinkedDances))
            {
                var carried=owner.Buffs.AddBuff(Blueprints.Lingering[(int)previous],ctx,new Rounds(Rules.LinkDuration).Seconds);
                if (carried!=null) Lingering=previous;
            }
            Playing=true; Dance=dance; Stage=next; StageUsed=false; Changed=true;
            CanStep=next!=Movement.Prelude && HasBase(Dance.Flow) && CanStep;
            Designated=null;
            EmpowerNow=next!=Movement.Prelude && EmpowerNext;
            PierceNow=next!=Movement.Prelude ? PierceNext : null;
            EmpowerNext=false; PierceNext=null;
            old?.Remove();
        }
    }

    public sealed class DanceTraining : UnitFactComponentDelegate
    {
        public Dance Dance;
        protected override void OnApplyPostLoadFixes()
        {
            base.OnApplyPostLoadFixes();
            // Early saves have Offensive Spin but lack the level-one weapon training.
            if (Dance != Dance.Offensive ||
                Owner.Progression.GetClassData(Blueprints.Skald)?.Archetypes.Contains(Blueprints.Archetype) != true) return;
            void Restore(Kingmaker.Blueprints.Classes.BlueprintFeature blueprint,int level)
            {
                if (Owner.HasFact(blueprint)) return;
                var feature=Owner.Progression.Features.AddFeature(blueprint,null);
                feature.SetSource(Blueprints.Skald.Progression,level);
            }
            foreach (var blueprint in Blueprints.StartingWeaponFeatures) Restore(blueprint,1);
            if (DanceCombat.Level(Owner)>=Rules.LinkLevel) Restore(Blueprints.LinkedDances,Rules.LinkLevel);
        }
        protected override void OnDeactivate()
        {
            var s=Owner.Get<Performance>();
            if (s?.Playing==true && s.Dance==Dance) s.Stop(Owner);
        }
    }

    public sealed class LingeringWindow : UnitBuffComponentDelegate
    {
        public Dance Dance;
        protected override void OnDeactivate()
        {
            var state=Owner.Get<Performance>();
            if (state?.Lingering==Dance) state.Lingering=null;
        }
    }

    public sealed class DanceWindow : UnitBuffComponentDelegate
    {
        public Dance Dance;
        public Movement Stage;
        protected override void OnDeactivate()
        {
            var s=Owner.Get<Performance>();
            if (s!=null && s.Is(Dance,Stage)) s.Finish(Owner);
        }
    }

    public sealed class DanceCommand : AbilityApplyEffect,IAbilityCasterRestriction,IAbilityTargetRestriction,IAbilityVisibilityProvider
    {
        public bool IsActionBarSelectionActive(AbilityData ability)
        {
            var state = ability.Caster.Unit.Get<Performance>();
            return Use == ActionKind.Enter && state?.Playing == true && state.Dance == Dance;
        }

        public Dance Dance;
        public ActionKind Use;
        public bool IsAbilityVisible(AbilityData ability)
        {
            var s=ability.Caster.Unit.Get<Performance>();
            return Use==ActionKind.Enter || (s?.HasBase(Dance)==true &&
                (Use!=ActionKind.Choose || s.Is(Dance,Movement.Finale)));
        }
        public bool IsCasterRestrictionPassed(UnitEntityData caster)
        {
            if (caster==null || !caster.IsInCombat || !caster.State.CanAct || caster.State.IsDead) return false;
            var training=caster.Progression.GetClassData(Blueprints.Skald);
            if (training==null || training.Level<Blueprints.Levels[(int)Dance] || !training.Archetypes.Contains(Blueprints.Archetype)) return false;
            var s=caster.Get<Performance>();
            if (Use==ActionKind.Enter)
                return s?.Changed!=true &&
                    (s?.Playing==true && s.Stage!=Movement.Finale || caster.Resources.GetResourceAmount(Blueprints.Pool)>0);
            if (s?.HasBase(Dance)!=true) return false;
            if (Use==ActionKind.Step) return !s.Moved && caster.State.CanMove && (s.CanStep || s.Is(Dance,Movement.Finale) && !s.StageUsed);
            return Use!=ActionKind.Choose || s.Is(Dance,Movement.Finale) && !s.StageUsed && s.Designated==null;
        }
        public string GetAbilityCasterRestrictionUIText() => Strings.L("Dance"+(int)Dance+".desc").ToString();
        public bool IsTargetRestrictionPassed(UnitEntityData caster,TargetWrapper target)
        {
            if (Use==ActionKind.Enter) return true;
            if (Use==ActionKind.Step) return DanceActions.CanStep(caster,target);
            var foe=target?.Unit;
            if (foe==null || foe.State.IsDead || !caster.IsEnemy(foe)) return false;
            if (Use==ActionKind.Choose) return caster.Get<Performance>()?.Open(foe)==true;
            return DanceActions.InReach(caster,foe);
        }
        public string GetAbilityTargetRestrictionUIText(UnitEntityData caster,TargetWrapper target) => GetAbilityCasterRestrictionUIText();
        public override void Apply(AbilityExecutionContext ctx,TargetWrapper target)
        {
            var owner=ctx.Caster;
            if (!IsCasterRestrictionPassed(owner) || !IsTargetRestrictionPassed(owner,target)) return;
            var s=owner.Ensure<Performance>();
            switch (Use)
            {
                case ActionKind.Enter: s.Start(owner,Dance,ctx); break;
                case ActionKind.Sweep: DanceActions.Sweep(owner,target.Unit,s); break;
                case ActionKind.Push: DanceActions.Push(owner,target.Unit,s); break;
                case ActionKind.Step: DanceActions.Step(owner,target,s); break;
                case ActionKind.Choose: s.Designated=target.Unit.UniqueId; break;
            }
        }
    }
}
