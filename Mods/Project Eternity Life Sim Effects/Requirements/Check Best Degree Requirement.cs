using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the best degree of the check that was just made is one of these. For a check compared to the DC of each of several creatures, it is the best of its
    // results; for another one, its degree.
    public sealed class CheckBestDegreeRequirement : LifeSimRequirement
    {
        private string _Degrees = "Success|CriticalSuccess";

        public CheckBestDegreeRequirement()
            : this(null)
        {
        }

        public CheckBestDegreeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Best Degree", Params)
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
            string BestDegree = Params.SpellCastContext.Trigger.Check.BestDegree.ToString();
            foreach (string Degree in _Degrees.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Degree == BestDegree)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CheckBestDegreeRequirement NewRequirement = new CheckBestDegreeRequirement(Params);
            NewRequirement._Degrees = _Degrees;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckBestDegreeRequirement CopyRequirement = (CheckBestDegreeRequirement)Copy;
            _Degrees = CopyRequirement._Degrees;
        }

        #region Properties

        [Category("Check")]
        [Description("The degrees, separated by |: CriticalFailure, Failure, Success or CriticalSuccess.")]
        [DefaultValue("Success|CriticalSuccess")]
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
