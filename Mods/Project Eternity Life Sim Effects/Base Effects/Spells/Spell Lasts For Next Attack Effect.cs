using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's bonuses to attacks and the damage it adds to Strikes are for one attack only: the next one like the attack that triggered the reaction spell, as an
    // ally's next Strike with the weapon it reloaded, or the next one with the weapon the spell user holds. The spell ends once it is rolled.
    public sealed class SpellLastsForNextAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts For Next Attack";

        private bool _WithHeldWeapon = false;

        public SpellLastsForNextAttackEffect()
            : base(Name, false)
        {
        }

        public SpellLastsForNextAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WithHeldWeapon = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WithHeldWeapon);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            // The cast is checked before its trigger is known, as whether its user can cast it: the restriction comes with the trigger.
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            if (SpellCastContext.Trigger != null)
            {
                LastingSpell.AttackSource = SpellCastContext.Trigger.AttackSource;
            }
            else if (_WithHeldWeapon && LastingSpell.SpellUser.Combat.CurrentWeapon() != null)
            {
                Weapon HeldWeapon = LastingSpell.SpellUser.Combat.CurrentWeapon();
                LastingSpell.AttackSource = ReactionTrigger.GetAttackSource(HeldWeapon.Name, HeldWeapon.WeaponType == Weapon.WeaponTypes.Range);
            }

            return "Lasts for the next attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLastsForNextAttackEffect NewEffect = new SpellLastsForNextAttackEffect(Params);

            NewEffect._WithHeldWeapon = _WithHeldWeapon;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLastsForNextAttackEffect CopyEffect = (SpellLastsForNextAttackEffect)Copy;

            _WithHeldWeapon = CopyEffect._WithHeldWeapon;
        }

        #region Properties

        [Category("Attack")]
        [Description("True when the attack is the next one with the weapon the spell user holds, for a spell no attack triggers.")]
        [DefaultValue(false)]
        public bool WithHeldWeapon
        {
            get
            {
                return _WithHeldWeapon;
            }
            set
            {
                _WithHeldWeapon = value;
            }
        }

        #endregion
    }
}
