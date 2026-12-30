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
        private readonly Dictionary<Weapon, SpellUnarmedAttack> DicAttackByWeapon;

        public CharacterBattleForm(PlayerCharacter Character)
        {
            this.Character = Character;
            ListFormWeapon = new List<Weapon>();
            DicAttackByWeapon = new Dictionary<Weapon, SpellUnarmedAttack>();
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
            ListFormWeapon.Clear();
            DicAttackByWeapon.Clear();
            ListFormWeapon.AddRange(CreateWeapons(Form));
            for (int A = 0; A < Form.ListAttack.Count; A++)
            {
                DicAttackByWeapon.Add(ListFormWeapon[A], Form.ListAttack[A]);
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

        // The creature's own attack modifier for unarmed attacks of the form's attribute. That of the form for a creature without any.
        public int GetOwnAttackModifier(BattleForm Form)
        {
            if (Character.Combat.UnarmedAttack == null)
            {
                return Form.AttackModifier;
            }

            return PracticeMath.AttackBonus(Character, Character.Combat.UnarmedAttack, Character.GetAttributeModifier(Form.AttackAttribute));
        }

        // The attacks of a form as the creature would make them in it, in the order of the form.
        public List<Weapon> CreateWeapons(BattleForm Form)
        {
            int AttackModifier = Math.Max(Form.AttackModifier, GetOwnAttackModifier(Form));
            List<Weapon> ListWeapon = new List<Weapon>();
            foreach (SpellUnarmedAttack FormAttack in Form.ListAttack)
            {
                ListWeapon.Add(CreateWeapon(Form, FormAttack, AttackModifier));
            }

            return ListWeapon;
        }

        private static Weapon CreateWeapon(BattleForm Form, SpellUnarmedAttack FormAttack, int AttackModifier)
        {
            DamageExpression Dice = PracticeMath.ParseDamage(FormAttack.DamageDice);
            int DiceCount = Dice.Count;
            if (Form.DoublesDamageDice)
            {
                DiceCount *= 2;
            }

            Weapon FormWeapon = FormAttack.CreateWeapon();
            int DamageBonus = Form.DamageBonus;
            if (FormAttack.RangeFeet > 0)
            {
                DamageBonus = FormAttack.RangedDamageBonus;
            }
            else
            {
                FormWeapon.FarRange = Math.Max(FormWeapon.FarRange, Form.ReachFeet * PracticeMath.FeetToMeters);
                FormWeapon.NearRange = FormWeapon.FarRange;
            }

            FormWeapon.Damage = DiceCount + "d" + Dice.Faces + "+" + (Dice.Bonus + DamageBonus);
            FormWeapon.HasPrintedAttackBonus = true;
            FormWeapon.PrintedAttackBonus = AttackModifier;
            return FormWeapon;
        }

        // The damage one of the form's attacks adds to a Strike made with it, such as persistent poison, with its dice doubled when the form doubles them.
        public void AddAttackDamage(Weapon Attack, List<DamagePacket> ListPacket)
        {
            int DiceMultiplier = 1;
            if (FormSpell.Form.DoublesDamageDice)
            {
                DiceMultiplier = 2;
            }

            DicAttackByWeapon[Attack].AddExtraDamage(ListPacket, DiceMultiplier);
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

        public CharacterAncestry.CharacterSizes GetSizeOr(CharacterAncestry.CharacterSizes OwnSize)
        {
            if (HasSize())
            {
                return GetSize();
            }

            return OwnSize;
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
