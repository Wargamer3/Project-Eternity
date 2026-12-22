using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moment a creature's check has its degree, valid when the degree is one of those given, as a critical failure.
    public sealed class CheckDegreeRequirement : LifeSimRequirement
    {
        private string _Degrees = "CriticalFailure";

        public CheckDegreeRequirement()
            : this(null)
        {
        }

        public CheckDegreeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Degree", Params)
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
            string Degree = Params.SpellCastContext.Trigger.Check.Degree.ToString();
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
            CheckDegreeRequirement NewRequirement = new CheckDegreeRequirement(Params);

            NewRequirement._Degrees = _Degrees;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckDegreeRequirement CopyRequirement = (CheckDegreeRequirement)Copy;

            _Degrees = CopyRequirement._Degrees;
        }

        #region Properties

        [Category("Check")]
        [Description("The degrees of the check, separated by |: CriticalSuccess, Success, Failure, CriticalFailure.")]
        [DefaultValue("CriticalFailure")]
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
