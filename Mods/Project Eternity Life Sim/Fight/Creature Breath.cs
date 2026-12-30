using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The breath of a creature of a fight where there is no air, as under the water of a spell. It holds it for 5 rounds and 1 more for each point of its Constitution
    /// modifier. Each of its turns takes 1 round of air, or 2 when it attacked or cast a spell, a critical hit takes 1, and the words of a spell all of it. Without air it falls
    /// unconscious and suffocates: at the end of each of its turns, a Fortitude save against DC 20, 5 higher each time, keeps it from damage, 1d10 more each time, and it dies on a
    /// critical failure. It breathes again as soon as there is air.
    /// </summary>
    public sealed class CreatureBreath
    {
        public const string HoldingName = "Holding Breath";
        public const string SuffocatingName = "Suffocating";
        private const string UnconsciousName = "Unconscious";
        private const int LeastRounds = 5;
        private const int FirstDifficulty = 20;
        private const int DifficultyStep = 5;
        private const int DamageDieFaces = 10;

        private readonly PlayerCharacter Creature;
        private bool IsHolding;
        private int RoundsLeft;
        private bool IsSuffocating;
        private int SaveCount;

        public CreatureBreath(PlayerCharacter Creature)
        {
            this.Creature = Creature;
        }

        public bool IsHoldingBreath()
        {
            return IsHolding;
        }

        public bool Suffocates()
        {
            return IsSuffocating;
        }

        public int GetRoundsLeft()
        {
            return RoundsLeft;
        }

        // The creature has air where it is, or needs none.
        private bool HasAir(Skirmish Fight, List<SpellZone> ListZone)
        {
            foreach (SpellZone AirlessZone in ListZone)
            {
                if (AirlessZone.TakesAirFrom(Fight, Creature))
                {
                    return BreathingRules.NeedsNoAir(Creature);
                }
            }

            return true;
        }

        // Starts to hold its breath, or breathes again, as there is air or not.
        public void Follow(Skirmish Fight, List<SpellZone> ListZone)
        {
            if (Creature.Combat.Dead)
            {
                return;
            }

            if (HasAir(Fight, ListZone))
            {
                Breathe(Fight);
            }
            else if (!IsHolding && !IsSuffocating)
            {
                Hold(Fight, GetFullRounds());
            }
        }

        private int GetFullRounds()
        {
            return Math.Max(1, LeastRounds + Creature.CON) + Creature.ActiveSpells.GetAddedBreathRounds();
        }

        private void Hold(Skirmish Fight, int Rounds)
        {
            IsHolding = true;
            RoundsLeft = Rounds;
            ShowHeldBreath();
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" holds its breath: air for ").AddNumber(RoundsLeft).AddText(" rounds."));
        }

        // The condition shows how many rounds of air are left.
        private void ShowHeldBreath()
        {
            ActiveCondition HeldCondition = Creature.Combat.FindCondition(HoldingName);
            if (HeldCondition != null)
            {
                HeldCondition.Value = RoundsLeft;
                return;
            }

            Give(HoldingName, RoundsLeft);
        }

        private void Give(string ConditionName, int Value)
        {
            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = ConditionName;
            GivenCondition.Value = Value;
            GivenCondition.When = "Always";
            BattleCondition.Ensure(GivenCondition);
            Creature.Combat.TakeCondition(GivenCondition, Creature);
        }

        private void Breathe(Skirmish Fight)
        {
            if (!IsHolding && !IsSuffocating)
            {
                return;
            }

            bool WakesUp = IsSuffocating && Creature.CurrentHP > 0;
            IsHolding = false;
            IsSuffocating = false;
            SaveCount = 0;
            Creature.Combat.RemoveCondition(HoldingName);
            Creature.Combat.RemoveCondition(SuffocatingName);
            if (WakesUp)
            {
                Creature.Combat.RemoveCondition(UnconsciousName);
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" breathes again."));
        }

        // Takes rounds of air from a creature that holds its breath.
        public void Lose(Skirmish Fight, int Rounds)
        {
            if (!IsHolding || Rounds <= 0)
            {
                return;
            }

            RoundsLeft = Math.Max(0, RoundsLeft - Rounds);
            if (RoundsLeft > 0)
            {
                ShowHeldBreath();
                return;
            }

            Suffocate(Fight);
        }

        // Leaves the creature with this share of the air it has as it starts to hold its breath, none for one whose lungs are emptied.
        public void Steal(Skirmish Fight, int KeptPercent)
        {
            if (BreathingRules.NeedsNoAir(Creature) || IsSuffocating)
            {
                return;
            }

            if (!IsHolding)
            {
                Hold(Fight, GetFullRounds());
            }

            if (IsHolding)
            {
                Lose(Fight, RoundsLeft - RoundsLeft * KeptPercent / 100);
            }
        }

        private void Suffocate(Skirmish Fight)
        {
            IsHolding = false;
            IsSuffocating = true;
            Creature.Combat.RemoveCondition(HoldingName);
            Give(SuffocatingName, 1);
            Give(UnconsciousName, 1);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" runs out of air and starts to suffocate."));
        }

        // The words of a spell let all the air out, except the part a spell lets the creature keep.
        public void NoteCast(Skirmish Fight, Spell CastSpell)
        {
            if (IsHolding && !SaveEffect.HasTraitName(CastSpell.ListTraitsRelativePath, "Subtle"))
            {
                int SpokenRounds = Creature.ActiveSpells.GetSpokenBreathRounds();
                if (SpokenRounds == 0)
                {
                    SpokenRounds = RoundsLeft;
                }

                Lose(Fight, SpokenRounds);
            }
        }

        public void NoteCriticalHit(Skirmish Fight)
        {
            if (!Creature.ActiveSpells.KeepsBreathWhenHit())
            {
                Lose(Fight, 1);
            }
        }

        // The turn of the creature ends.
        public void EndTurn(Skirmish Fight)
        {
            if (IsHolding)
            {
                int SpentRounds = 1;
                if (Creature.Combat.Attacked || Creature.Combat.CastsThisTurn.HasAny(Fight))
                {
                    SpentRounds = 2;
                }

                Lose(Fight, SpentRounds);
            }
            else if (IsSuffocating && Creature.CurrentHP > 0)
            {
                AttemptSave(Fight);
            }
        }

        private void AttemptSave(Skirmish Fight)
        {
            int Difficulty = FirstDifficulty + DifficultyStep * SaveCount;
            SaveCount++;
            StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, Creature.Combat.GetSaveModifier("Fortitude", 0), 0, Difficulty);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" suffocates: ").AddDegree(Degree).AddText(" on its Fortitude save against DC ").AddNumber(Difficulty).AddText("."));
            if (Degree == StrikeDegree.CriticalFailure)
            {
                Fight.KillAtOnce(Creature);
                return;
            }

            if (Degree == StrikeDegree.Failure)
            {
                int Damage = 0;
                for (int D = 0; D < SaveCount; D++)
                {
                    Damage += RandomHelper.Next(DamageDieFaces) + 1;
                }

                FightRoll.Hurt(Creature, Damage, false, null);
                if (Creature.CurrentHP > 0 && Creature.Combat.FindCondition(UnconsciousName) == null)
                {
                    Give(UnconsciousName, 1);
                }

                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" takes ").AddNumber(Damage).AddText(" damage, ").AddNumber(Creature.CurrentHP).AddText(" HP left."));
            }
        }

        // The fight is over: nothing of it is left.
        public void End()
        {
            if (IsSuffocating && Creature.CurrentHP > 0)
            {
                Creature.Combat.RemoveCondition(UnconsciousName);
            }

            IsHolding = false;
            IsSuffocating = false;
            SaveCount = 0;
            Creature.Combat.RemoveCondition(HoldingName);
            Creature.Combat.RemoveCondition(SuffocatingName);
        }
    }
}
