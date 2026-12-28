using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for a failed check whose result a bonus would make better, at the moments of a failed roll, for a reaction that isn't spent for nothing.
    public sealed class CheckImprovesWithBonusRequirement : LifeSimRequirement
    {
        private int _Bonus = 2;
        private bool _NeedsSuccess = true;

        public CheckImprovesWithBonusRequirement()
            : this(null)
        {
        }

        public CheckImprovesWithBonusRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Improves With Bonus", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
            _NeedsSuccess = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Bonus);
            BW.Write(_NeedsSuccess);
        }

        public override bool CanActivatePassive()
        {
            CheckEvent RolledCheck = Params.SpellCastContext.Trigger.Check;
            if (RolledCheck.DifficultyClass <= 0)
            {
                return false;
            }

            StrikeDegree BetterDegree = PracticeMath.Degree(RolledCheck.Natural, RolledCheck.Bonus + _Bonus, RolledCheck.Penalty, RolledCheck.DifficultyClass);
            return BetterDegree > RolledCheck.Degree && (!_NeedsSuccess || BetterDegree >= StrikeDegree.Success);
        }

        public override BaseSkillRequirement Copy()
        {
            CheckImprovesWithBonusRequirement NewRequirement = new CheckImprovesWithBonusRequirement(Params);
            NewRequirement._Bonus = _Bonus;
            NewRequirement._NeedsSuccess = _NeedsSuccess;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckImprovesWithBonusRequirement CopyRequirement = (CheckImprovesWithBonusRequirement)Copy;
            _Bonus = CopyRequirement._Bonus;
            _NeedsSuccess = CopyRequirement._NeedsSuccess;
        }

        #region Properties

        [Category("Effects")]
        [Description("The bonus.")]
        [DefaultValue(2)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        [Category("Effects")]
        [Description("True when the bonus has to make it a success. False when a failure instead of a critical failure is enough.")]
        [DefaultValue(true)]
        public bool NeedsSuccess
        {
            get
            {
                return _NeedsSuccess;
            }

            set
            {
                _NeedsSuccess = value;
            }
        }

        #endregion
    }
}
