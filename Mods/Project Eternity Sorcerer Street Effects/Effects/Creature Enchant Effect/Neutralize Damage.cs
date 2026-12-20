using System;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Operators;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattleAttackDamagePhase;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class NeutralizeDamageEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Neutralize Damage";
        private const int AISummonScore = 10;
        private const int AIHandKeepScore = 10;

        public AttackTypes[] ArrayNeutralizeType;
        private NumberTypes _SignOperator;
        private string _Value;

        public NeutralizeDamageEffect()
            : base(Name, false)
        {
            ArrayNeutralizeType = new AttackTypes[0];
            _SignOperator = NumberTypes.Relative;
            _Value = "100";
        }

        public NeutralizeDamageEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            ArrayNeutralizeType = new AttackTypes[0];
            _SignOperator = NumberTypes.Relative;
            _Value = "100";
        }

        protected override void Load(BinaryReader BR)
        {
            int ArrayAffinityLength = BR.ReadByte();
            ArrayNeutralizeType = new AttackTypes[ArrayAffinityLength];
            for (int A = 0; A < ArrayAffinityLength; ++A)
            {
                ArrayNeutralizeType[A] = (AttackTypes)BR.ReadByte();
            }
            _SignOperator = (NumberTypes)BR.ReadByte();
            _Value = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)ArrayNeutralizeType.Length);
            for (int A = 0; A < ArrayNeutralizeType.Length; ++A)
            {
                BW.Write((byte)ArrayNeutralizeType[A]);
            }
            BW.Write((byte)_SignOperator);
            BW.Write(_Value);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            ExpectedCreatureState.SummonScore += AISummonScore;
            ExpectedCreatureState.HandKeepScore += AIHandKeepScore;
            ++ExpectedCreatureState.DefenseAbilityCount;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ListNeutralizeType.AddRange(ArrayNeutralizeType);
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).NeutralizeSignOperator = _SignOperator;
            string NeutralizedPercent = Params.ActiveParser.Evaluate(_Value);
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).NeutralizeValue = NeutralizedPercent;

            return GetNeutralizationLabel(NeutralizedPercent);
        }

        private string GetNeutralizationLabel(string NeutralizedPercent)
        {
            if (NeutralizedPercent == "50")
            {
                return "All damage halved";
            }

            bool NeutralizesScrolls = false;
            bool NeutralizesPenetration = false;
            List<string> ListElementName = new List<string>();
            foreach (AttackTypes NeutralizeType in ArrayNeutralizeType)
            {
                switch (NeutralizeType)
                {
                    case AttackTypes.All:
                    case AttackTypes.NonScrolls:
                        return "Neutralizes All";

                    case AttackTypes.Scrolls:
                        NeutralizesScrolls = true;
                        break;

                    case AttackTypes.Penetrate:
                        NeutralizesPenetration = true;
                        break;

                    default:
                        ListElementName.Add(NeutralizeType.ToString());
                        break;
                }
            }

            if (ListElementName.Count > 0)
            {
                return "Neutralizes " + string.Join(", ", ListElementName);
            }

            if (NeutralizesScrolls && NeutralizesPenetration)
            {
                return "Scrolls and Penetrates neutralized";
            }

            if (NeutralizesPenetration)
            {
                return "Penetrating Attacks Neutralized";
            }

            if (NeutralizesScrolls)
            {
                return "Scrolls Neutralized";
            }

            return "Neutralizes All";
        }

        protected override BaseEffect DoCopy()
        {
            NeutralizeDamageEffect NewEffect = new NeutralizeDamageEffect(Params);

            NewEffect.ArrayNeutralizeType = (AttackTypes[])ArrayNeutralizeType.Clone();
            NewEffect._SignOperator = _SignOperator;
            NewEffect._Value = _Value;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            NeutralizeDamageEffect NewEffect = (NeutralizeDamageEffect)Copy;

            ArrayNeutralizeType = (AttackTypes[])NewEffect.ArrayNeutralizeType.Clone();
            _SignOperator = NewEffect._SignOperator;
            _Value = NewEffect._Value;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public AttackTypes[] Lands
        {
            get
            {
                return ArrayNeutralizeType;
            }
            set
            {
                ArrayNeutralizeType = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public NumberTypes SignOperator
        {
            get
            {
                return _SignOperator;
            }
            set
            {
                _SignOperator = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public string Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        #endregion
    }
}
