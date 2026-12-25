using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent is not caught off-guard by a creature of the level of the character.
    public sealed class OpponentDeniesAdvantageRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentDeniesAdvantageRequirement()
            : this(null)
        {
        }

        public OpponentDeniesAdvantageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Denies Advantage", Params)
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
            return Params.BattleContext.Opponent.Combat.DeniesAdvantageOf(Params.BattleContext.Self) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentDeniesAdvantageRequirement NewRequirement = new OpponentDeniesAdvantageRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentDeniesAdvantageRequirement CopyRequirement = (OpponentDeniesAdvantageRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Valid when the opponent can be caught off-guard instead.")]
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
