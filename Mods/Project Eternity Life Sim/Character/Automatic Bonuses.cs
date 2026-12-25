using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bonuses a character has from its level alone, without any item. They add to the bonuses of its items. The highest one for a statistic counts.
    public sealed class AutomaticBonuses
    {
        public enum Statistics { AttackRolls, WeaponDice, ArmorClass, SavingThrows, Fortitude, Reflex, Will, Perception, SpellAttackRolls, SpellDC, ClassDC }

        public int AttackBonus;
        // How many damage dice its weapons and unarmed attacks have at least, 0 for those of the weapon.
        public int WeaponDiceCount;
        public int ArmorClassBonus;
        public int ClassDCBonus;
        private readonly Dictionary<string, int> DicBonusByProficiencyPath;

        public AutomaticBonuses()
        {
            DicBonusByProficiencyPath = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        public void Clear()
        {
            AttackBonus = 0;
            WeaponDiceCount = 0;
            ArmorClassBonus = 0;
            ClassDCBonus = 0;
            DicBonusByProficiencyPath.Clear();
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
            DicBonusByProficiencyPath[ProficiencyPath] = Math.Max(GetProficiencyBonus(ProficiencyPath), Amount);
        }

        // The bonus to the checks and DCs of a proficiency, such as a skill or a save.
        public int GetProficiencyBonus(string ProficiencyPath)
        {
            DicBonusByProficiencyPath.TryGetValue(ProficiencyPath, out int Bonus);
            return Bonus;
        }

        public void CopyFrom(AutomaticBonuses Source)
        {
            AttackBonus = Source.AttackBonus;
            WeaponDiceCount = Source.WeaponDiceCount;
            ArmorClassBonus = Source.ArmorClassBonus;
            ClassDCBonus = Source.ClassDCBonus;
            DicBonusByProficiencyPath.Clear();
            foreach (KeyValuePair<string, int> SourceBonus in Source.DicBonusByProficiencyPath)
            {
                DicBonusByProficiencyPath.Add(SourceBonus.Key, SourceBonus.Value);
            }
        }
    }
}
