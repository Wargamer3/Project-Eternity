using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent attacked anybody on this turn, as at the end of its turn.
    public sealed class OpponentHasAttackedThisTurnRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentHasAttackedThisTurnRequirement()
            : this(null)
        {
        }

        public OpponentHasAttackedThisTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Has Attacked This Turn", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return Params.BattleContext.Opponent.Combat.Attacked != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHasAttackedThisTurnRequirement NewRequirement = new OpponentHasAttackedThisTurnRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHasAttackedThisTurnRequirement CopyRequirement = (OpponentHasAttackedThisTurnRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when it must not have attacked.")]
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
