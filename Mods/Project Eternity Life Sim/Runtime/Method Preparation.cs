using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A method is compiled the first time it runs. The first fight of a session needs more than two thousand of them at once, which held up the game for half a second. All those of the game
    // and of its effects are compiled during the loading screen instead, while the world is being read.
    public static class MethodPreparation
    {
        private static Thread Worker;

        public static void Start()
        {
            if (Worker != null)
            {
                return;
            }

            Worker = new Thread(PrepareMethods);
            // At the usual priority: the game waits for the locks it holds while it compiles.
            Worker.IsBackground = true;
            Worker.Start();
        }

        private static void PrepareMethods()
        {
            List<Assembly> ListAssembly = new List<Assembly>();
            ListAssembly.Add(typeof(MethodPreparation).Assembly);
            foreach (ActionEffect LoadedEffect in LifeSimCharacterParams.DicActionEffect.Values)
            {
                if (!ListAssembly.Contains(LoadedEffect.GetType().Assembly))
                {
                    ListAssembly.Add(LoadedEffect.GetType().Assembly);
                }
            }

            foreach (Assembly PreparedAssembly in ListAssembly)
            {
                foreach (Type PreparedType in PreparedAssembly.GetTypes())
                {
                    Prepare(PreparedType);
                }
            }
        }

        // A generic type or method has no code of its own before it is used with a type.
        private static void Prepare(Type PreparedType)
        {
            if (PreparedType.ContainsGenericParameters)
            {
                return;
            }

            const BindingFlags DeclaredMembers = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            List<MethodBase> ListMethod = new List<MethodBase>(PreparedType.GetMethods(DeclaredMembers));
            ListMethod.AddRange(PreparedType.GetConstructors(DeclaredMembers));
            foreach (MethodBase PreparedMethod in ListMethod)
            {
                if (!PreparedMethod.IsAbstract && !PreparedMethod.ContainsGenericParameters && PreparedMethod.GetMethodBody() != null)
                {
                    RuntimeHelpers.PrepareMethod(PreparedMethod.MethodHandle);
                }
            }
        }
    }
}
