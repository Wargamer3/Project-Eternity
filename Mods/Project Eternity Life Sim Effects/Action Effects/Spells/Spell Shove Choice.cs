using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user chooses which creature the spell Shoves.
    public sealed class SpellShoveChoice : ChosenCreatureSequence
    {
        private readonly PlayerCharacter SpellUser;
        private readonly SpellShoveManeuver Shove;

        public SpellShoveChoice(Skirmish Fight, SpellTargetChoice Choice, SpellShoveManeuver Shove)
            : base(Fight, Choice)
        {
            SpellUser = Choice.Chooser;
            this.Shove = Shove;
        }

        protected override EncounterSequence CreateSequenceFor(PlayerCharacter ChosenCreature)
        {
            List<EncounterManeuver> ListManeuver = new List<EncounterManeuver>();
            ListManeuver.Add(Shove);
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(ChosenCreature);
            return new EncounterSpellManeuvers(SpellUser.Combat.CombatEncounter, SpellUser, ListManeuver, ListTarget, RandomHelper.Next(20) + 1, false, false, null);
        }
    }
}
