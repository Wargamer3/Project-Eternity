using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Finished A Move moment, valid when the move was a Step or a Leap, as those of a dance.
    public sealed class FinishedMoveKindRequirement : LifeSimRequirement
    {
        private bool _IncludesStep = true;
        private bool _IncludesLeap = true;

        public FinishedMoveKindRequirement()
            : this(null)
        {
        }

        public FinishedMoveKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Finished Move Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IncludesStep = BR.ReadBoolean();
            _IncludesLeap = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_IncludesStep);
            BW.Write(_IncludesLeap);
        }

        public override bool CanActivatePassive()
        {
            CreatureMove FinishedMove = Params.BattleContext.FinishedMove;
            return (_IncludesStep && FinishedMove.IsStep) || (_IncludesLeap && FinishedMove.IsLeap);
        }

        public override BaseSkillRequirement Copy()
        {
            FinishedMoveKindRequirement NewRequirement = new FinishedMoveKindRequirement(Params);
            NewRequirement._IncludesStep = _IncludesStep;
            NewRequirement._IncludesLeap = _IncludesLeap;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            FinishedMoveKindRequirement CopyRequirement = (FinishedMoveKindRequirement)Copy;
            _IncludesStep = CopyRequirement._IncludesStep;
            _IncludesLeap = CopyRequirement._IncludesLeap;
        }

        #region Properties

        [Category("Move")]
        [Description("A Step counts.")]
        [DefaultValue(true)]
        public bool IncludesStep
        {
            get
            {
                return _IncludesStep;
            }

            set
            {
                _IncludesStep = value;
            }
        }

        [Category("Move")]
        [Description("A Leap counts.")]
        [DefaultValue(true)]
        public bool IncludesLeap
        {
            get
            {
                return _IncludesLeap;
            }

            set
            {
                _IncludesLeap = value;
            }
        }

        #endregion
    }
}
