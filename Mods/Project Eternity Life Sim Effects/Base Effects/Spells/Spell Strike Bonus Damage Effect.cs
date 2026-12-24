using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell deals what its user adds to the damage of a melee Strike, without the dice: its Strength modifier, its weapon specialization damage with unarmed attacks and
    // its named damage, as that of a rage. Runs at the Spell Cast moment.
    public sealed class SpellStrikeBonusDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Bonus Damage";

        private string _DamageType = "Bludgeoning";
        private string _DamageNames = "";
        private string _When = "Hit";
        private bool _Basic = true;

        public SpellStrikeBonusDamageEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeBonusDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _DamageNames = BR.ReadString();
            _When = BR.ReadString();
            _Basic = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_DamageNames);
            BW.Write(_When);
            BW.Write(_Basic);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            DamagePacket SpellDamage = new DamagePacket();
            SpellDamage.Flat = GetStrikeBonusDamage(SpellUser, SpellCastContext.Target);
            SpellDamage.Type = _DamageType;
            SpellDamage.When = _When;
            SpellDamage.Basic = _Basic;
            SpellCastContext.ListDamage.Add(SpellDamage);
            return SpellDamage.Flat + " " + _DamageType;
        }

        // Its user is taken as striking the target with its bare hands: only what adds to such a Strike is read, and nothing is rolled.
        private int GetStrikeBonusDamage(PlayerCharacter SpellUser, PlayerCharacter Target)
        {
            int BonusDamage = SpellUser.STR - SpellUser.Combat.StatusPenalty("STR");
            if (Target == null || SpellUser.Combat.CombatEncounter == null)
            {
                return Math.Max(0, BonusDamage);
            }

            SpellUnarmedAttack BareHands = new SpellUnarmedAttack("Bare Hands", "0", _DamageType, Weapon.WeaponGroups.Brawling, new List<string>(), 5);
            StrikeRoll Roll = PracticeMath.Prepare(SpellUser, BareHands.CreateWeapon(), 0, 0, false, 0f);
            Roll.Attacker = SpellUser;
            Skirmish Fight = SpellUser.Combat.CombatEncounter.Fight;
            LifeSimCombatOperations.PlayStrikeMoment(Fight, Target, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            LifeSimCombatOperations.PlayStrikeMoment(Fight, Target, Roll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            BonusDamage += Roll.WeaponSpecializationDamage;
            foreach (string DamageName in _DamageNames.Split('|'))
            {
                BonusDamage += Roll.GetNamedDamageAmount(DamageName);
            }

            return Math.Max(0, BonusDamage);
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeBonusDamageEffect NewEffect = new SpellStrikeBonusDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._DamageNames = _DamageNames;
            NewEffect._When = _When;
            NewEffect._Basic = _Basic;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeBonusDamageEffect CopyEffect = (SpellStrikeBonusDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _DamageNames = CopyEffect._DamageNames;
            _When = CopyEffect._When;
            _Basic = CopyEffect._Basic;
        }

        #region Properties

        [Category("Damage")]
        [Description("The type of the damage.")]
        [DefaultValue("Bludgeoning")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [Category("Damage")]
        [Description("The named damage that counts, separated by |, as Rage.")]
        [DefaultValue("")]
        public string DamageNames
        {
            get
            {
                return _DamageNames;
            }
            set
            {
                _DamageNames = value;
            }
        }

        [Category("Damage")]
        [Description("When the damage is dealt.")]
        [DefaultValue("Hit")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Damage")]
        [Description("The save against the spell is a basic save.")]
        [DefaultValue(true)]
        public bool Basic
        {
            get
            {
                return _Basic;
            }
            set
            {
                _Basic = value;
            }
        }

        #endregion
    }
}
