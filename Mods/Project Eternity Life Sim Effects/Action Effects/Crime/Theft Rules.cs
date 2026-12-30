using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One Thievery check against the Perception DC of the victim, and compared to those of whoever looks on.
    public sealed class TheftRules
    {
        public const string ActionName = "Steal";
        private const string SkillName = "Thievery";
        private const int BaseDifficulty = 10;

        private readonly int PocketDifficulty;
        private readonly string CaughtLines;

        public TheftRules(int PocketDifficulty, string CaughtLines)
        {
            this.PocketDifficulty = PocketDifficulty;
            this.CaughtLines = CaughtLines;
        }

        // Returns whether the thief has it. Those who notice it can tell.
        public bool Steal(PlayerCharacter Thief, PlayerCharacter Victim)
        {
            int Bonus = Thief.Combat.GetSkillCheckModifier(SkillName);
            int Penalty = Math.Max(0, Thief.Combat.CircumstancePenalty(SkillName));
            int Natural = LifeSimCombatOperations.RollCheckNatural(Thief, CheckEvent.CheckKinds.Skill, SkillName, RandomHelper.Next(20) + 1);
            int Difficulty = Victim.Combat.GetPerceptionDC();
            if (!Thief.TheftTraining.PicksPockets)
            {
                Difficulty += PocketDifficulty;
            }

            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Thief, Victim, SkillName, Natural, Bonus, Penalty, Difficulty, ActionName);
            bool Succeeds = Degree >= StrikeDegree.Success;
            List<PlayerCharacter> ListObserver = GetThoseWhoNotice(Thief, Victim, Natural + Bonus - Penalty, Succeeds);
            if (!Succeeds)
            {
                SpokenLines.Say(Victim, CaughtLines);
                Victim.RelationshipWith(Thief).Mood = RelationshipMood.Angry;
            }

            if (!Succeeds || ListObserver.Count > 0)
            {
                Law.Commit(CrimeKinds.Theft, Thief, Victim, !Succeeds, ListObserver);
            }

            return Succeeds;
        }

        private static List<PlayerCharacter> GetThoseWhoNotice(PlayerCharacter Thief, PlayerCharacter Victim, int Total, bool Succeeds)
        {
            List<PlayerCharacter> ListObserver = WitnessSight.GetWitnesses(Thief, Victim);
            for (int O = ListObserver.Count - 1; O >= 0; O--)
            {
                int ObserverDifficulty = BaseDifficulty + StealthRules.GetPerceptionModifier(ListObserver[O]);
                if (Succeeds)
                {
                    ObserverDifficulty -= Thief.TheftTraining.ObserverPenalty;
                }

                if (Total >= ObserverDifficulty)
                {
                    ListObserver.RemoveAt(O);
                }
            }

            return ListObserver;
        }
    }
}
