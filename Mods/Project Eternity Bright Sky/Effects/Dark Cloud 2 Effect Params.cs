using System.IO;
using System.Reflection;
using System.Collections.Generic;
#if !WINDOWS_UAP
using Roslyn;
#endif
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The effects and requirements of the DLLs and scripts in Effects/Bright Sky, with the context they share.
    /// </summary>
    public class DarkCloud2EffectParams
    {
        private const string EffectFolder = "Effects/Bright Sky";
        private const string ScriptPattern = "*.csx";

        public readonly WeaponEffectContext GlobalContext;
        public readonly Dictionary<string, BaseEffect> DicEffect;
        public readonly Dictionary<string, BaseSkillRequirement> DicRequirement;
        public readonly Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget;

        public DarkCloud2EffectParams()
        {
            GlobalContext = new WeaponEffectContext();
            DicEffect = new Dictionary<string, BaseEffect>();
            DicRequirement = new Dictionary<string, BaseSkillRequirement>();
            DicAutomaticSkillTarget = new Dictionary<string, AutomaticSkillTargetType>();
            DicAutomaticSkillTarget.Add(EffectActivationExecuteOnly.Name, new EffectActivationExecuteOnly());

            foreach (string PluginPath in ReflectionHelper.GetPluginAssemblyFiles(EffectFolder, SearchOption.TopDirectoryOnly))
            {
                AddAssembly(ReflectionHelper.LoadPluginAssembly(PluginPath));
            }

#if WINDOWS_UAP
            // On the Xbox the DLLs are part of the package, which its launcher registers.
            ReflectionHelper.ForEachUnseenAssembly(new HashSet<Assembly>(), AddAssembly);
#endif
#if !WINDOWS_UAP
            if (Directory.Exists(EffectFolder) && Directory.GetFiles(EffectFolder, ScriptPattern).Length > 0)
            {
                foreach (Assembly ScriptAssembly in RoslynWrapper.GetCompiledAssembliesFromFolder(EffectFolder, ScriptPattern, SearchOption.TopDirectoryOnly))
                {
                    AddAssembly(ScriptAssembly);
                }
            }
#endif
        }

        private void AddAssembly(Assembly LoadedAssembly)
        {
            foreach (KeyValuePair<string, BaseEffect> LoadedEffect in BaseEffect.LoadFromAssembly(LoadedAssembly, typeof(DarkCloud2Effect), this))
            {
                DicEffect.Add(LoadedEffect.Key, LoadedEffect.Value);
            }

            foreach (KeyValuePair<string, BaseSkillRequirement> LoadedRequirement in BaseSkillRequirement.LoadFromAssembly(LoadedAssembly, typeof(DarkCloud2Requirement), this))
            {
                DicRequirement.Add(LoadedRequirement.Key, LoadedRequirement.Value);
            }
        }
    }
}
