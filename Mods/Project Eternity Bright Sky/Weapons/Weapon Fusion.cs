using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What fusing an attachment with a weapon of Dark Cloud 2 gives (AfterSpectolFusion): a weapon Spectrumized at level 5 or more leaves the
    /// better attack of the two and a quarter of the other, anything else adds its attack; the durability and the elements add up, the special
    /// powers join, all within the weapon's highest values, and the synth points pay the attachment's spectrum value.
    /// </summary>
    public class WeaponFusion
    {
        private const int WeakerAttackShare = 4;

        public readonly OwnedWeapon Target;

        /// <summary>
        /// The ten values after the fusion and what each gains, in the order of an attachment's.
        /// </summary>
        public readonly int[] ArrayStatus;
        public readonly int[] ArrayGain;
        public readonly List<string> ListEffectName;
        public readonly int SynthPoints;
        public readonly bool AreEffectsChanged;

        public WeaponFusion(OwnedWeapon Target, DarkCloud2Attachment Part, WeaponEffects Effects)
        {
            this.Target = Target;
            ArrayStatus = WeaponSynthesis.GetStatus(Target);
            ArrayGain = new int[DarkCloud2Attachment.StatusCount];
            int PartAttack = Part.ArrayStatus[DarkCloud2Attachment.StatusAttack];
            int Attack = Target.Attack + PartAttack;
            if (Part.SpectrumType == DarkCloud2Attachment.SpectrumTypes.Weapon)
            {
                Attack = Math.Max(Target.Attack, PartAttack) + Math.Min(Target.Attack, PartAttack) / WeakerAttackShare;
            }

            ArrayStatus[DarkCloud2Attachment.StatusAttack] = Attack;
            for (int S = DarkCloud2Attachment.StatusEndurance; S < DarkCloud2Attachment.StatusCount; ++S)
            {
                ArrayStatus[S] += Part.ArrayStatus[S];
            }

            WeaponSynthesis.CheckLimits(Target.Definition, ArrayStatus);
            int[] ArrayOldStatus = WeaponSynthesis.GetStatus(Target);
            for (int S = 0; S < DarkCloud2Attachment.StatusCount; ++S)
            {
                ArrayGain[S] = ArrayStatus[S] - ArrayOldStatus[S];
            }

            ListEffectName = Effects.JoinEffects(Target.ListEffectName, Part.ListEffectName);
            AreEffectsChanged = !WeaponEffects.AreSame(ListEffectName, Target.ListEffectName);
            SynthPoints = Math.Max(0, Target.SynthPoints - Part.SpectrumValue);
        }

        /// <summary>
        /// Whether one of the ten values rises.
        /// </summary>
        public bool IsRaised
        {
            get
            {
                foreach (int ActiveGain in ArrayGain)
                {
                    if (ActiveGain > 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public void Apply()
        {
            Target.SetEffects(ListEffectName);
            Target.SynthPoints = SynthPoints;
            WeaponSynthesis.SetStatus(Target, ArrayStatus);
        }
    }
}
