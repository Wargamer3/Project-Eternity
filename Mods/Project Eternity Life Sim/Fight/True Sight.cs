using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A sight that shows a creature through the illusions that hide it. One counteract check against each illusion, made once the creature is close enough, tells whether it does.
    public sealed class TrueSight
    {
        private const string IllusionTrait = "Illusion";

        private readonly int RangeFeet;
        private readonly int CounteractRank;

        public TrueSight(int RangeFeet, int CounteractRank)
        {
            this.RangeFeet = RangeFeet;
            this.CounteractRank = CounteractRank;
        }

        // The combatants with such a sight check the illusions on the creatures close to them, each once.
        public static void CheckIllusions(Skirmish Fight)
        {
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer.Combat.TrueSight == null || Observer.CurrentHP <= 0)
                {
                    continue;
                }

                foreach (PlayerCharacter Creature in Fight.Bodies)
                {
                    if (Creature != Observer && Observer.Combat.TrueSight.Reaches(Observer, Creature))
                    {
                        Observer.Combat.TrueSight.CheckIllusionsOn(Observer, Creature, Fight);
                    }
                }

                Observer.Combat.TrueSight.CheckIllusionsAround(Observer, Fight);
            }
        }

        // The images, the walls and the scenes that a creature can disbelieve, and what lasts on the observer itself.
        private void CheckIllusionsAround(PlayerCharacter Observer, Skirmish Fight)
        {
            SpellDamageArea SeenArea = new SpellDamageArea(CombatFrame.FrameOf(Observer), Observer.Position, PracticeMath.ToUnits(RangeFeet));
            foreach (ActiveSpell Illusion in IllusionExamination.GetIllusions(Fight))
            {
                bool IsNear = Illusion.ListAffected.Contains(Observer) || IllusionExamination.IsIn(Illusion, SeenArea);
                if (!IsNear || Illusion.DicSeenThroughByObserver.ContainsKey(Observer) || !IllusionExamination.CanExamine(Fight, Observer, Illusion))
                {
                    continue;
                }

                bool IsSeenThrough = Counteracts(Observer, Illusion);
                Illusion.DicSeenThroughByObserver.Add(Observer, IsSeenThrough);
                if (IsSeenThrough)
                {
                    IllusionExamination.SeeThrough(Fight, Observer, Illusion);
                }
            }
        }

        private bool Counteracts(PlayerCharacter Observer, ActiveSpell Illusion)
        {
            StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, StealthRules.GetPerceptionModifier(Observer), 0, Illusion.DifficultyClass);
            return CounteractRules.Counteracts(Degree, CounteractRank, Illusion.CastRank);
        }

        private void CheckIllusionsOn(PlayerCharacter Observer, PlayerCharacter Creature, Skirmish Fight)
        {
            foreach (ActiveSpell Illusion in Creature.ActiveSpells.GetAffectingSpells())
            {
                if (Illusion.DicSeenThroughByObserver.ContainsKey(Observer) || !SaveEffect.HasTraitName(Illusion.CastSpell.ListTraitsRelativePath, IllusionTrait))
                {
                    continue;
                }

                bool IsSeenThrough = Counteracts(Observer, Illusion);
                Illusion.DicSeenThroughByObserver.Add(Observer, IsSeenThrough);
                if (IsSeenThrough)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Observer).AddText(" sees through ").AddAction(Illusion.CastSpell.Name).AddText(" on ")
                        .AddCombatant(Creature).AddText("."));
                }
            }
        }

        // True when the observer sees the creature as if the spell weren't on it.
        public static bool SeesThrough(PlayerCharacter Observer, PlayerCharacter Creature, ActiveSpell Illusion)
        {
            if (IllusionExamination.IsDisbelieved(Illusion, Observer))
            {
                return true;
            }

            if (Observer.Combat.TrueSight == null || !Observer.Combat.TrueSight.Reaches(Observer, Creature))
            {
                return false;
            }

            return Illusion.DicSeenThroughByObserver.TryGetValue(Observer, out bool IsSeenThrough) && IsSeenThrough;
        }

        // True when the observer sees through everything that makes the creature invisible.
        public static bool SeesThroughInvisibility(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            if (Observer.Combat.TrueSight == null)
            {
                return false;
            }

            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                if (!BattleCondition.Listed(HeldCondition.Flag, EncounterSight.InvisibleFlag))
                {
                    continue;
                }

                if (HeldCondition.SourceSpell == null || !SeesThrough(Observer, Creature, HeldCondition.SourceSpell))
                {
                    return false;
                }
            }

            foreach (ActiveSpell AffectingSpell in Creature.ActiveSpells.GetAffectingSpells())
            {
                if (AffectingSpell.InvisibleUntilMoveAction && !SeesThrough(Observer, Creature, AffectingSpell))
                {
                    return false;
                }
            }

            return true;
        }

        private bool Reaches(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return CombatFrame.Distance(Observer, Creature) <= PracticeMath.ToUnits(RangeFeet);
        }
    }
}
