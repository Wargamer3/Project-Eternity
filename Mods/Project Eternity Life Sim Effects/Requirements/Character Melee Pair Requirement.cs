using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character wields two melee weapons, one in each hand, and when one of them has the trait, if there is one.
    public sealed class CharacterMeleePairRequirement : LifeSimRequirement
    {
        private string _WeaponTraitPath = "";

        public CharacterMeleePairRequirement()
            : this(null)
        {
        }

        public CharacterMeleePairRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Melee Pair", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponTraitPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_WeaponTraitPath);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            return WeaponGrip.HoldsMeleePair(Self) && (_WeaponTraitPath.Length == 0 || HoldsWeaponWithTrait(Self));
        }

        private bool HoldsWeaponWithTrait(PlayerCharacter Holder)
        {
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.HasTraitAsset(_WeaponTraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterMeleePairRequirement NewRequirement = new CharacterMeleePairRequirement(Params);
            NewRequirement._WeaponTraitPath = _WeaponTraitPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterMeleePairRequirement CopyRequirement = (CharacterMeleePairRequirement)Copy;
            _WeaponTraitPath = CopyRequirement._WeaponTraitPath;
        }

        #region Properties

        [Category("Requirement")]
        [Description("Trait one of the two weapons must have, relative to Life Sim/Traits. Empty for any weapons.")]
        [DefaultValue("")]
        public string WeaponTraitPath
        {
            get
            {
                return _WeaponTraitPath;
            }
            set
            {
                _WeaponTraitPath = value;
            }
        }

        #endregion
    }
}
