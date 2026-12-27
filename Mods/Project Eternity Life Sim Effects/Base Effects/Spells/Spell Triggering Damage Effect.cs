using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell deals a part of the damage its user took from the effect that triggered the reaction spell, as pain reflected on its tormentor: the damage taken
    // divided, of the type given. Added at the Spell Cast moment of a reaction spell.
    public sealed class SpellTriggeringDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Triggering Damage";

        private string _DamageType = "Mental";
        private int _Divisor = 2;

        public SpellTriggeringDamageEffect()
            : base(Name, false)
        {
        }

        public SpellTriggeringDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _Divisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_Divisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.Trigger != null)
            {
                DamagePacket ReflectedDamage = new DamagePacket();
                int TriggeringDamage = Params.DamageContext.DamageTaken;
                // A hurt that isn't taken yet, as one that would bring the creature to 0 Hit Points.
                if (SpellCastContext.Trigger.Hurt != null)
                {
                    TriggeringDamage = SpellCastContext.Trigger.Hurt.Damage;
                }

                ReflectedDamage.Flat = TriggeringDamage / _Divisor;
                ReflectedDamage.Type = _DamageType;
                ReflectedDamage.Basic = true;
                SpellCastContext.ListDamage.Add(ReflectedDamage);
            }

            return "Triggering damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTriggeringDamageEffect NewEffect = new SpellTriggeringDamageEffect(Params);

            NewEffect._DamageType = _DamageType;
            NewEffect._Divisor = _Divisor;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTriggeringDamageEffect CopyEffect = (SpellTriggeringDamageEffect)Copy;

            _DamageType = CopyEffect._DamageType;
            _Divisor = CopyEffect._Divisor;
        }

        #region Properties

        [Category("Damage")]
        [Description("The type of the damage the spell deals.")]
        [DefaultValue("Mental")]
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
        [Description("What the damage its user took is divided by: 2 for half.")]
        [DefaultValue(2)]
        public int Divisor
        {
            get
            {
                return _Divisor;
            }
            set
            {
                _Divisor = value;
            }
        }

        #endregion
    }
}
