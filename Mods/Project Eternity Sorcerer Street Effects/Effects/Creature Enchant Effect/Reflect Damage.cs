using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Operators;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattleAttackDamagePhase;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReflectDamageEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Reflect Damage";
        private const int AISummonScore = 10;
        private const int AIHandKeepScore = 10;

        private AttackTypes[] _ArrayReflectType;
        private NumberTypes _SignOperator;
        private string _Value;
        private bool _IncreasesExistingReflection;

        public ReflectDamageEffect()
            : base(Name, false)
        {
            _ArrayReflectType = new AttackTypes[0];
            _SignOperator = NumberTypes.Relative;
            _Value = "100";
        }

        public ReflectDamageEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _ArrayReflectType = new AttackTypes[0];
            _SignOperator = NumberTypes.Relative;
            _Value = "100";
        }

        protected override void Load(BinaryReader BR)
        {
            int ReflectTypeLength = BR.ReadByte();
            _ArrayReflectType = new AttackTypes[ReflectTypeLength];
            for (int A = 0; A < ReflectTypeLength; ++A)
            {
                _ArrayReflectType[A] = (AttackTypes)BR.ReadByte();
            }
            _SignOperator = (NumberTypes)BR.ReadByte();
            _Value = BR.ReadString();
            _IncreasesExistingReflection = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_ArrayReflectType.Length);
            for (int A = 0; A < _ArrayReflectType.Length; ++A)
            {
                BW.Write((byte)_ArrayReflectType[A]);
            }
            BW.Write((byte)_SignOperator);
            BW.Write(_Value);
            BW.Write(_IncreasesExistingReflection);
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
            DamageReflection NewReflection = new DamageReflection(_ArrayReflectType, _SignOperator, Params.ActiveParser.Evaluate(_Value), _IncreasesExistingReflection);
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).AddReflection(NewReflection);

            return "Reflect " + _Value + "% Damage";
        }

        protected override BaseEffect DoCopy()
        {
            ReflectDamageEffect NewEffect = new ReflectDamageEffect(Params);

            NewEffect._ArrayReflectType = (AttackTypes[])_ArrayReflectType.Clone();
            NewEffect._SignOperator = _SignOperator;
            NewEffect._Value = _Value;
            NewEffect._IncreasesExistingReflection = _IncreasesExistingReflection;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReflectDamageEffect NewEffect = (ReflectDamageEffect)Copy;

            _ArrayReflectType = (AttackTypes[])NewEffect._ArrayReflectType.Clone();
            _SignOperator = NewEffect._SignOperator;
            _Value = NewEffect._Value;
            _IncreasesExistingReflection = NewEffect._IncreasesExistingReflection;
        }

        #region Properties

        [Category("Effects")]
        [Description("The attacks this creature reflects back to the attacker.")]
        public AttackTypes[] ReflectionTypes
        {
            get
            {
                return _ArrayReflectType;
            }
            set
            {
                _ArrayReflectType = value;
            }
        }

        [Category("Effects")]
        [Description("Relative reflects a percentage of the incoming damage. Absolute reflects a fixed amount.")]
        [DefaultValue(NumberTypes.Relative)]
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

        [Category("Effects")]
        [Description("The amount reflected, as a percentage when the sign operator is Relative.")]
        [DefaultValue("100")]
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

        [Category("Effects")]
        [Description("Adds Value to a reflection the creature already has against the attack (a percentage of it when Relative). Without one, reflects Value.")]
        [DefaultValue(false)]
        public bool IncreasesExistingReflection
        {
            get
            {
                return _IncreasesExistingReflection;
            }
            set
            {
                _IncreasesExistingReflection = value;
            }
        }

        #endregion
    }
}
