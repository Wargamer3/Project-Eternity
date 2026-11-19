using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ProjectEternity.Core;
using Roslyn;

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
            foreach (string EffectPath in Directory.GetFiles(EffectDirectory, "*.dll"))
            {
                Assembly EffectAssembly = ReflectionHelper.LoadPluginAssembly(EffectPath);
                if (ReflectionHelper.TrackPluginAssembly(SeenAssemblies, EffectAssembly))
                {
                    ListType.AddRange(EffectAssembly.GetTypes());
                }
            }
            foreach (Assembly EffectAssembly in RoslynWrapper.GetCompiledAssembliesFromFolder(EffectDirectory, "*.csx", SearchOption.TopDirectoryOnly))
            {
                if (ReflectionHelper.TrackPluginAssembly(SeenAssemblies, EffectAssembly))
                {
                    ListType.AddRange(EffectAssembly.GetTypes());
                }
            }
            ArrayType = ListType.ToArray();
        }
    }
}
