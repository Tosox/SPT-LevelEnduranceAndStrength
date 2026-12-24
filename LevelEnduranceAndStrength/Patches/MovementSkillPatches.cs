using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using HarmonyLib;
using LevelEnduranceAndStrength.Configuration;
using SPTushonka.Reflection.Patching;
using System.Reflection;
using UnityEngine;
using MovementParams = EFT.SkillManager.MovementParams;
using PhysicalSkillGains = EFT.SkillManager.__c__DisplayClass140_0;

namespace LevelEnduranceAndStrength.Patches
{
    internal static class MovementSkillPatches
    {
        internal static void Enable()
        {
            new EnduranceGainPatch(Resolve(nameof(PhysicalSkillGains._CreatePhysical_b__0))).Enable(); // Sprint
            new EnduranceGainPatch(Resolve(nameof(PhysicalSkillGains._CreatePhysical_b__1))).Enable(); // Movement
            new StrengthGainPatch(Resolve(nameof(PhysicalSkillGains._CreatePhysical_b__2))).Enable(); // Sprint
            new StrengthGainPatch(Resolve(nameof(PhysicalSkillGains._CreatePhysical_b__3))).Enable(); // Movement
        }

        private static MethodInfo Resolve(string method)
        {
            return AccessTools.Method(typeof(PhysicalSkillGains), method);
        }
    }

    internal static class MovementGainScaler
    {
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

        internal static bool TryGetYellowRate(float overweight, ConfigEntry<float> start, ConfigEntry<float> end, out float rate)
        {
            rate = 0f;
            if (overweight <= 0f)
                return false;

            var yellowEnd = YellowEnd;
            if (overweight > yellowEnd)
                return false;

            rate = Mathf.Lerp(start.Value, end.Value, overweight / yellowEnd);
            return true;
        }
    }

    internal class EnduranceGainPatch(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return target;
        }

        [PatchPostfix]
        public static void Postfix(object __instance, MethodBase __originalMethod, MovementParams movement, ref float __result)
        {
            // Only add gain where none is given, so Skills Extended's "Always Level Endurance" stays untouched
            if (__result > 0f)
                return;

            if (!MovementGainScaler.TryGetYellowRate(movement.Overweight, Settings.EnduranceStart, Settings.EnduranceEnd, out var rate))
                return;

            // Endurance only gains while not overweight, so evaluate it as if we weren't.
            // This runs the postfix again, which then does nothing.
            movement.Overweight = 0f;
            __result = (float)__originalMethod.Invoke(__instance, [movement]) * rate;
        }
    }

    internal class StrengthGainPatch(MethodBase target) : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return target;
        }

        [PatchPostfix]
        public static void Postfix(MovementParams movement, ref float __result)
        {
            if (MovementGainScaler.TryGetYellowRate(movement.Overweight, Settings.StrengthStart, Settings.StrengthEnd, out var rate))
                __result *= rate;
        }
    }
}
