using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character's deity grants domains, and the domain its feat is taken for is one of them.
    public sealed class DeityDomainUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public enum DomainLists { Main, Alternate }

        public const string UnlockTypeName = "Deity Domain";

        private DomainLists _DomainList = DomainLists.Main;

        public DeityDomainUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return GetDomainPaths().Count > 0;
        }

        public override bool AllowsSubject(string Subject)
        {
            return GetDomainPaths().Contains(Subject);
        }

        private List<string> GetDomainPaths()
        {
            DevoteeBenefits Benefits = Params.Owner.Deity.DevoteeBenefits;
            if (_DomainList == DomainLists.Main)
            {
                return Benefits.ListDomainRelativePath;
            }

            return Benefits.ListAlternateDomainRelativePath;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_DomainList);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new DeityDomainUnlockRequirementEvaluator { _DomainList = _DomainList };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new DeityDomainUnlockRequirementEvaluator { _DomainList = (DomainLists)BR.ReadByte() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("The domains the feat can be taken for: those of the character's deity, or its alternate ones.")]
        [DefaultValue(DomainLists.Main)]
        public DomainLists DomainList
        {
            get
            {
                return _DomainList;
            }

            set
            {
                _DomainList = value;
            }
        }

        #endregion
    }
}
