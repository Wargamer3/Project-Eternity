using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell User Casts Spell moment, valid when the spell its user casts deals initial damage of one of the types, as a fire spell.
    public sealed class CastingSpellDamageTypeRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "Fire";

        public CastingSpellDamageTypeRequirement()
            : this(null)
        {
        }

        public CastingSpellDamageTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Casting Spell Damage Type", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
        }

        public override bool CanActivatePassive()
        {
            foreach (DamagePacket CastDamage in Params.SpellCastContext.CastingSpellContext.ListDamage)
            {
                if (CastDamage.When != "Persistent" && DamageTypeGroups.CoversAny(_DamageTypes, CastDamage.Type))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CastingSpellDamageTypeRequirement NewRequirement = new CastingSpellDamageTypeRequirement(Params);

            NewRequirement._DamageTypes = _DamageTypes;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CastingSpellDamageTypeRequirement CopyRequirement = (CastingSpellDamageTypeRequirement)Copy;

            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage types, separated by |, such as Fire or Cold.")]
        [DefaultValue("Fire")]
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
