using System.IO;
using System.Reflection;
using AdvancedStashSorting;
using AdvancedStashSorting.Patches;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT;
using SPTushonka.Reflection.Il2Cpp;

[assembly: AssemblyProduct(ModInfo.Name)]
[assembly: AssemblyTitle(ModInfo.Name)]
[assembly: AssemblyDescription(ModInfo.Description)]
[assembly: AssemblyCopyright(ModInfo.Copyright)]
[assembly: AssemblyVersion(ModInfo.Version)]
[assembly: AssemblyFileVersion(ModInfo.Version)]
[assembly: AssemblyInformationalVersion(ModInfo.Version)]

namespace AdvancedStashSorting;

[BepInPlugin(ModInfo.Guid, ModInfo.ClientName, ModInfo.Version)]
[BepInDependency(UIFixesCompatPatch.PluginGuid, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(CaliberUnderNameCompat.PluginGuid, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.sptushonka.core")]
public class Plugin : BasePlugin
{
    public static ManualLogSource LogSource;

    public override void Load()
    {
        LogSource = Log;
        Il2CppInjection.RegisterAll(Assembly.GetExecutingAssembly(), Log);

        string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string confPath = Path.Combine(pluginDir, "AdvancedStashSorting.json");

        AdvancedStashSorting.Config.Load(confPath);

        LocalizationManager lm = LocalizationManager.Instance;
        Localization.Culture = lm.Culture;
        lm.AddLocaleUpdateListener(() => Localization.Culture = lm.Culture);

        Localization.LoadLocales(pluginDir);

        new SortButtonPatch().Enable();
        new ItemSorterCriteriaPatch().Enable();
        new SortPreparationPatch().Enable();
        new TextInputCommandPatch().Enable();
        EditTagWindowPatch.Enable();

        UIFixesCompatPatch.EnableIfAvailable();
    }
}
