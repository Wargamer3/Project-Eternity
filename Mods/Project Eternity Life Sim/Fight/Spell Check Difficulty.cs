using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the DC of a check made for a patient comes from: a set DC, how close to death it is, or what it suffers from.
    public sealed class SpellCheckDifficulty
    {
        public enum Sources : byte { Fixed, RecoveryCheck, PersistentDamage, Affliction, Condition, PatientLevel, Defense, ConditionSkill }

        private readonly Sources Source;
        // The types of persistent damage or of affliction, or the conditions, separated by |.
        private readonly string Names;
        // The DC of a set one. Added to the DC of any other source.
        private readonly int DifficultyClass;
        // The skill of the creature a condition came from whose DC counts, as the Athletics of a Trip.
        private readonly string Skill;

        public SpellCheckDifficulty(Sources Source, string Names, int DifficultyClass, string Skill)
        {
            this.Skill = Skill;
            this.Source = Source;
            this.Names = Names;
            this.DifficultyClass = DifficultyClass;
        }

        // The DC is that of the defense the check has already, as the Will DC of a friend to calm.
        public bool IsOwnDefense()
        {
            return Source == Sources.Defense;
        }

        public int GetDC(PlayerCharacter Patient)
        {
            switch (Source)
            {
                case Sources.Fixed:
                    return DifficultyClass;

                case Sources.RecoveryCheck:
                    return FightRoll.GetRecoveryDifficulty(Patient) + DifficultyClass;

                case Sources.PersistentDamage:
                    return GetPersistentDamageDC(Patient) + DifficultyClass;

                case Sources.Affliction:
                    return GetAfflictionDC(Patient) + DifficultyClass;

                case Sources.Condition:
                    return GetConditionDC(Patient) + DifficultyClass;

                case Sources.ConditionSkill:
                    return GetConditionSkillDC(Patient) + DifficultyClass;

                default:
                    return CounteractRules.GetLevelDifficulty(Patient.Level) + DifficultyClass;
            }
        }

        // The DC of the level of the creature that dealt it.
        private int GetPersistentDamageDC(PlayerCharacter Patient)
        {
            DamagePacket WorstDamage = FightRoll.GetWorstPersistentDamage(Patient, Names);
            if (WorstDamage == null || WorstDamage.Source == null)
            {
                return CounteractRules.GetLevelDifficulty(Patient.Level);
            }

            return CounteractRules.GetLevelDifficulty(WorstDamage.Source.Level);
        }

        private int GetAfflictionDC(PlayerCharacter Patient)
        {
            List<ActiveAffliction> ListAffliction = Patient.Afflictions.GetAfflictions(Names);
            if (ListAffliction.Count == 0)
            {
                return CounteractRules.GetLevelDifficulty(Patient.Level);
            }

            return ListAffliction[0].DifficultyClass;
        }

        private int GetConditionSkillDC(PlayerCharacter Patient)
        {
            ActiveCondition HeldCondition = Patient.Combat.FindCondition(Names);
            if (HeldCondition == null || HeldCondition.OriginCreature == null)
            {
                return CounteractRules.GetLevelDifficulty(Patient.Level);
            }

            return 10 + HeldCondition.OriginCreature.Combat.GetSkillCheckModifier(Skill);
        }

        // The DC of the spell or the affliction that gave the condition, or of the level of the creature it came from.
        private int GetConditionDC(PlayerCharacter Patient)
        {
            foreach (string ConditionName in Names.Split('|'))
            {
                ActiveCondition HeldCondition = Patient.Combat.FindCondition(ConditionName);
                if (HeldCondition == null)
                {
                    continue;
                }

                if (HeldCondition.OriginSpell != null && HeldCondition.OriginSpell.DifficultyClass > 0)
                {
                    return HeldCondition.OriginSpell.DifficultyClass;
                }

                if (HeldCondition.SourceAffliction != null)
                {
                    return HeldCondition.SourceAffliction.DifficultyClass;
                }

                if (HeldCondition.OriginCreature != null)
                {
                    return CounteractRules.GetLevelDifficulty(HeldCondition.OriginCreature.Level);
                }
            }

            return CounteractRules.GetLevelDifficulty(Patient.Level);
        }
    }
}
