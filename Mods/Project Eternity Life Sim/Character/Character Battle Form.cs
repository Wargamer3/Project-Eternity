using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The battle form the creature has, from the polymorph spell that affects it: what its AC, Speeds, size, Strikes and skill become while the spell lasts,
    // and the actions the form prevents. The form's attacks are the only ones it can Strike with.
    public sealed class CharacterBattleForm
    {
        private readonly PlayerCharacter Character;
        private ActiveSpell FormSpell;
        private readonly List<Weapon> ListFormWeapon;
        private readonly Dictionary<Weapon, BattleFormAttack> DicAttackByWeapon;

        public CharacterBattleForm(PlayerCharacter Character)
        {
            this.Character = Character;
            ListFormWeapon = new List<Weapon>();
            DicAttackByWeapon = new Dictionary<Weapon, BattleFormAttack>();
        }

        public bool HasForm()
        {
            return FormSpell != null;
        }

        public ActiveSpell GetFormSpell()
        {
            return FormSpell;
        }

        // The creature takes the form of the spell. Its attacks use the form's attack modifier, or the creature's own for unarmed attacks of the form's attribute when it is higher,
        // and the form's damage bonus instead of the creature's.
        public void Start(ActiveSpell AffectingSpell)
        {
            FormSpell = AffectingSpell;
            BattleForm Form = AffectingSpell.Form;
            int AttackModifier = Form.AttackModifier;
            if (Character.Combat.UnarmedAttack != null)
            {
                AttackModifier = Math.Max(AttackModifier, PracticeMath.AttackBonus(Character, Character.Combat.UnarmedAttack, Character.GetAttributeModifier(Form.AttackAttribute)));
            }

            ListFormWeapon.Clear();
            DicAttackByWeapon.Clear();
            foreach (BattleFormAttack FormAttack in Form.ListAttack)
            {
                Weapon FormWeapon = CreateWeapon(Form, FormAttack, AttackModifier);
                ListFormWeapon.Add(FormWeapon);
                DicAttackByWeapon.Add(FormWeapon, FormAttack);
            }

            Character.Combat.RefreshSpeed();
        }

        public void End(ActiveSpell EndedSpell)
        {
            if (FormSpell != EndedSpell)
            {
                return;
            }

            FormSpell = null;
            ListFormWeapon.Clear();
            DicAttackByWeapon.Clear();
            Character.Combat.RefreshSpeed();
        }

        private static Weapon CreateWeapon(BattleForm Form, BattleFormAttack FormAttack, int AttackModifier)
        {
            DamageExpression Dice = PracticeMath.ParseDamage(FormAttack.DamageDice);
            int DiceCount = Dice.Count;
            if (Form.DoublesDamageDice)
            {
                DiceCount *= 2;
            }

            Weapon FormWeapon = new Weapon();
            FormWeapon.Name = FormAttack.Name;
            FormWeapon.Damage = DiceCount + "d" + Dice.Faces + "+" + (Dice.Bonus + Form.DamageBonus);
            FormWeapon.DamageType = FormAttack.DamageType;
            FormWeapon.GroupName = FormAttack.Name;
            FormWeapon.HandType = Weapon.HandTypes.OneHand;
            FormWeapon.WeaponCategory = Weapon.WeaponCategories.Unarmed;
            FormWeapon.WeaponType = Weapon.WeaponTypes.Melee;
            FormWeapon.FarRange = Math.Max(5, Math.Max(FormAttack.ReachFeet, Form.ReachFeet)) * PracticeMath.FeetToMeters;
            FormWeapon.NearRange = FormWeapon.FarRange;
            FormWeapon.HasPrintedAttackBonus = true;
            FormWeapon.PrintedAttackBonus = AttackModifier;
            FormWeapon.ListTraits = new List<Trait>();
            FormWeapon.ListTraitsRelativePath.AddRange(FormAttack.ListTraitPath);
            return FormWeapon;
        }

        // The damage the attack adds to a Strike made with it, such as persistent poison, magical and with its dice doubled when the form doubles them.
        public void AddAttackDamage(Weapon Attack, List<DamagePacket> ListPacket)
        {
            BattleFormAttack FormAttack;
            if (!DicAttackByWeapon.TryGetValue(Attack, out FormAttack))
            {
                return;
            }

            foreach (DamagePacket ExtraDamage in FormAttack.ListExtraDamage)
            {
                DamagePacket AddedDamage = new DamagePacket();
                AddedDamage.Count = ExtraDamage.Count;
                if (FormSpell.Form.DoublesDamageDice)
                {
                    AddedDamage.Count *= 2;
                }

                AddedDamage.Faces = ExtraDamage.Faces;
                AddedDamage.Flat = ExtraDamage.Flat;
                AddedDamage.Type = ExtraDamage.Type;
                AddedDamage.When = ExtraDamage.When;
                AddedDamage.IsMagical = true;
                ListPacket.Add(AddedDamage);
            }
        }

        public List<Weapon> GetWeapons()
        {
            return ListFormWeapon;
        }

        public bool IsFormWeapon(Weapon Attack)
        {
            return ListFormWeapon.Contains(Attack);
        }

        public bool SetsArmorClass()
        {
            return FormSpell != null && FormSpell.Form.SetsArmorClass;
        }

        public int GetArmorClass()
        {
            return FormSpell.Form.ArmorClassBase + Character.Level;
        }

        public int GetLandSpeedFeet()
        {
            return FormSpell.Form.LandSpeedFeet;
        }

        // 0 without a form or for a form that does not fly.
        public int GetFlySpeedFeet()
        {
            if (FormSpell == null)
            {
                return 0;
            }

            return FormSpell.Form.FlySpeedFeet;
        }

        public bool HasSize()
        {
            return FormSpell != null && FormSpell.Form.HasSize;
        }

        public CharacterAncestry.CharacterSizes GetSize()
        {
            return FormSpell.Form.Size;
        }

        // The modifier of the skill: the form's, unless the creature's own is higher.
        public int GetSkillModifier(string SkillProficiency, int OwnModifier)
        {
            if (FormSpell == null)
            {
                return OwnModifier;
            }

            foreach (BattleFormSkill FormSkill in FormSpell.Form.ListSkill)
            {
                if (FormSkill.SkillName == SkillProficiency && FormSkill.KeepsHigherModifier)
                {
                    return Math.Max(OwnModifier, FormSkill.Modifier);
                }

                if (FormSkill.SkillName == SkillProficiency)
                {
                    return FormSkill.Modifier;
                }
            }

            if (FormSpell.Form.SkillProficiency != SkillProficiency)
            {
                return OwnModifier;
            }

            return Math.Max(OwnModifier, FormSpell.Form.SkillModifier);
        }

        public bool PreventsSpellcasting()
        {
            return FormSpell != null && !FormSpell.Form.AllowsSpellcasting;
        }

        public bool PreventsCapability(CharacterCapability Capability)
        {
            if (FormSpell == null)
            {
                return false;
            }

            foreach (string BlockedTraitPath in FormSpell.Form.ListBlockedTraitPath)
            {
                if (Capability.ListTraitsRelativePath.Contains(BlockedTraitPath))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
