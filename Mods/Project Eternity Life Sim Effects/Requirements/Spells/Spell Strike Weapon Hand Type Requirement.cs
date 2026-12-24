using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell Cast moment, valid when the last Strike of the spell is made with a weapon held that way, as one in both hands.
    public sealed class SpellStrikeWeaponHandTypeRequirement : LifeSimRequirement
    {
        private Weapon.HandTypes _HandType = Weapon.HandTypes.TwoHands;

        public SpellStrikeWeaponHandTypeRequirement()
            : this(null)
        {
        }

        public SpellStrikeWeaponHandTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Strike Weapon Hand Type", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HandType = (Weapon.HandTypes)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_HandType);
        }

        public override bool CanActivatePassive()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count == 0)
            {
                return false;
            }

            PlayerCharacter SpellUser = Params.BattleContext.Self;
            Weapon StrikeAttack = ListStrike[ListStrike.Count - 1].GetAttack(SpellUser, Params.SpellCastContext.LastingSpell);
            if (StrikeAttack == null || !SpellUser.Combat.IsHoldingWeapon(StrikeAttack))
            {
                return false;
            }

            return (SpellUser.Combat.CountHandsOn(StrikeAttack) == 2) == (_HandType == Weapon.HandTypes.TwoHands);
        }

        public override BaseSkillRequirement Copy()
        {
            SpellStrikeWeaponHandTypeRequirement NewRequirement = new SpellStrikeWeaponHandTypeRequirement(Params);
            NewRequirement._HandType = _HandType;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellStrikeWeaponHandTypeRequirement CopyRequirement = (SpellStrikeWeaponHandTypeRequirement)Copy;
            _HandType = CopyRequirement._HandType;
        }

        #region Properties

        [Category("Weapon")]
        [Description("How the weapon of the Strike must be held.")]
        [DefaultValue(Weapon.HandTypes.TwoHands)]
        public Weapon.HandTypes HandType
        {
            get
            {
                return _HandType;
            }
            set
            {
                _HandType = value;
            }
        }

        #endregion
    }
}
