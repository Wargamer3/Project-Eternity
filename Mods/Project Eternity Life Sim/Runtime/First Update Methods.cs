using System;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Methods measured compiling on the first playable tick. Preparing their code
    // leaves the world clock, character state and player input untouched.
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    internal sealed class FirstUpdateMethodsAttribute : Attribute
    {
        private readonly string[] ArrayMethodNames;
        private static bool Prepared;

        public FirstUpdateMethodsAttribute(params string[] ArrayMethodNames)
        {
            this.ArrayMethodNames = ArrayMethodNames;
        }

        internal static void Prepare()
        {
            if (Prepared)
            {
                return;
            }

            const BindingFlags DeclaredMethods = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (Type SimulationType in typeof(NavMapGameManager).Assembly.GetTypes())
            {
                FirstUpdateMethodsAttribute Selection = SimulationType.GetCustomAttribute<FirstUpdateMethodsAttribute>(false);
                if (Selection == null)
                {
                    continue;
                }
                foreach (MethodInfo SimulationMethod in SimulationType.GetMethods(DeclaredMethods))
                {
                    if (Array.IndexOf(Selection.ArrayMethodNames, SimulationMethod.Name) >= 0)
                    {
                        RuntimeHelpers.PrepareMethod(SimulationMethod.MethodHandle);
                    }
                }
            }
            Prepared = true;
        }
    }
}
