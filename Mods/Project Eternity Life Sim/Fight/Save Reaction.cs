using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What one reaction does to the saving throws against an effect, for the creatures it reaches, as the effects of the reaction filled it: bonuses to the roll,
    // the roll made twice keeping the better, the reactor's save modifier lent, levels added against incapacitation, a check whose result is used when better,
    // a change to the degree, the reactor taking the outcome in the creature's place or sharing it, a prediction of the result, and less damage from the effect.
    public sealed class SaveReaction
    {
        public enum DegreeChanges : byte { None, OneDegreeBetter, Extreme, BetterSuccess, BetterFailure, BetterCriticalFailure, StackingSuccess }

        public readonly string Name;
        public readonly PlayerCharacter Reactor;
        // The creatures the reaction reaches: the creature saving, and the ones an effect adds, as the reactor's allies the effect also targets.
        public readonly List<PlayerCharacter> ListCreature;
        public int StatusBonus;
        public int StatusPenalty;
        public int CircumstanceBonus;
        public int CircumstancePenalty;
        // A fortune effect: no other fortune applies to the save, and the save's reroll can't be one.
        public bool IsFortune;
        public bool RollsTwice;
        // The creatures use the reactor's modifier for the save when it is better than theirs, as a united defense.
        public bool LendsReactorModifier;
        // The creatures use the modifier of this ally instead, as one whose example they follow. Null for none.
        public PlayerCharacter Lender;
        // The creatures count as this many levels higher against an incapacitation effect.
        public int IncapacitationLevels;
        // A check the reactor rolled, as a Performance, whose degree against the save's DC the creatures use when it is better than their save's.
        // HasCheck says whether there is one.
        public bool HasCheck;
        public int CheckNatural;
        public int CheckModifier;
        // Extreme: a success becomes a critical success, and a failure a critical failure that nothing improves. BetterFailure: a failure becomes a success. BetterSuccess: only the success changes.
        // BetterCriticalFailure: a critical failure is only a failure. StackingSuccess: as BetterSuccess, and as BetterCriticalFailure too when something else improves the successes of the save.
        public DegreeChanges DegreeChange;
        // The reactor takes the outcome of the creature's save in its place, without its own defenses (TakesOutcome), or takes the same outcome as well (SharesOutcome).
        public bool TakesOutcome;
        public bool SharesOutcome;
        // A predicted result: the save gains PredictionAmount as a status bonus when success is predicted, or takes it as a status penalty otherwise. Once the result
        // is known, a right prediction gives the reactor that bonus to its saves for as long as PredictionSpell lasts, and a wrong one gives the creature that penalty.
        // PredictionSpell is null for a reaction that predicts nothing.
        public bool PredictsSuccess;
        public int PredictionAmount;
        public ActiveSpell PredictionSpell;
        // How much less damage of the effect the creatures take once their defenses applied, as a barrier of earth between them and its source.
        public int DamageReduction;

        public SaveReaction(string Name, PlayerCharacter Reactor)
        {
            this.Name = Name;
            this.Reactor = Reactor;
            ListCreature = new List<PlayerCharacter>();
        }

        public bool Reaches(PlayerCharacter Creature)
        {
            return ListCreature.Contains(Creature);
        }

        // The creature whose modifier the reaction lends. Null when it lends none.
        public PlayerCharacter GetLender()
        {
            if (LendsReactorModifier)
            {
                return Reactor;
            }

            return Lender;
        }
    }
}
