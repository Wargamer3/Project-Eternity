using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ScrollAttackEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Scroll Attack";

        private byte _ST;
        private bool _DealsDamage = true;

        public ScrollAttackEffect()
            : base(Name, false)
        {
        }

        public ScrollAttackEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ST = BR.ReadByte();
            _DealsDamage = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ST);
            BW.Write(_DealsDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CardAbilities Abilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.ScrollAttack = true;
            Abilities.ScrollValue = _ST;
            if (!_DealsDamage)
            {
                Abilities.AttackDamageDisabled = true;
            }

            return string.Empty;
        }

        protected override BaseEffect DoCopy()
        {
            ScrollAttackEffect NewEffect = new ScrollAttackEffect(Params);

            NewEffect._ST = _ST;
            NewEffect._DealsDamage = _DealsDamage;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ScrollAttackEffect NewEffect = (ScrollAttackEffect)Copy;

            _ST = NewEffect._ST;
            _DealsDamage = NewEffect._DealsDamage;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public byte ST
        {
            get
            {
                return _ST;
            }
            set
            {
                _ST = value;
            }
        }

        [Category("Effects")]
        [Description("False for a scroll that only carries its abilities, such as Death or Sleep: the attack deals no damage.")]
        [DefaultValue(true)]
        public bool DealsDamage
        {
            get
            {
                return _DealsDamage;
            }
            set
            {
                _DealsDamage = value;
            }
        }

        #endregion
    }
}
