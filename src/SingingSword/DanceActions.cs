using System;
using System.Linq;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;
using UnityEngine;

namespace SingingSword
{
    internal static class DanceActions
    {
        internal static bool InReach(UnitEntityData u,UnitEntityData foe)
        {
            var hand=u.GetThreatHandMelee();
            return hand?.MaybeWeapon!=null && foe!=null && !foe.State.IsDead && u.IsEnemy(foe) && u.IsReach(foe,hand);
        }
        static IEnumerable<UnitEntityData> Enemies(UnitEntityData u) =>
            Game.Instance.State.Units.Where(t=>t.IsInGame && t!=u && !t.State.IsDead && u.IsEnemy(t));
        internal static RuleAttackWithWeapon Strike(UnitEntityData u,UnitEntityData foe)
        {
            if (!u.State.CanAct || !InReach(u,foe)) return null;
            return Rulebook.Trigger(new RuleAttackWithWeapon(u,foe,u.GetThreatHandMelee().MaybeWeapon,0) { ExtraAttack=true, SkipAnimation=true });
        }
        internal static bool Maneuver(UnitEntityData u,UnitEntityData foe,CombatManeuver kind)
        {
            if (foe.State.IsDead || !u.IsEnemy(foe)) return false;
            var rule=new RuleCombatManeuver(u,foe,kind,null) { ReplaceBaseStat=StatType.Intelligence };
            return Rulebook.Trigger(rule).Success;
        }
        internal static void Sweep(UnitEntityData u,UnitEntityData first,Performance s)
        {
            var hit=new List<UnitEntityData>();
            foreach (var foe in Enemies(u).Where(t=>InReach(u,t)).OrderByDescending(t=>t==first).ThenBy(t=>u.DistanceTo(t)).ToArray())
                if (Strike(u,foe)?.AttackRoll?.IsHit==true && !foe.State.IsDead) hit.Add(foe);
            ResolveSweep(u,hit,s);
        }
        internal static void ResolveSweep(UnitEntityData u,List<UnitEntityData> hit,Performance s)
        {
            if (s.StageUsed || hit.Count==0 || !s.Playing || s.Dance!=Dance.Whirlwind) return;
            var open=hit.Where(s.Open).ToArray();
            if (s.Stage!=Movement.Prelude && open.Length==0) return;
            s.StageUsed=true;
            switch(s.Stage)
            {
                case Movement.Prelude:
                    foreach(var foe in hit.Take(2)) s.Mark(u,foe);
                    break;
                case Movement.Recitative:
                    foreach(var foe in hit) s.Mark(u,foe);
                    break;
                case Movement.Aria:
                    foreach(var foe in open) foe.Buffs.AddBuff(Blueprints.Slow,u,new Rounds(1).Seconds);
                    Maneuver(u,open[0],CombatManeuver.Trip);
                    break;
                case Movement.Finale:
                    foreach(var foe in open.Take(2)) Strike(u,foe);
                    break;
            }
        }
        internal static void Push(UnitEntityData u,UnitEntityData foe,Performance s)
        {
            if (Strike(u,foe)?.AttackRoll?.IsHit!=true || foe.State.IsDead) return;
            if (!s.StageUsed && s.Is(Dance.Breaker,Movement.Prelude)) { s.Mark(u,foe); s.StageUsed=true; }
            if (!Maneuver(u,foe,CombatManeuver.BullRush) || s.Dance!=Dance.Breaker || s.StageUsed || !s.Open(foe)) return;
            s.StageUsed=true;
            switch (s.Stage)
            {
                case Movement.Recitative:
                    foe.Ensure<UnitPartForceMove>().Push((foe.Position-u.Position).normalized,new Feet(5).Meters,false);
                    break;
                case Movement.Aria: foe.Buffs.AddBuff(Blueprints.BrokenLine,u,new Rounds(1).Seconds); break;
                case Movement.Finale: Maneuver(u,foe,CombatManeuver.Trip); break;
            }
        }

