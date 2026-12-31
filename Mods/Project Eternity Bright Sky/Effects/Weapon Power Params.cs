using System.Reflection;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The effects and requirements the powers of Dark Cloud's weapons are made of, with the context they share.
    /// </summary>
    public class WeaponPowerParams
    {
        public readonly WeaponPowerContext GlobalContext;
        public readonly Dictionary<string, BaseEffect> DicEffect;
        public readonly Dictionary<string, BaseSkillRequirement> DicRequirement;
        public readonly Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget;

        public WeaponPowerParams()
        {
            GlobalContext = new WeaponPowerContext();
            DicEffect = new Dictionary<string, BaseEffect>();
            DicRequirement = new Dictionary<string, BaseSkillRequirement>();
            DicAutomaticSkillTarget = new Dictionary<string, AutomaticSkillTargetType>();
            DicAutomaticSkillTarget.Add(EffectActivationExecuteOnly.Name, new EffectActivationExecuteOnly());

            foreach (Assembly LoadedAssembly in EffectAssemblies.Load())
            {
                foreach (KeyValuePair<string, BaseEffect> LoadedEffect in BaseEffect.LoadFromAssembly(LoadedAssembly, typeof(WeaponPowerEffect), this))
                {
                    DicEffect.Add(LoadedEffect.Key, LoadedEffect.Value);
                }

                foreach (KeyValuePair<string, BaseSkillRequirement> LoadedRequirement in BaseSkillRequirement.LoadFromAssembly(LoadedAssembly,
                    typeof(WeaponPowerRequirement), this))
                {
                    DicRequirement.Add(LoadedRequirement.Key, LoadedRequirement.Value);
                }
            }
        }
    }
}
