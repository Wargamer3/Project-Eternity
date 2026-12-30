using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid against an opponent that has a free hand, or that has none.
    public sealed class OpponentFreeHandRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentFreeHandRequirement()
            : this(null)
        {
        }

        public OpponentFreeHandRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Free Hand", Params)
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

            return (Params.BattleContext.Opponent.Combat.GetFreeHandCount() > 0) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentFreeHandRequirement NewRequirement = new OpponentFreeHandRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentFreeHandRequirement CopyRequirement = (OpponentFreeHandRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True for an opponent without a free hand instead.")]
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
