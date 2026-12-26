using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace ProjectEternity.Xbox
{
    /// <summary>
    /// A Debug package compiles each method the first time it runs, which holds a frame of the match. This compiles them all beforehand, on a thread of its own.
    /// </summary>
    public sealed class StartupCodeCompilation
    {
        private static readonly string[] ArraySystemAssemblyName = new string[] { "System", "Microsoft", "Windows", "mscorlib", "netstandard" };

        private readonly List<Assembly> ListGameAssembly;

        public StartupCodeCompilation(Assembly[] ArrayLoadedAssembly)
        {
            ListGameAssembly = new List<Assembly>();
            foreach (Assembly LoadedAssembly in ArrayLoadedAssembly)
            {
                if (!LoadedAssembly.IsDynamic && !IsSystemAssembly(LoadedAssembly.GetName().Name))
                {
                    ListGameAssembly.Add(LoadedAssembly);
                }
            }
        }

        private static bool IsSystemAssembly(string AssemblyName)
        {
            foreach (string SystemAssemblyName in ArraySystemAssemblyName)
            {
                if (AssemblyName.StartsWith(SystemAssemblyName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public void Start()
        {
            Thread CompilationThread = new Thread(CompileAssemblies);
            CompilationThread.IsBackground = true;
            CompilationThread.Priority = ThreadPriority.BelowNormal;
            CompilationThread.Start();
        }

        private void CompileAssemblies()
        {
            foreach (Assembly GameAssembly in ListGameAssembly)
            {
                foreach (Type GameType in GameAssembly.GetTypes())
                {
                    CompileType(GameType);
                }
            }
        }

        private static void CompileType(Type GameType)
        {
            BindingFlags DeclaredMembers = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (MethodInfo GameMethod in GameType.GetMethods(DeclaredMembers))
            {
                CompileMethod(GameMethod);
            }

            foreach (ConstructorInfo GameConstructor in GameType.GetConstructors(DeclaredMembers))
            {
                CompileMethod(GameConstructor);
            }
        }

        /// <summary>
        /// A method without code of its own, or whose types are only known where it is called, can't be compiled here.
        /// </summary>
        private static void CompileMethod(MethodBase GameMethod)
        {
            bool IsProvidedBySystem = (GameMethod.GetMethodImplementationFlags() & (MethodImplAttributes.CodeTypeMask | MethodImplAttributes.InternalCall)) != 0
                || (GameMethod.Attributes & MethodAttributes.PinvokeImpl) != 0;
            if (!IsProvidedBySystem && !GameMethod.IsAbstract && !GameMethod.ContainsGenericParameters)
            {
                RuntimeHelpers.PrepareMethod(GameMethod.MethodHandle);
            }
        }
    }
}
