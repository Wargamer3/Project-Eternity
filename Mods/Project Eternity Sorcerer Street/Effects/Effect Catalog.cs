using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ProjectEternity.Core;
#if !WINDOWS_UAP
using Roslyn;
#endif

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    internal sealed class SorcererStreetEffectCatalog
    {
        private const string EffectDirectory = "Effects/Sorcerer Street";

        internal readonly Type[] ArrayType;

        public SorcererStreetEffectCatalog()
        {
            List<Type> ListType = new List<Type>();
            HashSet<Assembly> SeenAssemblies = new HashSet<Assembly>();
            foreach (Assembly EffectAssembly in ReflectionHelper.GetPluginAssemblies(EffectDirectory, SearchOption.TopDirectoryOnly))
            {
                if (ReflectionHelper.TrackPluginAssembly(SeenAssemblies, EffectAssembly))
                {
                    ListType.AddRange(EffectAssembly.GetTypes());
                }
            }
#if !WINDOWS_UAP
            foreach (Assembly EffectAssembly in RoslynWrapper.GetCompiledAssembliesFromFolder(EffectDirectory, "*.csx", SearchOption.TopDirectoryOnly))
            {
                if (ReflectionHelper.TrackPluginAssembly(SeenAssemblies, EffectAssembly))
                {
                    ListType.AddRange(EffectAssembly.GetTypes());
                }
            }
#endif
            ArrayType = ListType.ToArray();
        }
    }
}
