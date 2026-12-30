using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last Strike added to the spell throws back what the attack that triggered the reaction shot or threw, with its damage and its range. Runs at the Spell Cast moment,
    // after that Strike is added.
    public sealed class SpellStrikeSnatchedProjectileEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Snatched Projectile";

        public SpellStrikeSnatchedProjectileEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeSnatchedProjectileEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            if (ListStrike.Count > 0 && Trigger != null && Trigger.StrikeWeapon != null)
            {
                ListStrike[ListStrike.Count - 1].ThrownObject = CreateProjectile(Trigger.StrikeWeapon);
            }

            return "Throws the projectile back";
        }

        // A simple weapon that is there for this Strike alone.
        private static Weapon CreateProjectile(Weapon SourceWeapon)
        {
            Weapon Projectile = new Weapon();
            Projectile.Name = "Projectile of " + SourceWeapon.Name;
            Projectile.Damage = SourceWeapon.Damage;
            Projectile.DamageType = SourceWeapon.DamageType;
            Projectile.WeaponGroup = SourceWeapon.WeaponGroup;
            Projectile.TechniqueName = WeaponTechnique.ThrownWeaponName;
            Projectile.HandType = Weapon.HandTypes.OneHand;
            Projectile.WeaponCategory = Weapon.WeaponCategories.Simple;
            Projectile.WeaponType = Weapon.WeaponTypes.Range;
            Projectile.FarRange = SourceWeapon.FarRange;
            Projectile.NearRange = SourceWeapon.NearRange;
            Projectile.ListTraits = new List<Trait>();
            return Projectile;
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeSnatchedProjectileEffect NewEffect = new SpellStrikeSnatchedProjectileEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
