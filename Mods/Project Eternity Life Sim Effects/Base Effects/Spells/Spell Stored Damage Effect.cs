using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell deals the damage the spell that granted it keeps as a charge, as a bottled storm's discharge. Added at the Spell Cast moment of a granted spell.
    public sealed class SpellStoredDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Stored Damage";

        private string _DamageType = "Electricity";

        public SpellStoredDamageEffect()
            : base(Name, false)
        {
        }

        public SpellStoredDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell GivingSpell = SpellCastContext.GetGivingSpell();
            if (GivingSpell != null)
            {
                DamagePacket StoredDamage = new DamagePacket();
                StoredDamage.Flat = GivingSpell.StoredDamage;
                StoredDamage.Type = _DamageType;
                SpellCastContext.ListDamage.Add(StoredDamage);
            }

            return "Stored damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStoredDamageEffect NewEffect = new SpellStoredDamageEffect(Params);

            NewEffect._DamageType = _DamageType;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStoredDamageEffect CopyEffect = (SpellStoredDamageEffect)Copy;

            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage type of the charge.")]
        [DefaultValue("Electricity")]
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

        #endregion
    }
}
