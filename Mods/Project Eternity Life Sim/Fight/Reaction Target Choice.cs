using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature a reactor chooses to cast its reaction spell at, as the one a transposition swaps into the attack's way, or none to decline.
    // A reactor without a player chooses at once (CastableSpell.ChooseAIReactionTarget).
    public sealed class ReactionTargetChoice
    {
        public readonly PlayerCharacter Chooser;
        public readonly string Prompt;
        public readonly CastableSpell ReactionSpell;
        public readonly List<PlayerCharacter> ListReactionTarget;
        public bool Answered;
        // Null when the reactor declined.
        public PlayerCharacter ChosenTarget;

        public ReactionTargetChoice(PlayerCharacter Chooser, string Prompt, CastableSpell ReactionSpell, List<PlayerCharacter> ListReactionTarget)
        {
            this.Chooser = Chooser;
            this.Prompt = Prompt;
            this.ReactionSpell = ReactionSpell;
            this.ListReactionTarget = ListReactionTarget;
        }

        public void Answer(PlayerCharacter ChosenTarget)
        {
            this.ChosenTarget = ChosenTarget;
            Answered = true;
        }
    }
}
