using System;
using System.Linq;
using Kingmaker.Designers.EventConditionActionSystem.ContextData;
using Kingmaker.Designers.EventConditionActionSystem.Events;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Actions;

namespace ChimeraMonk
{
    public sealed class AspectActivationFx : ContextActionSpawnFx
    {
        internal static void Bind(BlueprintBuff clone)
        {
            foreach (var trigger in clone.ComponentsArray.OfType<ActivateTrigger>())
            {
                var actions = trigger.Actions?.Actions;
                if (actions == null) continue;
                for (int i = 0; i < actions.Length; i++)
                {
                    var fx = actions[i] as ContextActionSpawnFx;
                    if (fx == null || fx.GetType() != typeof(ContextActionSpawnFx)) continue;
                    actions[i] = new AspectActivationFx { name = fx.name, Owner = clone, PrefabLink = fx.PrefabLink };
                }
            }
        }

        public override void RunAction()
        {
            // ActivateTrigger supplies FactData. During level-up there may be no outer MechanicsContext.
            var buff = FactData.Current?.Fact as Buff;
            var owner = buff?.Owner?.Unit;
            if (buff?.Context == null || owner == null)
                throw new InvalidOperationException("ChimeraMonk: aspect activation FX requires its owning buff, unit and context.");
            using (buff.Context.GetDataScope(owner))
                base.RunAction();
        }
    }
}
