using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when the spell deals damage of one of the types.
    public sealed class ShapedSpellDamageRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "All";

        public ShapedSpellDamageRequirement()
            : this(null)
        {
        }

        public ShapedSpellDamageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Damage", Params)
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
            foreach (DamagePacket SpellDamage in Params.SpellCastContext.ListDamage)
            {
                if (DamageTypeGroups.CoversAny(_DamageTypes, SpellDamage.Type))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellDamageRequirement NewRequirement = new ShapedSpellDamageRequirement(Params);
            NewRequirement._DamageTypes = _DamageTypes;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellDamageRequirement CopyRequirement = (ShapedSpellDamageRequirement)Copy;
            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Spell")]
        [Description("Damage types separated by |, such as Fire, Energy or All.")]
        [DefaultValue("All")]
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
