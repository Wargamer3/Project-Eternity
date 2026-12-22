using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments once an attack is rolled, valid when its degree is one of those given, as a critical hit, or a Strike that succeeds or fails.
    public sealed class TargetedAttackDegreeRequirement : LifeSimRequirement
    {
        private string _Degrees = "CriticalSuccess";

        public TargetedAttackDegreeRequirement()
            : this(null)
        {
        }

        public TargetedAttackDegreeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Targeted Attack Degree", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Degrees = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Degrees);
        }

        public override bool CanActivatePassive()
        {
            string Degree = Params.TargetedAttackContext.Degree.ToString();
            foreach (string ListedDegree in _Degrees.Split('|'))
            {
                if (ListedDegree.Trim() == Degree)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            TargetedAttackDegreeRequirement NewRequirement = new TargetedAttackDegreeRequirement(Params);

            NewRequirement._Degrees = _Degrees;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TargetedAttackDegreeRequirement CopyRequirement = (TargetedAttackDegreeRequirement)Copy;

            _Degrees = CopyRequirement._Degrees;
        }

        #region Properties

        [Category("Attack")]
        [Description("The degrees of the attack, separated by |: CriticalSuccess, Success, Failure, CriticalFailure.")]
        [DefaultValue("CriticalSuccess")]
        public string Degrees
        {
            get
            {
                return _Degrees;
            }
            set
            {
                _Degrees = value;
            }
        }

        #endregion
    }
}
