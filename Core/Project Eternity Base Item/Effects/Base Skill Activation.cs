using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.Core.Item
{
    public class BaseSkillActivation
    {
        public List<BaseSkillRequirement> ListRequirement;//List of every requirement criterias needed to active the Skill.
        public List<BaseEffect> ListEffect;//List of Effect to execute once activated.
        public AutomaticSkillTargetType Target;//Every effect of the activation runs on it.

        private byte _ActivationPercentage;
        private int _Weight;

        public BaseSkillActivation()
        {
            ListRequirement = new List<BaseSkillRequirement>();
            ListEffect = new List<BaseEffect>();
            _ActivationPercentage = 100;
            _Weight = -1;
        }

        public BaseSkillActivation(BaseSkillActivation Clone)
        {
            ListRequirement = new List<BaseSkillRequirement>(Clone.ListRequirement.Count);
            foreach (BaseSkillRequirement ActiveRequirement in Clone.ListRequirement)
            {
                ListRequirement.Add(ActiveRequirement.Copy());
            }

            ListEffect = new List<BaseEffect>(Clone.ListEffect.Count);
            foreach (BaseEffect ActiveEffect in Clone.ListEffect)
            {
                ListEffect.Add(ActiveEffect.Copy());
            }

            Target = Clone.Target.Copy();

            _ActivationPercentage = Clone._ActivationPercentage;
            _Weight = Clone._Weight;
        }

        public BaseSkillActivation(BinaryReader BR, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget)
        {
            ActivationPercentage = BR.ReadByte();
            _Weight = BR.ReadInt32();
            Target = AutomaticSkillTargetType.LoadCopy(BR, DicAutomaticSkillTarget);

            //Requirements
            int ListRequirementCount = BR.ReadInt32();
            ListRequirement = new List<BaseSkillRequirement>(ListRequirementCount);
            for (int R = 0; R < ListRequirementCount; R++)
            {
                ListRequirement.Add(BaseSkillRequirement.LoadCopy(BR, DicRequirement));
            }

            //Effects.
            int ListEffectCount = BR.ReadInt32();
            ListEffect = new List<BaseEffect>(ListEffectCount);
            for (int E = 0; E < ListEffectCount; E++)
            {
                ListEffect.Add(BaseEffect.FromFile(BR, DicRequirement, DicEffect, DicAutomaticSkillTarget));
            }
        }

        public bool CanActivate(string SkillRequirementToActivate, string SkillName)
        {
            bool CanActivate = true;
            for (int R = 0; R < ListRequirement.Count && CanActivate; R++)
            {
                bool IsManuallyActivated = ListRequirement[R].CanActicateManually(SkillRequirementToActivate);
                bool CanPassiveRequirement = ListRequirement[R].CanActivatePassive();

                if (!CanPassiveRequirement && !IsManuallyActivated)
                {
                    CanActivate = false;
                }
            }


            if (CanActivate)
            {
                foreach (BaseEffect ActiveEffect in ListEffect)
                {
                    if (Target.CanExecuteEffectOnTarget(ActiveEffect))
                    {
                        return true;
                    }
                }
            }


            return false;
        }

        public bool RollActivationChance()
        {
            return RandomHelper.RandomActivationCheck(_ActivationPercentage);
        }

        public void Activate(string SkillName)
        {
            if (!RollActivationChance())
            {
                return;
            }

            List<BaseEffect> ListEffectToActivate = new List<BaseEffect>(ListEffect.Count);
            foreach (BaseEffect ActiveEffect in ListEffect)
            {
                if (Target.CanExecuteEffectOnTarget(ActiveEffect))
                {
                    ListEffectToActivate.Add(ActiveEffect);
                }
            }

            Target.ExecuteAndAddEffectsToTarget(ListEffectToActivate, SkillName);
        }

        public void ForceActivate(string SkillName)
        {
            Target.ExecuteAndAddEffectsToTarget(ListEffect, SkillName);
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(ActivationPercentage);
            BW.Write(_Weight);
            Target.Save(BW);

            //Activations.
            BW.Write(ListRequirement.Count);
            for (int A = 0; A < ListRequirement.Count; A++)
            {
                ListRequirement[A].Save(BW);
            }

            //Effects.
            BW.Write(ListEffect.Count);
            for (int E = 0; E < ListEffect.Count; E++)
            {
                ListEffect[E].WriteEffect(BW);
            }
        }

        [CategoryAttribute("Activation Attributes"),
        DescriptionAttribute("Chance in percent that the activation runs. Rolled once when the activation executes, never while its requirements are only checked.")]
        public byte ActivationPercentage
        {
            get
            {
                return _ActivationPercentage;
            }

            set
            {
                _ActivationPercentage = value;
            }
        }

        [CategoryAttribute("Activation Attributes"),
        DescriptionAttribute(".")]
        public int Weight
        {
            get
            {
                return _Weight;
            }

            set
            {
                _Weight = value;
            }
        }
    }
}
