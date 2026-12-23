using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the opponent takes its turn, as a creature that walks into a line of stars instead of being pushed into it, or during another turn when excluded.
    public sealed class OpponentOwnTurnRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentOwnTurnRequirement()
            : this(null)
        {
        }

        public OpponentOwnTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Own Turn", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            // A cast is prepared without a target to know what it needs.
            if (Opponent == null || Opponent.Combat.CombatEncounter == null)
            {
                return false;
            }

            return (Opponent.Combat.CombatEncounter.Fight.Acting == Opponent) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentOwnTurnRequirement NewRequirement = new OpponentOwnTurnRequirement(Params);

            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentOwnTurnRequirement CopyRequirement = (OpponentOwnTurnRequirement)Copy;

            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when it must be the turn of another creature.")]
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
