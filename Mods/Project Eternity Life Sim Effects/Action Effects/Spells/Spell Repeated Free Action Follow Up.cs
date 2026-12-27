using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell can use an action several times for free, each time on one of its foes.
    public sealed class SpellRepeatedFreeActionFollowUp : SpellFollowUp
    {
        private readonly string CapabilityPath;
        private readonly int Uses;

        public SpellRepeatedFreeActionFollowUp(string CapabilityPath, int Uses)
        {
            this.CapabilityPath = CapabilityPath;
            this.Uses = Uses;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            List<PlayerCharacter> ListFoe = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Fight.Relations.IsEnemy(SpellUser, Combatant))
                {
                    ListFoe.Add(Combatant);
                }
            }

            new RepeatedFreeAction(CapabilityPath, ListFoe, Uses).Open(SpellUser);
            if (!SpellUser.AI.AIControlled && ListFoe.Count > 0)
            {
                Fight.ReportLearned(SpellUser, new CombatLogLine().AddCombatant(SpellUser).AddText(" can use ").AddAction(Path.GetFileName(CapabilityPath)).AddText(" ").AddNumber(Uses)
                    .AddText(" times for free."));
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
