using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True for a failed check with a skill the character is trained in, against a known DC, that a number plus its proficiency bonus alone would pass.
    public sealed class CheckWouldSucceedRequirement : LifeSimRequirement
    {
        private int _Number = 12;

        public CheckWouldSucceedRequirement()
            : this(null)
        {
        }

        public CheckWouldSucceedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Would Succeed", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Number = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Number);
        }

        public override bool CanActivatePassive()
        {
            CheckEvent FailedCheck = Params.SpellCastContext.Trigger.Check;
            if (FailedCheck.Kind != CheckEvent.CheckKinds.Skill || FailedCheck.DifficultyClass <= 0)
            {
                return false;
            }

            CharacterCombat Combat = FailedCheck.Creature.Combat;
            return Combat.GetSkillRank(FailedCheck.SkillName) > Proficiency.ProficiencyRanks.None && _Number + Combat.AssuredChecks.GetBonus(FailedCheck.SkillName) >= FailedCheck.DifficultyClass;
        }

        public override BaseSkillRequirement Copy()
        {
            CheckWouldSucceedRequirement NewRequirement = new CheckWouldSucceedRequirement(Params);
            NewRequirement._Number = _Number;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckWouldSucceedRequirement CopyRequirement = (CheckWouldSucceedRequirement)Copy;
            _Number = CopyRequirement._Number;
        }

        #region Properties

        [Category("Check")]
        [Description("The number.")]
        [DefaultValue(12)]
        public int Number
        {
            get
            {
                return _Number;
            }

            set
            {
                _Number = value;
            }
        }

        #endregion
    }
}
