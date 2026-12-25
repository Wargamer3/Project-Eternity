using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character took one of the options in the choice, such as an order it joined with a feat instead of with its class.
    public sealed class ChoseOptionUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Chose Option";

        private string _ChoiceName = "";
        private string _Options = "";
        private bool _Excluded = false;

        public ChoseOptionUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            string Selection = Params.Owner.GetLevelUpSelection(_ChoiceName);
            bool IsChosen = false;
            foreach (string Option in _Options.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                IsChosen |= Option == Selection;
            }

            return IsChosen != _Excluded;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_Options);
            BW.Write(_Excluded);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new ChoseOptionUnlockRequirementEvaluator { _ChoiceName = _ChoiceName, _Options = _Options, _Excluded = _Excluded };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new ChoseOptionUnlockRequirementEvaluator { _ChoiceName = BR.ReadString(), _Options = BR.ReadString(), _Excluded = BR.ReadBoolean() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Name of the choice, as the feat or the trait that offers it writes it.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Requirement")]
        [Description("The options, as the paths of the traits a trait choice offers, separated by |. One of them was taken.")]
        [DefaultValue("")]
        public string Options
        {
            get
            {
                return _Options;
            }

            set
            {
                _Options = value;
            }
        }

        [Category("Requirement")]
        [Description("True when none of the options was taken instead.")]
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
