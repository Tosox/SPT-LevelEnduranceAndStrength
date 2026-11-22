using Comfort.Common;
using EFT;
using HarmonyLib;
using LevelEnduranceAndStrength.Configuration;
using SPT.Reflection.Patching;
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using MovementDependency = EFT.SkillManager.SkillDependency<EFT.SkillManager.MovementParams>;
using MovementParams = EFT.SkillManager.MovementParams;

namespace LevelEnduranceAndStrength.Patches
{
    internal class MovementGainScaler(MovementDependency source, Func<MovementParams, float> condition)
    {
        internal static readonly ConditionalWeakTable<SkillManager.SkillAction, MovementGainScaler> Registry = [];

        internal readonly MovementDependency Source = source;
        internal ESkillId? Skill;

        // Overweight runs 0..1 across BaseOverweightLimits and yellow ends where WalkOverweightLimits starts.
        // Carry weight modifiers scale both limits equally, so this fraction is the same for every player.
        private static float YellowEnd
        {
            get
            {
                var stamina = Singleton<GlobalConfiguration>.Instance.Stamina;
                return (stamina.WalkOverweightLimits.x - stamina.BaseOverweightLimits.x)
                    / (stamina.BaseOverweightLimits.y - stamina.BaseOverweightLimits.x);
            }
        }

        internal float Evaluate(MovementParams movement)
        {
            var overweight = movement.Overweight;
            if (Skill == null || overweight <= 0f)
                return condition(movement);

            var yellowEnd = YellowEnd;
            if (overweight > yellowEnd)
                return condition(movement);

            var t = overweight / yellowEnd;
            switch (Skill)
            {
                case ESkillId.Endurance:
                    // Only add gain where none is given, so Skills Extended's "Always Level Endurance" stays untouched
                    var gain = condition(movement);
                    if (gain > 0f)
                        return gain;

                    // Endurance only gains while not overweight, so evaluate it as if we weren't
                    movement.Overweight = 0f;
                    return condition(movement) * Mathf.Lerp(Settings.EnduranceStart.Value, Settings.EnduranceEnd.Value, t);
                case ESkillId.Strength:
                    return condition(movement) * Mathf.Lerp(Settings.StrengthStart.Value, Settings.StrengthEnd.Value, t);
                default:
                    return condition(movement);
            }
        }
    }

    internal class MovementActionFactorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MovementDependency), nameof(MovementDependency.Factor), [typeof(Func<MovementParams, float>)]);
        }

        [PatchPrefix]
        public static void Prefix(MovementDependency __instance, ref Func<MovementParams, float> condition, out MovementGainScaler __state)
        {
            __state = new MovementGainScaler(__instance, condition);
            condition = __state.Evaluate;
        }

        [PatchPostfix]
        public static void Postfix(SkillManager.SkillAction __result, MovementGainScaler __state)
        {
            MovementGainScaler.Registry.Add(__result, __state);
        }
    }

    internal class SkillConstructorPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Constructor(typeof(Skill),
                [typeof(SkillManager), typeof(ESkillId), typeof(ESkillClass), typeof(SkillManager.SkillAction[]), typeof(SkillManager.Buff[])]);
        }

        // Postfix so we see the final actions, including ones Skills Extended swaps in from its own prefix
        [PatchPostfix]
        public static void Postfix(SkillManager skillManager, ESkillId id, SkillManager.SkillAction[] actions)
        {
            if (id != ESkillId.Endurance && id != ESkillId.Strength)
                return;

            foreach (var action in actions)
            {
                if (MovementGainScaler.Registry.TryGetValue(action, out var scaler)
                    && (scaler.Source == skillManager.SprintAction || scaler.Source == skillManager.MovementAction))
                    scaler.Skill = id;
            }
        }
    }
}
