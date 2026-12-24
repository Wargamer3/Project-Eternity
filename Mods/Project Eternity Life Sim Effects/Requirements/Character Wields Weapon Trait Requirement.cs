using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character holds a melee weapon with one of the traits, as one it can Trip with.
    public sealed class CharacterWieldsWeaponTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public CharacterWieldsWeaponTraitRequirement()
            : this(null)
        {
        }

        public CharacterWieldsWeaponTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Wields Weapon Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override bool CanActivatePassive()
        {
            foreach (Weapon HeldWeapon in Params.BattleContext.Self.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && HasOneTrait(HeldWeapon))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasOneTrait(Weapon HeldWeapon)
        {
            foreach (string TraitPath in _TraitPaths.Split('|'))
            {
                if (HeldWeapon.HasTraitAsset(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWieldsWeaponTraitRequirement NewRequirement = new CharacterWieldsWeaponTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWieldsWeaponTraitRequirement CopyRequirement = (CharacterWieldsWeaponTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Weapon")]
        [Description("The traits, relative to Life Sim/Traits, separated by |.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        #endregion
    }
}
