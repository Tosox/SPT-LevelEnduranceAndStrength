using BepInEx;
using LevelEnduranceAndStrength.Configuration;
using LevelEnduranceAndStrength.Patches;
using SPT.Reflection.Patching;

namespace LevelEnduranceAndStrength
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        private readonly ModulePatch[] _patches =
        [
            new MovementActionFactorPatch(),
            new SkillConstructorPatch()
        ];

        internal void Awake()
        {
            Settings.Init(Config);

            foreach (var patch in _patches)
                patch.Enable();

            Logger.LogInfo("Plugin loaded successfully");
        }

        internal void OnDestroy()
        {
            foreach (var patch in _patches)
                patch.Disable();
        }
    }
}
