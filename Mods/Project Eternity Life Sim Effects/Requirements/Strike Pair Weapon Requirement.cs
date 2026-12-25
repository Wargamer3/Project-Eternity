using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments after a pair of Strikes, valid when they were made with a ranged weapon that deals one of the types of damage.
    public sealed class StrikePairWeaponRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "Piercing";

        public StrikePairWeaponRequirement()
            : this(null)
        {
        }

        public StrikePairWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Pair Weapon", Params)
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
            Weapon PairWeapon = Params.StrikePairContext.Attack;
            return PairWeapon.WeaponType == Weapon.WeaponTypes.Range && DamageTypeGroups.CoversAny(_DamageTypes, PairWeapon.DamageType);
        }

        public override BaseSkillRequirement Copy()
        {
            StrikePairWeaponRequirement NewRequirement = new StrikePairWeaponRequirement(Params);
            NewRequirement._DamageTypes = _DamageTypes;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikePairWeaponRequirement CopyRequirement = (StrikePairWeaponRequirement)Copy;
            _DamageTypes = CopyRequirement._DamageTypes;
        }

        #region Properties

        [Category("Strike")]
        [Description("The types of damage of the weapon, separated by |, or All.")]
        [DefaultValue("Piercing")]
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
