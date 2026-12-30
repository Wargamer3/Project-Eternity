using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The battle form that gives a character the statistics of its companion.
    public static class CompanionForm
    {
        private static readonly string[] ArrayCopiedSkill = new string[] { "Acrobatics", "Athletics", "Stealth" };

        // KeepsBest: the character keeps its own statistic when it is higher.
        public static void Take(ActiveSpell FormSpell, PlayerCharacter Companion, bool KeepsBest)
        {
            PlayerCharacter Character = FormSpell.SpellUser;
            BattleForm Form = new BattleForm();
            Form.ArmorClassBase = Companion.Combat.GetArmorClass() - Character.Level;
            Form.LandSpeedFeet = Companion.Combat.GetSpeedFeet();
            Form.HasSize = true;
            Form.Size = Companion.CreatureSize.GetSize();
            Form.AttackAttribute = PlayerCharacter.CharacterStats.STR;
            foreach (NaturalAttack OwnedAttack in Companion.ListNaturalAttack)
            {
                AddAttack(Form, Companion, OwnedAttack.GetWeapon());
            }

            foreach (string SkillName in ArrayCopiedSkill)
            {
                Form.ListSkill.Add(new BattleFormSkill(SkillName, Companion.Combat.GetSkillCheckModifier(SkillName), KeepsBest));
            }

            if (KeepsBest)
            {
                Form.ArmorClassBase = Math.Max(Form.ArmorClassBase, Character.Combat.GetArmorClass() - Character.Level);
                Form.LandSpeedFeet = Math.Max(Form.LandSpeedFeet, Character.Combat.GetSpeedFeet());
                Weapon OwnAttack = Character.Combat.CurrentWeapon();
                StrikeRoll OwnRoll = PracticeMath.Prepare(Character, OwnAttack, 0, 0, false, 0f);
                Form.AttackModifier = Math.Max(Form.AttackModifier, PracticeMath.AttackBonus(Character, OwnAttack, OwnRoll.AttackAbility));
                Form.DamageBonus = Math.Max(Form.DamageBonus, OwnRoll.DamageAbility);
            }

            FormSpell.Form = Form;
            AddDifference(FormSpell, "Fortitude", Companion.Combat.Fortitude - Character.Combat.Fortitude, KeepsBest);
            AddDifference(FormSpell, "Reflex", Companion.Combat.Reflex - Character.Combat.Reflex, KeepsBest);
            AddDifference(FormSpell, "Will", Companion.Combat.Will - Character.Combat.Will, KeepsBest);
        }

        private static void AddAttack(BattleForm Form, PlayerCharacter Companion, Weapon Attack)
        {
            StrikeRoll Roll = PracticeMath.Prepare(Companion, Attack, 0, 0, false, 0f);
            Form.AttackModifier = Math.Max(Form.AttackModifier, PracticeMath.AttackBonus(Companion, Attack, Roll.AttackAbility));
            Form.DamageBonus = Math.Max(Form.DamageBonus, Roll.DamageAbility);
            Attack.EnsureTraits();
            SpellUnarmedAttack FormAttack = new SpellUnarmedAttack(Attack.Name, Roll.DiceCount + "d" + Roll.DiceFaces, Attack.DamageType, Attack.WeaponGroup, new List<string>(Attack.ListTraitsRelativePath),
                Convert.ToInt32(Attack.FarRange / PracticeMath.FeetToMeters));
            FormAttack.TechniqueName = Attack.GetTechnique().Name;
            Form.ListAttack.Add(FormAttack);
        }

        private static void AddDifference(ActiveSpell FormSpell, string RollName, int Difference, bool KeepsBest)
        {
            if (Difference == 0 || (KeepsBest && Difference < 0))
            {
                return;
            }

            // A bonus adds to those of any other kind, and a penalty too.
            string Kind = "Item";
            if (Difference < 0)
            {
                Kind = "Untyped";
            }

            FormSpell.ListModifier.Add(new ActiveSpellModifier(Kind, Difference, RollName));
        }
    }
}
