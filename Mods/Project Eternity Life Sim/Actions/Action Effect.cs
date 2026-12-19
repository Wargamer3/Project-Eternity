using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class ActionEffect
    {
        public readonly string EffectTypeName;
        protected LifeSimCharacterParams Params;

        protected ActionEffect(string EffectTypeName)
        {
            this.EffectTypeName = EffectTypeName;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(EffectTypeName);

            DoWrite(BW);
        }

        public void Init(LifeSimCharacterParams Params)
        {
            this.Params = Params;
        }

        public abstract void DoWrite(BinaryWriter BW);

        public abstract ActionEffect LoadCopy(BinaryReader BR);

        /// <summary>
        /// Gives the owner what the capability grants for as long as the owner has it, such as a known focus spell or a known stance.
        /// Called when the owner receives the capability and each time its passive bonuses are computed.
        /// The capability is <see cref="EffectActivationContext.ActivatedAction"/> of the activation context.
        /// </summary>
        public abstract void OnEquip();

        public abstract void ActivateFromMenu(CharacterCapability ActionToExecute);

        /// <summary>
        /// True when the owner can activate this capability now. A menu then offers it, and selecting it calls <see cref="ActivateFromMenu"/>.
        /// </summary>
        public virtual bool CanActivate(CharacterCapability ActionToExecute)
        {
            return false;
        }

        public abstract void ActivateAutomatedAction();

        /// <summary>Updates <see cref="LifeSimCharacterParams.AIActionPreview"/> using the activation context, without acting.</summary>
        /// <returns>True when the effect's outcome was accounted for, including a preview with no change.</returns>
        public virtual bool PreviewForAI()
        {
            return false;
        }

        public override string ToString()
        {
            return EffectTypeName;
        }

        public static Dictionary<string, ActionEffect> LoadFromAssembly(Assembly ActiveAssembly, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, ActionEffect> DicEffect = new Dictionary<string, ActionEffect>();

            List<ActionEffect> ListLoadedActionEffect = ReflectionHelper.GetObjectsFromBaseTypes<ActionEffect>(TypeOfRequirement, ActiveAssembly.GetTypes(), Args);

            foreach (ActionEffect LoadedActionEffect in ListLoadedActionEffect)
            {
                DicEffect.Add(LoadedActionEffect.EffectTypeName, LoadedActionEffect);
            }

            return DicEffect;
        }

        public static Dictionary<string, ActionEffect> LoadFromAssemblyFiles(string[] ArrayFilePath, Type TypeOfRequirement, params object[] Args)
        {
            Dictionary<string, ActionEffect> DicEffect = new Dictionary<string, ActionEffect>();

            for (int F = 0; F < ArrayFilePath.Length; F++)
            {
                Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly(ArrayFilePath[F]);
                if (ActiveAssembly == null)
                {
                    continue;
                }
                foreach (KeyValuePair<string, ActionEffect> ActiveEffect in LoadFromAssembly(ActiveAssembly, TypeOfRequirement, Args))
                {
                    DicEffect.Add(ActiveEffect.Key, ActiveEffect.Value);
                }
            }

            return DicEffect;
        }
    }
}
