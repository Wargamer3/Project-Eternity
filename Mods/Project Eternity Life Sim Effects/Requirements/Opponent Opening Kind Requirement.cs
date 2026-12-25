using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent gave one of the openings, at the Opponent Opening moment and for the skills that follow the Strike it brought.
    public sealed class OpponentOpeningKindRequirement : LifeSimRequirement
    {
        private bool _Movement = false;
        private bool _ManipulateAction = true;
        private bool _RangedAttack = true;
        private bool _ConcentrateAction = false;

        public OpponentOpeningKindRequirement()
            : this(null)
        {
        }

        public OpponentOpeningKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Opening Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Movement = BR.ReadBoolean();
            _ManipulateAction = BR.ReadBoolean();
            _RangedAttack = BR.ReadBoolean();
            _ConcentrateAction = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Movement);
            BW.Write(_ManipulateAction);
            BW.Write(_RangedAttack);
            BW.Write(_ConcentrateAction);
        }

        public override bool CanActivatePassive()
        {
            switch (Params.WatcherReactionContext.Opening)
            {
                case EncounterWatcherReactions.Openings.Movement:
                    return _Movement;

                case EncounterWatcherReactions.Openings.ManipulateAction:
                    return _ManipulateAction;

                case EncounterWatcherReactions.Openings.ConcentrateAction:
                    return _ConcentrateAction;

                case EncounterWatcherReactions.Openings.Maneuver:
                    return false;

                default:
                    return _RangedAttack;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentOpeningKindRequirement NewRequirement = new OpponentOpeningKindRequirement(Params);
            NewRequirement._Movement = _Movement;
            NewRequirement._ManipulateAction = _ManipulateAction;
            NewRequirement._RangedAttack = _RangedAttack;
            NewRequirement._ConcentrateAction = _ConcentrateAction;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentOpeningKindRequirement CopyRequirement = (OpponentOpeningKindRequirement)Copy;
            _Movement = CopyRequirement._Movement;
            _ManipulateAction = CopyRequirement._ManipulateAction;
            _RangedAttack = CopyRequirement._RangedAttack;
            _ConcentrateAction = CopyRequirement._ConcentrateAction;
        }

        #region Properties

        [Category("Opening")]
        [Description("A move.")]
        [DefaultValue(false)]
        public bool Movement
        {
            get
            {
                return _Movement;
            }
            set
            {
                _Movement = value;
            }
        }

        [Category("Opening")]
        [Description("A manipulate action.")]
        [DefaultValue(true)]
        public bool ManipulateAction
        {
            get
            {
                return _ManipulateAction;
            }
            set
            {
                _ManipulateAction = value;
            }
        }

        [Category("Opening")]
        [Description("A ranged attack.")]
        [DefaultValue(true)]
        public bool RangedAttack
        {
            get
            {
                return _RangedAttack;
            }
            set
            {
                _RangedAttack = value;
            }
        }

        [Category("Opening")]
        [Description("A concentrate action that is not a manipulate action too.")]
        [DefaultValue(false)]
        public bool ConcentrateAction
        {
            get
            {
                return _ConcentrateAction;
            }
            set
            {
                _ConcentrateAction = value;
            }
        }

        #endregion
    }
}
