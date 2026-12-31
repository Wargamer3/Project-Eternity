using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character always has a bonus to some rolls or DCs, by their names (RollNames), as those to Shove, or its DC against a Trip.
    public sealed class PassiveRollBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Roll Bonus";

        private string _Kind = "Circumstance";
        private int _Value = 1;
        private string _Rolls = "Shove";

        public PassiveRollBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveRollBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _Rolls = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_Rolls);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListPassiveRollBonus.Add(new PassiveRollBonus(_Kind, _Value, _Rolls));
            return "+" + _Value + " to " + _Rolls;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveRollBonusEffect NewEffect = new PassiveRollBonusEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._Rolls = _Rolls;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveRollBonusEffect CopyEffect = (PassiveRollBonusEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _Rolls = CopyEffect._Rolls;
        }

        #region Properties

        [Category("Bonus")]
        [Description("Circumstance, Status or Item: only the best bonus of a kind counts.")]
        [DefaultValue("Circumstance")]
        public string Kind
        {
            get
            {
                return _Kind;
            }

            set
            {
                _Kind = value;
            }
        }

        [Category("Bonus")]
        [Description("The bonus.")]
        [DefaultValue(1)]
        public int Value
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

        [Category("Bonus")]
        [Description("The names of the rolls and the DCs, separated by commas, as Shove, Trip, Trip DC, Athletics DC, Stealth or Feint, or of a trait given to checks (Passive Check Trait), as Bravado.")]
        [DefaultValue("Shove")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }

            set
            {
                _Rolls = value;
            }
        }

        #endregion
    }
}
