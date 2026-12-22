using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is flying, or isn't when it is excluded, such as the creatures on the ground a shockwave can trip.
    public sealed class OpponentFlyingRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentFlyingRequirement()
            : this(null)
        {
        }

        public OpponentFlyingRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Flying", Params)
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

            return OverworldEncounter.IsHoldingFlight(Params.BattleContext.Opponent) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentFlyingRequirement NewRequirement = new OpponentFlyingRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentFlyingRequirement CopyRequirement = (OpponentFlyingRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when the opponent must not be flying.")]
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