        // Validate the whole segment as well as the destination. Overrun alone may cross the chosen foe.
        static bool Clear(UnitEntityData u,Vector3 end,UnitEntityData cross)
        {
            if (!ObstacleAnalyzer.IsPointInsideNavMesh(end) || (ObstacleAnalyzer.TraceAlongNavmesh(u.Position,end)-end).sqrMagnitude>0.04f) return false;
            var path=end-u.Position; path.y=0;
            if (path.sqrMagnitude<0.0001f) return false;
            foreach(var unit in Game.Instance.State.Units)
            {
                if (!unit.IsInGame || unit==u || unit.State.IsDead) continue;
                float radii=u.Corpulence+unit.Corpulence;
                var offset=unit.Position-u.Position; offset.y=0;
                if ((offset-path).sqrMagnitude<radii*radii) return false;
                if (unit==cross || !u.IsEnemy(unit)) continue;
                float fraction=Vector3.Dot(offset,path)/path.sqrMagnitude;
                if (fraction>0 && fraction<1 && (offset-path*fraction).sqrMagnitude<radii*radii) return false;
            }
            return true;
        }
        static bool Plan(UnitEntityData u,TargetWrapper target,Performance s,out Vector3 spot,out Vector3 near,out bool cross)
        {
            spot=near=u.Position; cross=false;
            if (s?.HasBase(Dance.Flow)!=true || s.Moved || !u.State.CanMove || target==null) return false;
            var foe=target.Unit;
            bool finale=s.Is(Dance.Flow,Movement.Finale) && !s.StageUsed && s.Open(foe);
            if (!s.CanStep && !finale) return false;
            if (foe!=null && (foe.State.IsDead || !u.IsEnemy(foe))) return false;
            cross=foe!=null && s.Open(foe) && s.Is(Dance.Flow,Movement.Aria) && !s.StageUsed;
            var end=foe==null ? target.Point : foe.Position;
            var dir=end-u.Position; dir.y=0;
            if (dir.sqrMagnitude<0.0001f) return false;
            dir.Normalize();
            float limit=new Feet(u.Stats.Speed.ModifiedValue).Meters*(cross ? 1f : 0.5f);
            if(foe!=null)
            {
                float gap=u.Corpulence+foe.Corpulence+0.12f;
                near=foe.Position-dir*gap;
                if(Vector3.Dot(near-u.Position,dir)<0) near=u.Position;
                end=cross ? foe.Position+dir*gap : near;
            }
            spot=end;
            if (Vector3.Distance(u.Position,end)>limit+0.01f) return false;
            if (finale && !cross && (end-u.Position).sqrMagnitude<0.0001f) return InReach(u,foe);
            return Clear(u,end,cross ? foe : null) && (!cross || near==u.Position || Clear(u,near,null));
        }
        internal static bool CanStep(UnitEntityData u,TargetWrapper target) =>
            Plan(u,target,u.Get<Performance>(),out _,out _,out _);
        internal static void Step(UnitEntityData u,TargetWrapper target,Performance s)
        {
            if (!Plan(u,target,s,out var where,out var near,out bool cross)) return;
            var foe=target.Unit;
            s.Moved=true; s.CanStep=false;
            if(cross)
            {
                s.StageUsed=true;
                if (!Maneuver(u,foe,CombatManeuver.Overrun)) where=near;
            }
            u.CombatState.PreventAttacksOfOpporunityNextFrame=true;
            u.Position=where;
            UnitPlaceOnGroundController.ForcedTick(u);
            if (s.Dance!=Dance.Flow || s.StageUsed) return;
            var close=Enemies(u).Where(t=>InReach(u,t)).OrderByDescending(t=>t==foe).ThenBy(t=>u.DistanceTo(t)).ToArray();
            switch(s.Stage)
            {
                case Movement.Prelude:
                    if (close.Length>0) { s.Mark(u,close[0]); s.StageUsed=true; }
                    break;
                case Movement.Recitative:
                    var marked=close.FirstOrDefault(s.Open);
                    var other=marked==null ? null : Enemies(u).Where(t=>t!=marked && !s.Open(t) &&
                        marked.DistanceTo(t)<=marked.Corpulence+t.Corpulence+new Feet(5).Meters).OrderBy(t=>marked.DistanceTo(t)).FirstOrDefault();
                    if(other!=null) { s.Mark(u,other); s.StageUsed=true; }
                    break;
                case Movement.Finale:
                    if (foe!=null && s.Open(foe) && InReach(u,foe)) { s.StageUsed=true; Strike(u,foe); }
                    break;
            }
        }
    }
}
