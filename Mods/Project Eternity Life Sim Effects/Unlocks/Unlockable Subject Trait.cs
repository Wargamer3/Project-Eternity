using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the character the trait its feat was taken for, as the lesson a patron teaches: the subjects of the feat are the paths of the traits it can give.
    public sealed class UnlockableSubjectTrait : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Subject Trait";

        private Trait GrantedTrait;

        public UnlockableSubjectTrait()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            string TraitPath = Params.UnlockingFeatSubject;
            if (TraitPath.Length == 0)
            {
                return;
            }

            if (GrantedTrait == null || GrantedTrait.AssetPath != TraitPath)
            {
                GrantedTrait = new Trait(TraitPath);
            }

            Params.Owner.GrantLevelUpTrait(GrantedTrait);
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSubjectTrait();
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSubjectTrait();
        }
    }
}
