using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bonuses a character has from its level alone, without any item. They add to the bonuses of its items. The highest one for a statistic counts.
    public sealed class AutomaticBonuses
    {
        public enum Statistics { AttackRolls, WeaponDice, ArmorClass, SavingThrows, Fortitude, Reflex, Will, Perception, SpellAttackRolls, SpellDC, ClassDC }
        public enum PermanentStatistics : byte { ArmorClass, SavingThrows, Perception, SpellAttackRolls, SpellDC, SpeedFeet, HitPoints, UntrainedSkills }

        public int AttackBonus;
        // How many damage dice its weapons and unarmed attacks have at least, 0 for those of the weapon.
        public int WeaponDiceCount;
        public int ArmorClassBonus;
        public int ClassDCBonus;
        // What it adds to the checks of the skills it isn't trained in.
        public int UntrainedSkillBonus;
        private readonly Dictionary<string, int> DicBonusByProficiencyPath;
        // Bonuses over the ones above, which all add up.
        private int PermanentArmorClassBonus;
        private int PermanentSpeedBonusFeet;
        // What it adds to the Hit Points of the ancestry.
        private int PermanentHitPointBonus;
        private int PermanentUntrainedSkillBonus;
        private readonly Dictionary<string, int> DicPermanentBonusByProficiencyPath;

        public AutomaticBonuses()
        {
            DicBonusByProficiencyPath = new Dictionary<string, int>(StringComparer.Ordinal);
            DicPermanentBonusByProficiencyPath = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        public void Clear()
        {
            AttackBonus = 0;
            WeaponDiceCount = 0;
            ArmorClassBonus = 0;
            ClassDCBonus = 0;
            UntrainedSkillBonus = 0;
            DicBonusByProficiencyPath.Clear();
            PermanentArmorClassBonus = 0;
            PermanentSpeedBonusFeet = 0;
            PermanentHitPointBonus = 0;
            PermanentUntrainedSkillBonus = 0;
            DicPermanentBonusByProficiencyPath.Clear();
        }

        public void Raise(Statistics Statistic, int Amount)
        {
            switch (Statistic)
            {
                case Statistics.AttackRolls:
                    AttackBonus = Math.Max(AttackBonus, Amount);
                    break;

                case Statistics.WeaponDice:
                    WeaponDiceCount = Math.Max(WeaponDiceCount, Amount);
                    break;

                case Statistics.ArmorClass:
                    ArmorClassBonus = Math.Max(ArmorClassBonus, Amount);
                    break;

                case Statistics.SavingThrows:
                    RaiseProficiency("Fortitude", Amount);
                    RaiseProficiency("Reflex", Amount);
                    RaiseProficiency("Will", Amount);
                    break;

                case Statistics.Fortitude:
                    RaiseProficiency("Fortitude", Amount);
                    break;

                case Statistics.Reflex:
                    RaiseProficiency("Reflex", Amount);
                    break;

                case Statistics.Will:
                    RaiseProficiency("Will", Amount);
                    break;

                case Statistics.Perception:
                    RaiseProficiency("Perception", Amount);
                    break;

                case Statistics.SpellAttackRolls:
                    RaiseProficiency("Spell Attack", Amount);
                    break;

                case Statistics.SpellDC:
                    RaiseProficiency("Spell DC", Amount);
                    break;

                case Statistics.ClassDC:
                    ClassDCBonus = Math.Max(ClassDCBonus, Amount);
                    break;
            }
        }

        public void RaiseProficiency(string ProficiencyPath, int Amount)
        {
            DicBonusByProficiencyPath.TryGetValue(ProficiencyPath, out int RaisedBonus);
            DicBonusByProficiencyPath[ProficiencyPath] = Math.Max(RaisedBonus, Amount);
        }

        // The bonus to the checks and DCs of a proficiency, such as a skill or a save.
        public int GetProficiencyBonus(string ProficiencyPath)
        {
            DicBonusByProficiencyPath.TryGetValue(ProficiencyPath, out int Bonus);
            DicPermanentBonusByProficiencyPath.TryGetValue(ProficiencyPath, out int PermanentBonus);
            return Bonus + PermanentBonus;
        }

        public int GetArmorClassBonus()
        {
            return ArmorClassBonus + PermanentArmorClassBonus;
        }

        public int GetSpeedBonusFeet()
        {
            return PermanentSpeedBonusFeet;
        }

        public int GetHitPointBonus()
        {
            return PermanentHitPointBonus;
        }

        // What it adds to the checks of the skills it isn't trained in.
        public int GetUntrainedSkillBonus()
        {
            return UntrainedSkillBonus + PermanentUntrainedSkillBonus;
        }

        // A bonus over all the others, as that of an iconic trait.
        public void Add(PermanentStatistics Statistic, int Amount)
        {
            switch (Statistic)
            {
                case PermanentStatistics.ArmorClass:
                    PermanentArmorClassBonus += Amount;
                    break;

                case PermanentStatistics.SavingThrows:
                    AddToProficiency("Fortitude", Amount);
                    AddToProficiency("Reflex", Amount);
                    AddToProficiency("Will", Amount);
                    break;

                case PermanentStatistics.Perception:
                    AddToProficiency("Perception", Amount);
                    break;

                case PermanentStatistics.SpellAttackRolls:
                    AddToProficiency("Spell Attack", Amount);
                    break;

                case PermanentStatistics.SpellDC:
                    AddToProficiency("Spell DC", Amount);
                    break;

                case PermanentStatistics.SpeedFeet:
                    PermanentSpeedBonusFeet += Amount;
                    break;

                case PermanentStatistics.HitPoints:
                    PermanentHitPointBonus += Amount;
                    break;

                case PermanentStatistics.UntrainedSkills:
                    PermanentUntrainedSkillBonus += Amount;
                    break;
            }
        }

        private void AddToProficiency(string ProficiencyPath, int Amount)
        {
            DicPermanentBonusByProficiencyPath.TryGetValue(ProficiencyPath, out int PermanentBonus);
            DicPermanentBonusByProficiencyPath[ProficiencyPath] = PermanentBonus + Amount;
        }

        public void CopyFrom(AutomaticBonuses Source)
        {
            AttackBonus = Source.AttackBonus;
            WeaponDiceCount = Source.WeaponDiceCount;
            ArmorClassBonus = Source.ArmorClassBonus;
            ClassDCBonus = Source.ClassDCBonus;
            UntrainedSkillBonus = Source.UntrainedSkillBonus;
            DicBonusByProficiencyPath.Clear();
            foreach (KeyValuePair<string, int> SourceBonus in Source.DicBonusByProficiencyPath)
            {
                DicBonusByProficiencyPath.Add(SourceBonus.Key, SourceBonus.Value);
            }

            PermanentArmorClassBonus = Source.PermanentArmorClassBonus;
            PermanentSpeedBonusFeet = Source.PermanentSpeedBonusFeet;
            PermanentHitPointBonus = Source.PermanentHitPointBonus;
            PermanentUntrainedSkillBonus = Source.PermanentUntrainedSkillBonus;
            DicPermanentBonusByProficiencyPath.Clear();
            foreach (KeyValuePair<string, int> SourcePermanentBonus in Source.DicPermanentBonusByProficiencyPath)
            {
                DicPermanentBonusByProficiencyPath.Add(SourcePermanentBonus.Key, SourcePermanentBonus.Value);
            }
        }
    }
}
