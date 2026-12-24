using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A trait the user of a spell has while the spell lasts, instead of others of its own that no longer act.
    public sealed class SpellTraitSwap
    {
        public readonly Trait GainedTrait;
        public readonly List<string> ListReplacedTraitPath;

        public SpellTraitSwap(Trait GainedTrait, List<string> ListReplacedTraitPath)
        {
            this.GainedTrait = GainedTrait;
            this.ListReplacedTraitPath = new List<string>(ListReplacedTraitPath);
        }
    }
}
