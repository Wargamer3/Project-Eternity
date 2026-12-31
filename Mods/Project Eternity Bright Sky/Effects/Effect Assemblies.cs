using System.IO;
using System.Reflection;
using System.Collections.Generic;
#if !WINDOWS_UAP
using Roslyn;
#endif
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The DLLs and scripts of Effects/Bright Sky, which hold the effects and requirements of the weapons of both games.
    /// </summary>
    public static class EffectAssemblies
    {
        private const string EffectFolder = "Effects/Bright Sky";
        private const string ScriptPattern = "*.csx";

        public static List<Assembly> Load()
        {
            List<Assembly> ListAssembly = new List<Assembly>();
            foreach (string PluginPath in ReflectionHelper.GetPluginAssemblyFiles(EffectFolder, SearchOption.TopDirectoryOnly))
            {
                ListAssembly.Add(ReflectionHelper.LoadPluginAssembly(PluginPath));
            }

#if WINDOWS_UAP
            // On the Xbox the DLLs are part of the package, which its launcher registers.
            ReflectionHelper.ForEachUnseenAssembly(new HashSet<Assembly>(), ListAssembly.Add);
#endif
#if !WINDOWS_UAP
            if (Directory.Exists(EffectFolder) && Directory.GetFiles(EffectFolder, ScriptPattern).Length > 0)
            {
                ListAssembly.AddRange(RoslynWrapper.GetCompiledAssembliesFromFolder(EffectFolder, ScriptPattern, SearchOption.TopDirectoryOnly));
            }
#endif

            return ListAssembly;
        }
    }
}
