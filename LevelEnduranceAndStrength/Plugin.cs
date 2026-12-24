using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using LevelEnduranceAndStrength.Compatibility;
using LevelEnduranceAndStrength.Configuration;
using LevelEnduranceAndStrength.Patches;

namespace LevelEnduranceAndStrength
{
    [BepInPlugin(ModInfo.ModGuid, ModInfo.Name, ModInfo.Version)]
    [BepInDependency("com.cj.skillsextended", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.sptushonka.core", "~5.0.0")]
    public class Plugin : BasePlugin
    {
        internal static new ManualLogSource Log { get; private set; }

        public override void Load()
        {
            Log = base.Log;
            Settings.Init(Config);

            MovementSkillPatches.Enable();

            if (IL2CPPChainloader.Instance.Plugins.TryGetValue("com.cj.skillsextended", out var skillsExtended))
                SkillsExtended.Init(skillsExtended);

            Log.LogInfo("Plugin loaded successfully");
        }
    }
}
