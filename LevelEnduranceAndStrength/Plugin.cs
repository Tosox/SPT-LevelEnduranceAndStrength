using BepInEx;
using BepInEx.Unity.IL2CPP;
using LevelEnduranceAndStrength.Configuration;
using LevelEnduranceAndStrength.Patches;
using System.Linq;

namespace LevelEnduranceAndStrength
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency("com.sptushonka.core")]
    [BepInDependency(SkillsExtended.PluginGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BasePlugin
    {
        public override void Load()
        {
            Settings.Init(Config);

            foreach (var target in EnduranceGainPatch.GameTargets)
                new EnduranceGainPatch(target).Enable();

            foreach (var target in StrengthGainPatch.GameTargets)
                new StrengthGainPatch(target).Enable();

            PatchSkillsExtended();

            Log.LogInfo("Plugin loaded successfully");
        }

        private void PatchSkillsExtended()
        {
            if (!IL2CPPChainloader.Instance.Plugins.TryGetValue(SkillsExtended.PluginGuid, out var info) || info.Instance == null)
                return;

            var assembly = info.Instance.GetType().Assembly;
            var endurance = SkillsExtended.GetEnduranceTargets(assembly).ToArray();
            var strength = SkillsExtended.GetStrengthTargets(assembly).ToArray();
            if (endurance.Contains(null) || strength.Contains(null))
            {
                Log.LogWarning($"Skills Extended {info.Metadata.Version} is not supported, its Endurance and Strength gains stay unchanged");
                return;
            }

            foreach (var target in endurance)
                new EnduranceGainPatch(target).Enable();

            foreach (var target in strength)
                new StrengthGainPatch(target).Enable();
        }
    }
}
