using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character makes more of its checks for some actions, as an Escape whose success is always a critical one.
    public sealed class PassiveCheckImprovementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Check Improvement";

        private string _ActionNames = "Escape";
        private string _RolledDegrees = "Success";
        private StrikeDegree _FinalDegree = StrikeDegree.CriticalSuccess;
        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.None;

        public PassiveCheckImprovementEffect()
            : base(Name, false)
        {
        }

        public PassiveCheckImprovementEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionNames = BR.ReadString();
            _RolledDegrees = BR.ReadString();
            _FinalDegree = (StrikeDegree)BR.ReadByte();
            _MinimumRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionNames);
            BW.Write(_RolledDegrees);
            BW.Write((byte)_FinalDegree);
            BW.Write((byte)_MinimumRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListCheckImprovement.Add(new CheckImprovement(_ActionNames, _RolledDegrees, _FinalDegree, _MinimumRank));
            return "Better " + _ActionNames;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveCheckImprovementEffect NewEffect = new PassiveCheckImprovementEffect(Params);
            NewEffect._ActionNames = _ActionNames;
            NewEffect._RolledDegrees = _RolledDegrees;
            NewEffect._FinalDegree = _FinalDegree;
            NewEffect._MinimumRank = _MinimumRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveCheckImprovementEffect CopyEffect = (PassiveCheckImprovementEffect)Copy;
            _ActionNames = CopyEffect._ActionNames;
            _RolledDegrees = CopyEffect._RolledDegrees;
            _FinalDegree = CopyEffect._FinalDegree;
            _MinimumRank = CopyEffect._MinimumRank;
        }

        #region Properties

        [Category("Check")]
        [Description("The actions the checks are for, separated by |, as Escape|Shove.")]
        [DefaultValue("Escape")]
        public string ActionNames
        {
            get
            {
                return _ActionNames;
            }

            set
            {
                _ActionNames = value;
            }
        }

        [Category("Check")]
        [Description("The degrees that change, separated by |, as Failure|CriticalFailure.")]
        [DefaultValue("Success")]
        public string RolledDegrees
        {
            get
            {
                return _RolledDegrees;
            }

            set
            {
                _RolledDegrees = value;
            }
        }

        [Category("Check")]
        [Description("What they become.")]
        [DefaultValue(StrikeDegree.CriticalSuccess)]
        public StrikeDegree FinalDegree
        {
            get
            {
                return _FinalDegree;
            }

            set
            {
                _FinalDegree = value;
            }
        }

        [Category("Check")]
        [Description("The rank the character must have with the skill it rolls. None for any check, an attack roll included.")]
        [DefaultValue(Proficiency.ProficiencyRanks.None)]
        public Proficiency.ProficiencyRanks MinimumRank
        {
            get
            {
                return _MinimumRank;
            }

            set
            {
                _MinimumRank = value;
            }
        }

        #endregion
    }
}
