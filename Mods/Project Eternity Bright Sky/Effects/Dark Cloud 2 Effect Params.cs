using System.Reflection;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The effects and requirements of the DLLs and scripts in Effects/Bright Sky, with the context they share.
    /// </summary>
    public class DarkCloud2EffectParams
    {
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

            foreach (Assembly LoadedAssembly in EffectAssemblies.Load())
            {
                AddAssembly(LoadedAssembly);
            }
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
