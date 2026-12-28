using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the level of the opponent is in the range, as a song that only kills the weaker ones.
    public sealed class OpponentLevelBetweenRequirement : LifeSimRequirement
    {
        private int _MinimumLevel = -1;
        private int _MaximumLevel = 30;

        public OpponentLevelBetweenRequirement()
            : this(null)
        {
        }

        public OpponentLevelBetweenRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Level Between", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumLevel = BR.ReadInt32();
            _MaximumLevel = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumLevel);
            BW.Write(_MaximumLevel);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent.Level >= _MinimumLevel && Opponent.Level <= _MaximumLevel;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentLevelBetweenRequirement NewRequirement = new OpponentLevelBetweenRequirement(Params);
            NewRequirement._MinimumLevel = _MinimumLevel;
            NewRequirement._MaximumLevel = _MaximumLevel;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentLevelBetweenRequirement CopyRequirement = (OpponentLevelBetweenRequirement)Copy;
            _MinimumLevel = CopyRequirement._MinimumLevel;
            _MaximumLevel = CopyRequirement._MaximumLevel;
        }

        #region Properties

        [Category("Creature")]
        [Description("The lowest level.")]
        [DefaultValue(-1)]
        public int MinimumLevel
        {
            get
            {
                return _MinimumLevel;
            }

            set
            {
                _MinimumLevel = value;
            }
        }

        [Category("Creature")]
        [Description("The highest level.")]
        [DefaultValue(30)]
        public int MaximumLevel
        {
            get
            {
                return _MaximumLevel;
            }

            set
            {
                _MaximumLevel = value;
            }
        }

        #endregion
    }
}
