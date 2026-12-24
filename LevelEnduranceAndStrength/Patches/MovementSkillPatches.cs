using Comfort.Common;
using EFT;
using HarmonyLib;
using LevelEnduranceAndStrength.Configuration;
using SPTushonka.Reflection.Patching;
using System.Collections.Generic;
using System.Reflection;
using MovementGains = EFT.SkillManager.__c__DisplayClass140_0;
using MovementParams = EFT.SkillManager.MovementParams;

namespace LevelEnduranceAndStrength.Patches
{
    internal static class Yellow
    {
        // Overweight runs 0..1 across BaseOverweightLimits and yellow ends where WalkOverweightLimits starts.
        // Carry weight modifiers scale both limits equally, so this fraction is the same for every player.
        private static float End
        {
            get
            {
                var stamina = Singleton<GlobalConfiguration>.Instance.Stamina;
                var baseLimits = stamina.BaseOverweightLimits;
                return (stamina.WalkOverweightLimits.x - baseLimits.x) / (baseLimits.y - baseLimits.x);
            }
        }

        // How far into yellow the player is, from 0 at its start to 1 at its end
        internal static bool TryGetProgress(float overweight, out float progress)
        {
            progress = 0f;
            if (overweight <= 0f)
                return false;

            var end = End;
            if (overweight > end)
                return false;

            progress = overweight / end;
            return true;
        }
    }

    // The targets are the lambdas SkillManager.CreatePhysical passes to SkillDependency.Factor. Factor itself is inlined
    // on IL2CPP, so a patch on it never runs. The lambdas are only called through their delegates, which can't be inlined.
    // The compiler numbers them, so check them against CreatePhysical after a game update.
    internal class EnduranceGainPatch(MethodBase target) : ModulePatch
    {
        internal static readonly MethodBase[] GameTargets =
        [
            AccessTools.Method(typeof(MovementGains), nameof(MovementGains._CreatePhysical_b__0)), // SprintAction
            AccessTools.Method(typeof(MovementGains), nameof(MovementGains._CreatePhysical_b__1)) // MovementAction
        ];

        protected override MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        public static void Postfix(object __instance, MethodBase __originalMethod, MovementParams movement, ref float __result)
        {
            // Only add gain where none is given, so Skills Extended's "Always Level Endurance" stays untouched
            if (__result > 0f || !Yellow.TryGetProgress(movement.Overweight, out var progress))
                return;

            // Endurance only gains while not overweight, so evaluate it as if we weren't.
            // This runs the postfix again, which leaves the result alone because Overweight is 0.
            movement.Overweight = 0f;
            var gain = (float)__originalMethod.Invoke(__instance, [movement]);
            __result = gain * float.Lerp(Settings.EnduranceStart.Value, Settings.EnduranceEnd.Value, progress);
        }
    }

    internal class StrengthGainPatch(MethodBase target) : ModulePatch
    {
        internal static readonly MethodBase[] GameTargets =
        [
            AccessTools.Method(typeof(MovementGains), nameof(MovementGains._CreatePhysical_b__2)), // SprintAction
            AccessTools.Method(typeof(MovementGains), nameof(MovementGains._CreatePhysical_b__3)) // MovementAction
        ];

        protected override MethodBase GetTargetMethod() => target;

        [PatchPostfix]
        public static void Postfix(MovementParams movement, ref float __result)
        {
            if (Yellow.TryGetProgress(movement.Overweight, out var progress))
                __result *= float.Lerp(Settings.StrengthStart.Value, Settings.StrengthEnd.Value, progress);
        }
    }

    // Skills Extended replaces the game's lambdas with methods of its own
    internal static class SkillsExtended
    {
        internal const string PluginGuid = "com.cj.skillsextended";

        private const string Skills = "SkillsExtended.Skills.SkillClasses.Physical.";

        internal static IEnumerable<MethodBase> GetEnduranceTargets(Assembly assembly) =>
            GetTargets(assembly, Skills + "EnduranceSkill+EnduranceActions");

        internal static IEnumerable<MethodBase> GetStrengthTargets(Assembly assembly) =>
            GetTargets(assembly, Skills + "StrengthSkill+StrengthActions");

        private static IEnumerable<MethodBase> GetTargets(Assembly assembly, string typeName)
        {
            var type = assembly.GetType(typeName);
            yield return type?.GetMethod("SprintAction", [typeof(MovementParams)]);
            yield return type?.GetMethod("MovementAction", [typeof(MovementParams)]);
        }
    }
}
