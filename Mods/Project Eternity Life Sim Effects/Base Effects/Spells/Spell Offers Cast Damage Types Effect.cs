using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action offers as its options the types of damage of the spell its user just cast. Runs at the Spell Cast moment, for Life Sim Spell Damage without a type.
    public sealed class SpellOffersCastDamageTypesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Offers Cast Damage Types";

        private string _DamageTypes = "Energy";

        public SpellOffersCastDamageTypesEffect()
            : base(Name, false)
        {
        }

        public SpellOffersCastDamageTypesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CastRecord LastCast = Params.SpellCastContext.LastingSpell.SourceCastableSpell.Opening.LastCastRecord;
            if (LastCast == null)
            {
                return "No spell cast";
            }

            List<string> ListCastChoice = Params.SpellCastContext.ListCastChoice;
            foreach (string CastDamageType in LastCast.ListDamageType)
            {
                if (DamageTypeGroups.CoversAny(_DamageTypes, CastDamageType) && !ListCastChoice.Contains(CastDamageType))
                {
                    ListCastChoice.Add(CastDamageType);
                }
            }

            return "Offers the types of damage of the last spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellOffersCastDamageTypesEffect NewEffect = new SpellOffersCastDamageTypesEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellOffersCastDamageTypesEffect CopyEffect = (SpellOffersCastDamageTypesEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The types it can offer, or their groups such as Energy, separated by |.")]
        [DefaultValue("Energy")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        #endregion
    }
}
