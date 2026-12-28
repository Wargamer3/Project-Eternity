using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the opponent would meet the DC of the spell with that natural roll and the skill: whether a check is worth its action to it.
    public sealed class OpponentSkillMeetsDifficultyRequirement : LifeSimRequirement
    {
        private string _SkillName = "Performance";
        private int _Natural = 11;
        private bool _Excluded = false;

        public OpponentSkillMeetsDifficultyRequirement()
            : this(null)
        {
        }

        public OpponentSkillMeetsDifficultyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Skill Meets Difficulty", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillName = BR.ReadString();
            _Natural = BR.ReadInt32();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SkillName);
            BW.Write(_Natural);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            int Total = Params.BattleContext.Opponent.Combat.GetSkillCheckModifier(_SkillName) + _Natural;
            return (Total >= Params.SpellCastContext.DifficultyClass) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSkillMeetsDifficultyRequirement NewRequirement = new OpponentSkillMeetsDifficultyRequirement(Params);
            NewRequirement._SkillName = _SkillName;
            NewRequirement._Natural = _Natural;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentSkillMeetsDifficultyRequirement CopyRequirement = (OpponentSkillMeetsDifficultyRequirement)Copy;
            _SkillName = CopyRequirement._SkillName;
            _Natural = CopyRequirement._Natural;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The skill, such as Performance.")]
        [DefaultValue("Performance")]
        public string SkillName
        {
            get
            {
                return _SkillName;
            }

            set
            {
                _SkillName = value;
            }
        }

        [Category("Opponent")]
        [Description("The natural roll that must be enough.")]
        [DefaultValue(11)]
        public int Natural
        {
            get
            {
                return _Natural;
            }

            set
            {
                _Natural = value;
            }
        }

        [Category("Opponent")]
        [Description("True when it must not be enough.")]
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
