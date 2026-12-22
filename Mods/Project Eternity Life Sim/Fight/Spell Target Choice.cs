using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature a character chooses for a spell to act on now, or none to decline: the one it casts its reaction spell at, as the one a transposition swaps
    // into the attack's way, the one it releases a granted spell at, or the one the limbs of its bulwark attack at the start of its turn.
    // A chooser without a player chooses at once (ChooseAITarget).
    public sealed class SpellTargetChoice
    {
        public readonly PlayerCharacter Chooser;
        public readonly string Prompt;
        public readonly CastableSpell TargetingSpell;
        public readonly List<PlayerCharacter> ListTarget;
        // The spell harms the creature it acts on, as an attack: the AI chooses a creature hostile to the spell user, and one that isn't otherwise.
        public readonly bool HarmsTarget;
        public bool Answered;
        // Null when the chooser declined.
        public PlayerCharacter ChosenTarget;

        public SpellTargetChoice(PlayerCharacter Chooser, string Prompt, CastableSpell TargetingSpell, List<PlayerCharacter> ListTarget, bool HarmsTarget)
        {
            this.Chooser = Chooser;
            this.Prompt = Prompt;
            this.TargetingSpell = TargetingSpell;
            this.ListTarget = ListTarget;
            this.HarmsTarget = HarmsTarget;
        }

        public void Answer(PlayerCharacter ChosenTarget)
        {
            this.ChosenTarget = ChosenTarget;
            Answered = true;
        }

        // The first creature of the list the AI has the spell act on: one hostile to the spell user for a spell that harms it, one that isn't otherwise.
        // Null when none fits.
        public PlayerCharacter ChooseAITarget(Skirmish Fight)
        {
            foreach (PlayerCharacter ListedTarget in ListTarget)
            {
                if (Fight.Relations.IsHostile(TargetingSpell.SpellUser, ListedTarget) == HarmsTarget)
                {
                    return ListedTarget;
                }
            }

            return null;
        }
    }
}
