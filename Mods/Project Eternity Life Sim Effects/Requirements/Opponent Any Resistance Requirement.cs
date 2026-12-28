using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the opponent has a resistance of at least that much, whatever it is to.
    public sealed class OpponentAnyResistanceRequirement : LifeSimRequirement
    {
        private int _MinimumAmount = 1;
        private bool _Excluded = false;

        public OpponentAnyResistanceRequirement()
            : this(null)
        {
        }

        public OpponentAnyResistanceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Any Resistance", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumAmount = BR.ReadInt32();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumAmount);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            int GreatestResistance = 0;
            foreach (DamageResistance OwnResistance in Params.BattleContext.Opponent.Combat.GetResistances())
            {
                GreatestResistance = Math.Max(GreatestResistance, OwnResistance.Amount);
            }

            return (GreatestResistance >= _MinimumAmount) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentAnyResistanceRequirement NewRequirement = new OpponentAnyResistanceRequirement(Params);
            NewRequirement._MinimumAmount = _MinimumAmount;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentAnyResistanceRequirement CopyRequirement = (OpponentAnyResistanceRequirement)Copy;
            _MinimumAmount = CopyRequirement._MinimumAmount;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The least resistance.")]
        [DefaultValue(1)]
        public int MinimumAmount
        {
            get
            {
                return _MinimumAmount;
            }

            set
            {
                _MinimumAmount = value;
            }
        }

        [Category("Opponent")]
        [Description("True when the opponent must have none.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
