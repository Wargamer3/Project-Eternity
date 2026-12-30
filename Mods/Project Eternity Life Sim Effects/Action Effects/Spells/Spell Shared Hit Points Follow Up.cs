using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Temporary Hit Points for the user of a reaction to a spell of its own, by the rank of that spell, and as many divided among the allies the spell reached.
    public sealed class SpellSharedHitPointsFollowUp : SpellFollowUp
    {
        private readonly int HitPointsPerRank;
        private readonly int Rounds;

        public SpellSharedHitPointsFollowUp(int HitPointsPerRank, int Rounds)
        {
            this.HitPointsPerRank = HitPointsPerRank;
            this.Rounds = Rounds;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            TriggeringSpell OwnCast = SpellCastContext.Trigger.Spell;
            int Total = HitPointsPerRank * OwnCast.CastRank;
            Give(Fight, SpellUser, SpellUser, Total);
            List<PlayerCharacter> ListAlly = GetReachedAllies(Fight, OwnCast);
            for (int A = 0; A < ListAlly.Count; A++)
            {
                // The first ones get what can't be divided evenly.
                int Share = Total / ListAlly.Count;
                if (A < Total % ListAlly.Count)
                {
                    Share++;
                }

                Give(Fight, SpellUser, ListAlly[A], Share);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        private void Give(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Bearer, int Amount)
        {
            if (Amount <= Bearer.Combat.TempHP)
            {
                return;
            }

            SpellClock Clock = new SpellClock(SpellClock.ClockEnds.CreatureTurnEnd, Rounds, Bearer, SpellUser, Fight);
            Bearer.ActiveSpells.AddTimedHitPoints(new TimedHitPoints(Amount, null, Clock));
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Bearer).AddText(" gains ").AddNumber(Amount).AddText(" temporary Hit Points."));
        }

        // The allies of its user the spell reached as it took effect.
        public static List<PlayerCharacter> GetReachedAllies(Skirmish Fight, TriggeringSpell OwnCast)
        {
            List<PlayerCharacter> ListAlly = new List<PlayerCharacter>();
            foreach (PlayerCharacter ReachedCreature in OwnCast.ListReachedCreature)
            {
                if (ReachedCreature != OwnCast.SpellUser && ReachedCreature.CurrentHP > 0 && Fight.Relations.IsAllied(OwnCast.SpellUser, ReachedCreature))
                {
                    ListAlly.Add(ReachedCreature);
                }
            }

            return ListAlly;
        }
    }
}
