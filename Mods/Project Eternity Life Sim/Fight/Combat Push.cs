namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CombatPushResult
    {
        public readonly PlayerCharacter Target;
        public readonly int RequestedSteps;
        public readonly int MovedSteps;
        public readonly PlayerCharacter BlockingCombatant;
        public readonly bool HitSolid;

        internal CombatPushResult(PlayerCharacter Target, int RequestedSteps, int MovedSteps, PlayerCharacter BlockingCombatant, bool HitSolid)
        {
            this.Target = Target;
            this.RequestedSteps = RequestedSteps;
            this.MovedSteps = MovedSteps;
            this.BlockingCombatant = BlockingCombatant;
            this.HitSolid = HitSolid;
        }
    }

    public abstract class CombatPushConfirmation
    {
        public readonly string Prompt;

        protected CombatPushConfirmation(string Prompt)
        {
            this.Prompt = Prompt;
        }

        public abstract void Confirm(OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Target, int Natural);
    }

    public abstract class CombatPushRule
    {
        // False when the Stride of the pushing creature after the one it pushed doesn't trigger reactions.
        public readonly bool FollowTriggersReactions;

        protected CombatPushRule()
            : this(true)
        {
        }

        protected CombatPushRule(bool FollowTriggersReactions)
        {
            this.FollowTriggersReactions = FollowTriggersReactions;
        }

        public abstract void ApplyPushResult(Skirmish Fight, CombatPushResult Result);
    }
}
