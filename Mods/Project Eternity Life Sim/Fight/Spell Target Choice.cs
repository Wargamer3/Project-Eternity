using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature a character chooses for a spell to act on now, or none to decline: the one it casts its reaction spell at, as the one a transposition swaps
    // into the attack's way, the one it releases a granted spell at, or the one the limbs of its bulwark attack at the start of its turn. Without a spell, the creature
    // its Strike also hurts, as beside the one an axe struck.
    // A chooser without a player chooses at once (ChooseAITarget).
    public sealed class SpellTargetChoice
    {
        public readonly PlayerCharacter Chooser;
        public readonly string Prompt;
        // Null for the choice of a Strike.
        public readonly CastableSpell TargetingSpell;
        // The creature whose enemies the choice harms: the user of the spell, or the attacker.
        public readonly PlayerCharacter ActingCreature;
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
            ActingCreature = TargetingSpell.SpellUser;
        }

        // The creature the Strike of the attacker also hurts.
        public SpellTargetChoice(PlayerCharacter Attacker, string Prompt, List<PlayerCharacter> ListTarget)
        {
            Chooser = Attacker;
            ActingCreature = Attacker;
            this.Prompt = Prompt;
            this.ListTarget = ListTarget;
            HarmsTarget = true;
        }

        public string GetQuestion()
        {
            if (TargetingSpell == null)
            {
                return Prompt;
            }

            return Prompt + " " + TargetingSpell.CastSpell.Name + " on:";
        }

        public void Answer(PlayerCharacter ChosenTarget)
        {
            this.ChosenTarget = ChosenTarget;
            Answered = true;
        }

        // The first creature of the list the AI chooses: one hostile to the acting creature for a spell or a Strike that harms it, one that isn't otherwise.
        // Null when none fits.
        public PlayerCharacter ChooseAITarget(Skirmish Fight)
        {
            foreach (PlayerCharacter ListedTarget in ListTarget)
            {
                if (Fight.Relations.IsHostile(ActingCreature, ListedTarget) == HarmsTarget)
                {
                    return ListedTarget;
                }
            }

            return null;
        }
    }
}
