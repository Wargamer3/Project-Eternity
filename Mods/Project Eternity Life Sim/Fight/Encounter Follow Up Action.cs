using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action used at once on a creature as part of another one, without spending anything. A creature that fell meanwhile is left alone, but for an action around it.
    public sealed class EncounterFollowUpAction : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly CastableSpell FollowUpAction;
        private readonly PlayerCharacter Creature;
        private EncounterSpellCast ActionCast;
        private bool IsUsed;
        // The action still takes place around a creature that fell, as a blast that leaves that creature alone.
        private readonly bool ReachesFallen;

        public EncounterFollowUpAction(Skirmish Fight, CastableSpell FollowUpAction, PlayerCharacter Creature, bool ReachesFallen)
            : this(Fight, FollowUpAction, Creature)
        {
            this.ReachesFallen = ReachesFallen;
        }

        public EncounterFollowUpAction(Skirmish Fight, CastableSpell FollowUpAction, PlayerCharacter Creature)
        {
            this.Fight = Fight;
            this.FollowUpAction = FollowUpAction;
            this.Creature = Creature;
        }

        public override void PlayStages()
        {
            if (!IsUsed)
            {
                IsUsed = true;
                if (ReachesFallen || Creature.CurrentHP > 0)
                {
                    ActionCast = FollowUpAction.Cast(Fight, Creature, 0, RandomHelper.Next(20) + 1);
                }
            }

            IsComplete = ActionCast == null || ActionCast.IsComplete;
        }
    }
}
