using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has a weakness to something, whatever it is.
    public sealed class OpponentAnyWeaknessRequirement : LifeSimRequirement
    {
        private int _MinimumAmount = 1;
        private bool _Excluded = false;

        public OpponentAnyWeaknessRequirement()
            : this(null)
        {
        }

        public OpponentAnyWeaknessRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Any Weakness", Params)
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

            return (Params.BattleContext.Opponent.Combat.GetHighestWeakness() >= _MinimumAmount) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentAnyWeaknessRequirement NewRequirement = new OpponentAnyWeaknessRequirement(Params);
            NewRequirement._MinimumAmount = _MinimumAmount;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentAnyWeaknessRequirement CopyRequirement = (OpponentAnyWeaknessRequirement)Copy;
            _MinimumAmount = CopyRequirement._MinimumAmount;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Weakness")]
        [Description("The least its highest weakness must be.")]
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

        [Category("Weakness")]
        [Description("Valid when it has no such weakness instead.")]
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
