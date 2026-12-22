using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the attack that triggered the reaction is over, its attacker can Shove the creature it struck, even with its hands full, adding the attack's item bonus
    // over its own Athletics one, and a status bonus with a weapon that has the trait, as an ally's cry after a critical hit (AttackerGrantedShove). Added at the
    // moments of a targeted attack, as Targeted Attack Hit.
    public sealed class GrantsAttackerShoveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Grants Attacker Shove";

        private bool _UsesAttackItemBonus = true;
        private int _StatusBonus = 1;
        private string _StatusBonusWeaponTraitPath = "Pathfinder 2e/Traits/Trip [4203afbbaf]";

        public GrantsAttackerShoveEffect()
            : base(Name, false)
        {
        }

        public GrantsAttackerShoveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _UsesAttackItemBonus = BR.ReadBoolean();
            _StatusBonus = BR.ReadInt32();
            _StatusBonusWeaponTraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_UsesAttackItemBonus);
            BW.Write(_StatusBonus);
            BW.Write(_StatusBonusWeaponTraitPath);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.ThreatenedCreature != null;
        }

        protected override string DoExecuteEffect()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            int StatusBonus = 0;
            if (Trigger.StrikeWeapon != null && Trigger.StrikeWeapon.HasTraitAsset(_StatusBonusWeaponTraitPath))
            {
                StatusBonus = _StatusBonus;
            }

            int AttackItemBonus = 0;
            if (_UsesAttackItemBonus)
            {
                AttackItemBonus = Params.BattleContext.Roll.Potency;
            }

            Params.TargetedAttackContext.ReactionSequence = new AttackerGrantedShove(Params.BattleContext.Fight, Params.BattleContext.Opponent, Params.BattleContext.ThreatenedCreature,
                AttackItemBonus, StatusBonus);

            return "Grants attacker a Shove";
        }

        // The AI grants the Shove whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            GrantsAttackerShoveEffect NewEffect = new GrantsAttackerShoveEffect(Params);

            NewEffect._UsesAttackItemBonus = _UsesAttackItemBonus;
            NewEffect._StatusBonus = _StatusBonus;
            NewEffect._StatusBonusWeaponTraitPath = _StatusBonusWeaponTraitPath;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GrantsAttackerShoveEffect CopyEffect = (GrantsAttackerShoveEffect)Copy;

            _UsesAttackItemBonus = CopyEffect._UsesAttackItemBonus;
            _StatusBonus = CopyEffect._StatusBonus;
            _StatusBonusWeaponTraitPath = CopyEffect._StatusBonusWeaponTraitPath;
        }

        #region Properties

        [Category("Shove")]
        [Description("True when the attack's item bonus counts for the Athletics check, over the attacker's own.")]
        [DefaultValue(true)]
        public bool UsesAttackItemBonus
        {
            get
            {
                return _UsesAttackItemBonus;
            }
            set
            {
                _UsesAttackItemBonus = value;
            }
        }

        [Category("Shove")]
        [Description("The status bonus to the Athletics check with a weapon that has the trait.")]
        [DefaultValue(1)]
        public int StatusBonus
        {
            get
            {
                return _StatusBonus;
            }
            set
            {
                _StatusBonus = value;
            }
        }

        [Category("Shove")]
        [Description("The weapon trait that gives the status bonus, as Trip.")]
        [DefaultValue("Pathfinder 2e/Traits/Trip [4203afbbaf]")]
        public string StatusBonusWeaponTraitPath
        {
            get
            {
                return _StatusBonusWeaponTraitPath;
            }
            set
            {
                _StatusBonusWeaponTraitPath = value;
            }
        }

        #endregion
    }
}
