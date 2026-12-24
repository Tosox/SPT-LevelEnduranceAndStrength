using BepInEx;
using LevelEnduranceAndStrength.Patches;
using System.Reflection;

namespace LevelEnduranceAndStrength.Compatibility
{
    // Replaces the game's gain functions with its own
    internal static class SkillsExtended
    {
        internal static void Init(PluginInfo pluginInfo)
        {
            if (pluginInfo?.Instance == null)
                return;

            var assembly = pluginInfo.Instance.GetType().Assembly;

            var enduranceSprint = Resolve(assembly, "EnduranceSkill+EnduranceActions", "SprintAction");
            var enduranceMovement = Resolve(assembly, "EnduranceSkill+EnduranceActions", "MovementAction");
            var strengthSprint = Resolve(assembly, "StrengthSkill+StrengthActions", "SprintAction");
            var strengthMovement = Resolve(assembly, "StrengthSkill+StrengthActions", "MovementAction");

            if (enduranceSprint == null || enduranceMovement == null || strengthSprint == null || strengthMovement == null)
            {
                Plugin.Log.LogWarning("Skills Extended is installed but its Endurance and Strength gains could not be found!");
                return;
            }

            new EnduranceGainPatch(enduranceSprint).Enable();
            new EnduranceGainPatch(enduranceMovement).Enable();
            new StrengthGainPatch(strengthSprint).Enable();
            new StrengthGainPatch(strengthMovement).Enable();
        }

        private static MethodInfo Resolve(Assembly assembly, string actions, string method)
        {
            return assembly.GetType("SkillsExtended.Skills.SkillClasses.Physical." + actions, false)
                ?.GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
        }
    }
}
