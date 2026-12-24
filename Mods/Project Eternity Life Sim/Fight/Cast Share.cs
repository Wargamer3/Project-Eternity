using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lasting casts of a spell or an action of another creature that count as those of the creature that has this, as the prey a hunter points out to it, with the
    // traits of that other creature that come with them.
    public sealed class CastShare
    {
        public readonly PlayerCharacter CastUser;
        public readonly string SpellPath;
        // Separated by |.
        public readonly string TraitPaths;
        // The spell it ends with. Null for one that lasts its time whatever becomes of the spell that gave it.
        public readonly ActiveSpell EndingSpell;
        public readonly SpellClock Clock;

        public CastShare(PlayerCharacter CastUser, string SpellPath, string TraitPaths, ActiveSpell EndingSpell, SpellClock Clock)
        {
            this.CastUser = CastUser;
            this.SpellPath = SpellPath;
            this.TraitPaths = TraitPaths;
            this.EndingSpell = EndingSpell;
            this.Clock = Clock;
        }

        public bool Includes(ActiveSpell LastingSpell)
        {
            return LastingSpell.SpellUser == CastUser && string.Equals(LastingSpell.CastSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase);
        }

        // The traits that come with it, of those that act for the other creature now.
        public List<Trait> GetTraits()
        {
            List<Trait> ListSharedTrait = new List<Trait>();
            foreach (Trait ActingTrait in CastUser.GetActingTraits())
            {
                foreach (string TraitPath in TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    if (string.Equals(ActingTrait.AssetPath, TraitPath, StringComparison.OrdinalIgnoreCase))
                    {
                        ListSharedTrait.Add(ActingTrait);
                    }
                }
            }

            return ListSharedTrait;
        }
    }
}
