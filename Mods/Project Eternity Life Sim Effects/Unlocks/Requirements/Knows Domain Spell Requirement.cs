using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character knows the first spell of a domain, and of the one its feat is taken for, as a feat that teaches the advanced spell of a domain asks.
    public sealed class KnowsDomainSpellUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Knows Domain Spell";

        public KnowsDomainSpellUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            DevoteeBenefits Benefits = Params.Owner.Deity.DevoteeBenefits;
            List<string> ListDomainPath = new List<string>(Benefits.ListDomainRelativePath);
            ListDomainPath.AddRange(Benefits.ListAlternateDomainRelativePath);
            foreach (string DomainPath in ListDomainPath)
            {
                if (AllowsSubject(DomainPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override bool AllowsSubject(string Subject)
        {
            return Params.Owner.Spells.Knows(Domain.GetDomain(Subject).DomainSpellRelativePath);
        }

        protected override void DoWrite(BinaryWriter BW)
        {
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new KnowsDomainSpellUnlockRequirementEvaluator();
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new KnowsDomainSpellUnlockRequirementEvaluator();
        }
    }
}
