using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is dying, as the creature a spell stabilizes, or isn't when excluded.
    public sealed class OpponentDyingRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentDyingRequirement()
            : this(null)
        {
        }

        public OpponentDyingRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Dying", Params)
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

            return (Params.BattleContext.Opponent.Combat.DyingValue > 0) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentDyingRequirement NewRequirement = new OpponentDyingRequirement(Params);

            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentDyingRequirement CopyRequirement = (OpponentDyingRequirement)Copy;

            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when the opponent must not be dying.")]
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
