using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What weakening a creature is worth to the AI, in average damage: what the creature would no longer deal, what its foes would deal it more and the Hit Points it loses, over
    // the two turns that follow. What each degree of a roll gives is added, then counted as often as the degree comes up (AddDegree), and GetWorth sums them up.
    public sealed class WeakenedCreatureAI
    {
        // A turn is about two Strikes, the second one less likely to hit for its multiple attack penalty (StrikeValueAI).
        private const int TurnPercent = 155;
        private const int ForeseenTurns = 2;
        // Damage a creature is kept from dealing is worth about half of what is dealt, which ends the fight sooner. Mirror fights between creatures, one side with such an
        // action and the other without, went best with this share.
        private const int HindrancePercent = 50;
        private const string ProneFlag = "Prone";
        // From this chance on, in percent, what weakens the creature is worth a little, for an action its user has no better use for.
        private const int LeastWeakeningChance = 30;

        // As much as standing up takes.
        private const int WalkBackPercent = 10;

        // A creature under control only for its first action.
        private const int FirstActionPercent = 35;
        private const int WholeTurnPercent = 100;

        private readonly PlayerCharacter Creature;
        private readonly Weapon StrikeWeapon;
        private readonly int CreatureDamage;
        private readonly int FoeDamage;
        private readonly int ExpectedTurns;
        // True when it has a friend its foes could have it strike.
        private readonly bool HasFriend;
        private readonly HinderedTurnAI[] ArrayTurn;
        private int LostHitPoints;
        // In hundredths of a point of damage, for each natural roll.
        private int WorthOfNaturals;
        private int WeakeningNaturals;

        // WeakeningCreature: the one that would weaken it. Its allies are taken to hit as hard as it does.
        public WeakenedCreatureAI(Skirmish Fight, PlayerCharacter WeakeningCreature, PlayerCharacter Creature)
            : this(Fight, GetAITurnDamage(WeakeningCreature), Creature)
        {
        }

        // WeakeningCreatureDamage: what the one that would weaken it deals in a turn (GetAITurnDamage), for one that weakens several creatures at once.
        public WeakenedCreatureAI(Skirmish Fight, int WeakeningCreatureDamage, PlayerCharacter Creature)
        {
            this.Creature = Creature;
            StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Creature);
            CreatureDamage = GetAITurnDamage(Creature);
            int FoeCount = 0;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Combatant, Creature))
                {
                    FoeCount++;
                }
                else if (Combatant.CurrentHP > 0 && Combatant != Creature && Fight.Relations.IsAlly(Creature, Combatant))
                {
                    HasFriend = true;
                }
            }

            FoeDamage = FoeCount * WeakeningCreatureDamage;
            // One its foes can bring down in a turn isn't expected to have a second one.
            ExpectedTurns = ForeseenTurns;
            if (Creature.CurrentHP <= FoeDamage)
            {
                ExpectedTurns = 1;
            }

            ArrayTurn = new HinderedTurnAI[ForeseenTurns];
            StartDegree();
        }

        // The average damage of the Strikes of a turn, when they hit.
        public static int GetAITurnDamage(PlayerCharacter Striker)
        {
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Striker);
            if (StrikeWeapon == null)
            {
                return 0;
            }

            return WeaponStrikeEstimate.GetAverageHitDamage(Striker, StrikeWeapon, 0) * TurnPercent / 100;
        }

        public void AddCondition(RollCondition GivenCondition)
        {
            BattleCondition.Ensure(GivenCondition);
            int ControlledPercent = GetControlledPercent(GivenCondition);
            for (int T = 0; T < ForeseenTurns; T++)
            {
                int TurnValue = GetValueOnTurn(GivenCondition, T);
                ArrayTurn[T].AddCondition(GivenCondition, TurnValue);
                if (TurnValue > 0 && ControlledPercent > 0)
                {
                    AddTurnForFoes(T, ControlledPercent);
                }
            }

            if (GivenCondition.Asset != null)
            {
                int HeldValue = 0;
                ActiveCondition HeldCondition = Creature.Combat.FindCondition(GivenCondition.Name);
                if (HeldCondition != null)
                {
                    HeldValue = HeldCondition.Value;
                }

                // The Hit Points a condition takes at once, as drained.
                LostHitPoints += GivenCondition.Asset.HitPointsLostPerLevel * Math.Max(0, Creature.Level) * Math.Max(0, GivenCondition.Value - HeldValue);
            }
        }

        // The creature serves its foes from now on.
        public void AddServitude()
        {
            for (int T = 0; T < ForeseenTurns; T++)
            {
                AddTurnForFoes(T, WholeTurnPercent);
            }
        }

        public void AddTurnForFoes(int TurnIndex, int TurnPercentage)
        {
            ArrayTurn[TurnIndex].AddLostShare(TurnPercentage);
            if (HasFriend && TurnIndex < ExpectedTurns)
            {
                LostHitPoints += CreatureDamage * TurnPercentage / WholeTurnPercent;
            }
        }

        public void AddLostShare(int LostPercent)
        {
            for (int T = 0; T < ForeseenTurns; T++)
            {
                ArrayTurn[T].AddLostShare(LostPercent);
            }
        }

        // The creature has to walk back to its foes on its next turn, as one that was pushed away.
        public void AddWalkBack()
        {
            ArrayTurn[0].AddLostShare(WalkBackPercent);
        }

        // A bonus counts for nothing.
        public void AddModifier(ActiveSpellModifier GivenModifier, int Turns)
        {
            for (int T = 0; T < Math.Min(Turns, ForeseenTurns); T++)
            {
                ArrayTurn[T].AddModifier(GivenModifier);
            }
        }

        public void AddLostHitPoints(int AddedHitPoints)
        {
            LostHitPoints += AddedHitPoints;
        }

        // Counts what was added since the last degree as often as the natural rolls out of 20 that give it, and starts the next degree.
        public void AddDegree(int Naturals)
        {
            bool IsWeakened = LostHitPoints > 0;
            int HindranceWorth = 0;
            for (int T = 0; T < ExpectedTurns; T++)
            {
                IsWeakened |= ArrayTurn[T].TakesSomething();
                HindranceWorth += ArrayTurn[T].GetLostPercent() * CreatureDamage + ArrayTurn[T].GetExposedPercent() * FoeDamage;
            }

            WorthOfNaturals += (HindranceWorth * HindrancePercent / 100 + LostHitPoints * 100) * Naturals;
            if (IsWeakened)
            {
                WeakeningNaturals += Naturals;
            }

            StartDegree();
        }

        public int GetWorth()
        {
            int Worth = WorthOfNaturals / (100 * AIDegreeOdds.NaturalCount);
            if (Worth == 0 && WeakeningNaturals * 100 / AIDegreeOdds.NaturalCount >= LeastWeakeningChance)
            {
                return 1;
            }

            return Worth;
        }

        private void StartDegree()
        {
            LostHitPoints = 0;
            for (int T = 0; T < ForeseenTurns; T++)
            {
                ArrayTurn[T] = new HinderedTurnAI(Creature, StrikeWeapon);
            }
        }

        // The share of a turn the condition leaves to the one that gives it. 0 for one that controls nothing, or a creature already under control.
        private int GetControlledPercent(RollCondition GivenCondition)
        {
            if (!BattleCondition.Listed(GivenCondition.Flag, ConditionRules.ControlledBySourceFlag) || Creature.Combat.FindCondition(GivenCondition.Name) != null)
            {
                return 0;
            }

            if (BattleCondition.Listed(GivenCondition.Flag, ConditionRules.EndsAfterOwnActionFlag))
            {
                return FirstActionPercent;
            }

            return WholeTurnPercent;
        }

        // The value the condition still has on the first or the second turn of the creature that follows.
        private static int GetValueOnTurn(RollCondition GivenCondition, int TurnIndex)
        {
            if (TurnIndex == 0)
            {
                return GivenCondition.Value;
            }

            // A creature knocked down stands up on its turn.
            bool LastsOneRound = (GivenCondition.Rounds == 1 && GivenCondition.RoundsDieFaces <= 1) || BattleCondition.Listed(GivenCondition.Flag, ProneFlag);
            switch (GivenCondition.Clock)
            {
                case "End":
                    return Math.Max(GivenCondition.Floor, GivenCondition.Value - 1);

                case "ActionRecovery":
                case "Source":
                case "Attack":
                case "Attacked":
                case ConditionRules.MoveClock:
                    return 0;

                default:
                    if (LastsOneRound)
                    {
                        return 0;
                    }

                    return GivenCondition.Value;
            }
        }
    }
}
