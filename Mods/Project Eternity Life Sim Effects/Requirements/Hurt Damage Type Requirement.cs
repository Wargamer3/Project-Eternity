using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments about a hurt, valid when a part of its damage is of one of the types, as fire.
    public sealed class HurtDamageTypeRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "Fire";

        public HurtDamageTypeRequirement()
            : this(null)
        {
        }

        public HurtDamageTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Hurt Damage Type", Params)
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
            foreach (string ListedType in _DamageTypes.Split(','))
            {
                int TypeDamage;
                if (Params.SpellCastContext.Trigger.Hurt.DicDamageByType.TryGetValue(ListedType.Trim(), out TypeDamage) && TypeDamage > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            HurtDamageTypeRequirement NewRequirement = new HurtDamageTypeRequirement(Params);
            NewRequirement._DamageTypes = _DamageTypes;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            HurtDamageTypeRequirement CopyRequirement = (HurtDamageTypeRequirement)Copy;
            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage types, separated by commas.")]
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
