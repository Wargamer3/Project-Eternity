using System;
using System.Reflection;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DefaultAI
    {
        public static Action<PlayerCharacter> Fill;

        public static void ApplyDefaults(PlayerCharacter Character)
        {
            if (Character == null)
            {
                return;
            }

            EnsureBound();
            if (Fill != null)
            {
                Fill(Character);
            }
        }

        static void EnsureBound()
        {
            if (Fill != null)
            {
                return;
            }

            Assembly[] ArrayLoaded = AppDomain.CurrentDomain.GetAssemblies();
            for (int L = 0; L < ArrayLoaded.Length; L++)
            {
                if (ArrayLoaded[L].GetName().Name != "Project Eternity Life Sim Effects")
                {
                    continue;
                }

                Type Found = ArrayLoaded[L].GetType("ProjectEternity.GameScreens.LifeSimScreen.DefaultCharacterAI");
                MethodInfo Assign;
                if (Found == null)
                {
                    Assign = null;
                }
                else
                {
                    Assign = Found.GetMethod("Assign", BindingFlags.Public | BindingFlags.Static);
                }
                if (Assign != null)
                {
                    Fill = (Action<PlayerCharacter>)Delegate.CreateDelegate(typeof(Action<PlayerCharacter>), Assign);
                }
            }
        }
    }
}
