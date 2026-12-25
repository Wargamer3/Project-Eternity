using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeForcefulDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Forceful Damage";

        private int _SecondStrikeDamagePerDie = 1;
        private int _LaterStrikeDamagePerDie = 2;

        public StrikeForcefulDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeForcefulDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SecondStrikeDamagePerDie = BR.ReadInt32();
            _LaterStrikeDamagePerDie = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SecondStrikeDamagePerDie);
            BW.Write(_LaterStrikeDamagePerDie);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Roll.StrikesWithThisWeapon > 0;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            int DamagePerDie = _LaterStrikeDamagePerDie;
            if (Roll.StrikesWithThisWeapon == 1)
            {
                DamagePerDie = _SecondStrikeDamagePerDie;
            }

            Roll.RaiseCircumstanceDamageBonus(Roll.DiceCount * DamagePerDie);

            return "Forceful damage " + (Roll.DiceCount * DamagePerDie);
        }

        protected override BaseEffect DoCopy()
        {
            StrikeForcefulDamageEffect NewEffect = new StrikeForcefulDamageEffect(Params);

            NewEffect._SecondStrikeDamagePerDie = _SecondStrikeDamagePerDie;
            NewEffect._LaterStrikeDamagePerDie = _LaterStrikeDamagePerDie;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeForcefulDamageEffect CopyEffect = (StrikeForcefulDamageEffect)Copy;

            _SecondStrikeDamagePerDie = CopyEffect._SecondStrikeDamagePerDie;
            _LaterStrikeDamagePerDie = CopyEffect._LaterStrikeDamagePerDie;
        }

        #region Properties

        [Category("Strike")]
        [Description("Damage added per weapon damage die on the second strike of the turn with the weapon.")]
        [DefaultValue(1)]
        public int SecondStrikeDamagePerDie
        {
            get
            {
                return _SecondStrikeDamagePerDie;
            }
            set
            {
                _SecondStrikeDamagePerDie = value;
            }
        }

        [Category("Strike")]
        [Description("Damage added per weapon damage die on the third and later strikes of the turn with the weapon.")]
        [DefaultValue(2)]
        public int LaterStrikeDamagePerDie
        {
            get
            {
                return _LaterStrikeDamagePerDie;
            }
            set
            {
                _LaterStrikeDamagePerDie = value;
            }
        }

        #endregion
    }
}
