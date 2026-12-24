using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells a creature casts while an active spell affects it have a trait too, as holy, except those with a trait that goes against it, as unholy.
    public sealed class ActiveSpellCastTrait
    {
        private readonly string TraitPath;
        // The paths of the traits that go against it, separated by |.
        private readonly string ExcludedTraitPaths;

        public ActiveSpellCastTrait(string TraitPath, string ExcludedTraitPaths)
        {
            this.TraitPath = TraitPath;
            this.ExcludedTraitPaths = ExcludedTraitPaths;
        }

        public void AddTo(List<string> ListSpellTraitPath)
        {
            foreach (string ExcludedTraitPath in ExcludedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (ListSpellTraitPath.Contains(ExcludedTraitPath))
                {
                    return;
                }
            }

            if (!ListSpellTraitPath.Contains(TraitPath))
            {
                ListSpellTraitPath.Add(TraitPath);
            }
        }
    }
}
