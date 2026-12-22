using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell User Casts Spell moment, the spell its user casts deals the damage this spell keeps (ActiveSpell.StoredDamage) as well, of the type given,
    // alongside its initial damage of the other types, as a wheel of thermal energy that adds cold to a fire spell. The added damage follows that damage's roll.
    public sealed class SpellAddsStoredDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Adds Stored Damage";

        private string _DamageType = "Cold";
        private string _AlongsideDamageTypes = "Fire";

        public SpellAddsStoredDamageEffect()
            : base(Name, false)
        {
        }

        public SpellAddsStoredDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _AlongsideDamageTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_AlongsideDamageTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            List<DamagePacket> ListCastDamage = SpellCastContext.CastingSpellContext.ListDamage;
            foreach (DamagePacket CastDamage in ListCastDamage)
            {
                if (CastDamage.When != "Persistent" && DamageTypeGroups.CoversAny(_AlongsideDamageTypes, CastDamage.Type))
                {
                    DamagePacket AddedDamage = new DamagePacket();
                    AddedDamage.Flat = SpellCastContext.LastingSpell.StoredDamage;
                    AddedDamage.Type = _DamageType;
                    AddedDamage.When = CastDamage.When;
                    AddedDamage.Basic = CastDamage.Basic;
                    ListCastDamage.Add(AddedDamage);
                    return "Adds stored damage";
                }
            }

            return "No damage to add to";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAddsStoredDamageEffect NewEffect = new SpellAddsStoredDamageEffect(Params);

            NewEffect._DamageType = _DamageType;
            NewEffect._AlongsideDamageTypes = _AlongsideDamageTypes;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAddsStoredDamageEffect CopyEffect = (SpellAddsStoredDamageEffect)Copy;

            _DamageType = CopyEffect._DamageType;
            _AlongsideDamageTypes = CopyEffect._AlongsideDamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The type of the damage added.")]
        [DefaultValue("Cold")]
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
        [Description("The types of the initial damage the added damage goes with, separated by |.")]
        [DefaultValue("Fire")]
        public string AlongsideDamageTypes
        {
            get
            {
                return _AlongsideDamageTypes;
            }
            set
            {
                _AlongsideDamageTypes = value;
            }
        }

        #endregion
    }
}
