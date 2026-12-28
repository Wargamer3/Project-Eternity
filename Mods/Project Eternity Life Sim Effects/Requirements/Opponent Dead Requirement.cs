using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for a dead creature, or for one that isn't. It can count only one that died lately, or one no effect killed at once.
    public sealed class OpponentDeadRequirement : LifeSimRequirement
    {
        private int _WithinRounds = 0;
        private bool _SparesKillingEffects = false;
        private bool _Excluded = false;

        public OpponentDeadRequirement()
            : this(null)
        {
        }

        public OpponentDeadRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Dead", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WithinRounds = BR.ReadInt32();
            _SparesKillingEffects = BR.ReadBoolean();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_WithinRounds);
            BW.Write(_SparesKillingEffects);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            CharacterCombat Combat = Params.BattleContext.Opponent.Combat;
            if (_Excluded)
            {
                return !Combat.Dead;
            }

            if (!Combat.Dead || (_SparesKillingEffects && Combat.DiedOfKillingEffect))
            {
                return false;
            }

            return _WithinRounds <= 0 || (Params.BattleContext.Fight != null && Params.BattleContext.Fight.Round - Combat.DeathRound <= _WithinRounds);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentDeadRequirement NewRequirement = new OpponentDeadRequirement(Params);
            NewRequirement._WithinRounds = _WithinRounds;
            NewRequirement._SparesKillingEffects = _SparesKillingEffects;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentDeadRequirement CopyRequirement = (OpponentDeadRequirement)Copy;
            _WithinRounds = CopyRequirement._WithinRounds;
            _SparesKillingEffects = CopyRequirement._SparesKillingEffects;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Effects")]
        [Description("How many rounds ago it died at the most, 1 for the round in progress and the one before. 0 for any time.")]
        [DefaultValue(0)]
        public int WithinRounds
        {
            get
            {
                return _WithinRounds;
            }

            set
            {
                _WithinRounds = value;
            }
        }

        [Category("Effects")]
        [Description("True to leave out a creature that an effect killed at once, as a death effect.")]
        [DefaultValue(false)]
        public bool SparesKillingEffects
        {
            get
            {
                return _SparesKillingEffects;
            }

            set
            {
                _SparesKillingEffects = value;
            }
        }

        [Category("Effects")]
        [Description("True for a creature that isn't dead instead.")]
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
