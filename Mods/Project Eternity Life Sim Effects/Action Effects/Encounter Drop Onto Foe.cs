using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature falls onto a foe: once it landed and took the damage of its fall, the foe attempts a Reflex save. It takes a quarter of that damage on a success, half of it
    // on a failure, which knocks it down, and all of it on a critical failure, which stuns it too. What lowers the damage of the fall for the creature doesn't for the foe.
    public sealed class EncounterDropOntoFoe : EncounterSequence
    {
        public enum Stages { Drop, WaitForLanding, WaitForSave }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter FallingCreature;
        private readonly PlayerCharacter Target;
        // In the air, over the place where the creature lands.
        private readonly Vector3 DropPlace;
        private Stages Stage;
        private int FallDamage;
        private DefensiveSave ReflexSave;

        public EncounterDropOntoFoe(Skirmish Fight, PlayerCharacter FallingCreature, PlayerCharacter Target, Vector3 DropPlace)
        {
            this.Fight = Fight;
            this.FallingCreature = FallingCreature;
            this.Target = Target;
            this.DropPlace = DropPlace;
            Stage = Stages.Drop;
        }

        public override void PlayStages()
        {
            OverworldEncounter Encounter = FallingCreature.Combat.CombatEncounter;
            if (Stage == Stages.Drop)
            {
                Encounter.DropCombatant(FallingCreature, DropPlace);
                Stage = Stages.WaitForLanding;
            }

            if (Stage == Stages.WaitForLanding)
            {
                if (FallingCreature.Combat.IsFalling || Encounter.HasOtherActiveSequence(this))
                {
                    return;
                }

                FallDamage = Convert.ToInt32(MathF.Floor((DropPlace.Z - FallingCreature.Position.Z) / PracticeMath.ToUnits(1f) * .5f));
                StartSave();
            }

            if (ReflexSave.HasResult())
            {
                ApplySave();
                IsComplete = true;
            }
        }

        private void StartSave()
        {
            CharacterCombat TargetCombat = Target.Combat;
            int StatusPenalty = Math.Max(TargetCombat.StatusPenalty("Reflex"), TargetCombat.StatusPenalty("Save"));
            int CircumstancePenalty = Math.Max(TargetCombat.CircumstancePenalty("Reflex"), TargetCombat.CircumstancePenalty("Save"));
            List<string> ListConditionName = new List<string>();
            ListConditionName.Add("Prone");
            ListConditionName.Add("Stunned");
            SaveEffect FallEffect = new SaveEffect(FallingCreature, "falling body", new List<string>(), ListConditionName, true, Target);
            FallEffect.ListDamageType.Add("Bludgeoning");
            ReflexSave = Fight.RollDefensiveSave(FallEffect, Target, "Reflex", RandomHelper.Next(20) + 1, TargetCombat.Reflex, StatusPenalty + CircumstancePenalty,
                ClassDifficulty.GetClassDC(FallingCreature), 0);
            Stage = Stages.WaitForSave;
        }

        private void ApplySave()
        {
            StrikeDegree Degree = ReflexSave.GetResult().Degree;
            int Damage = 0;
            switch (Degree)
            {
                case StrikeDegree.Success:
                    Damage = FallDamage / 4;
                    break;

                case StrikeDegree.Failure:
                    Damage = FallDamage / 2;
                    break;

                case StrikeDegree.CriticalFailure:
                    Damage = FallDamage;
                    break;
            }

            LifeSimCombatOperations.ApplyDamage(Target, "Bludgeoning", Damage);
            if (Degree == StrikeDegree.Failure || Degree == StrikeDegree.CriticalFailure)
            {
                Target.Combat.KnockProne(FallingCreature);
            }

            if (Degree == StrikeDegree.CriticalFailure)
            {
                RollCondition StunnedCondition = new RollCondition();
                StunnedCondition.Name = "Stunned";
                Target.Combat.TakeCondition(StunnedCondition, FallingCreature);
            }
        }
    }
}
