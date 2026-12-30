using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid against an opponent that has a swim Speed, or that has none.
    public sealed class OpponentSwimSpeedRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentSwimSpeedRequirement()
            : this(null)
        {
        }

        public OpponentSwimSpeedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Swim Speed", Params)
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

            return (Params.BattleContext.Opponent.Combat.SwimSpeedFeet > 0) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSwimSpeedRequirement NewRequirement = new OpponentSwimSpeedRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentSwimSpeedRequirement CopyRequirement = (OpponentSwimSpeedRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True for an opponent without a swim Speed instead.")]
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
