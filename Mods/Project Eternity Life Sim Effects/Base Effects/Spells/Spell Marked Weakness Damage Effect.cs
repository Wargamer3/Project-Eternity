using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell or action deals damage equal to the highest weakness of the creature, as an object it can't bear pressed against it. Runs at the Spell Cast moment.
    public sealed class SpellMarkedWeaknessDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Marked Weakness Damage";

        private string _DamageType = "Untyped";
        private string _When = "Always";

        public SpellMarkedWeaknessDamageEffect()
            : base(Name, false)
        {
        }

        public SpellMarkedWeaknessDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (Params.BattleContext.Opponent == null)
            {
                return "No target";
            }

            int Amount = Params.BattleContext.Opponent.Combat.GetHighestWeakness();
            if (Amount <= 0)
            {
                return "No weakness";
            }

            DamagePacket WeaknessDamage = new DamagePacket();
            WeaknessDamage.Flat = Amount;
            WeaknessDamage.Type = _DamageType;
            WeaknessDamage.When = _When;
            Params.SpellCastContext.ListDamage.Add(WeaknessDamage);
            return Amount + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMarkedWeaknessDamageEffect NewEffect = new SpellMarkedWeaknessDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMarkedWeaknessDamageEffect CopyEffect = (SpellMarkedWeaknessDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Damage")]
        [Description("The type of the damage.")]
        [DefaultValue("Untyped")]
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
        [Description("The results the damage is dealt on, such as Always or Hit.")]
        [DefaultValue("Always")]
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

        #endregion
    }
}
