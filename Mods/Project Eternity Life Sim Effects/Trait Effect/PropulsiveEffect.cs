using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PropulsiveEffect : TraitEffect
    {
        public PropulsiveEffect()
            : base("Propulsive")
        {
        }

        public override void AlterDamage(StrikeRoll Roll)
        {
            if (Roll == null || Roll.Who == null || Roll.Weapon == null)
            {
                return;
            }

            if (Roll.Weapon.WeaponType != Weapon.WeaponTypes.Range)
            {
                return;
            }

            int Strength = Roll.Who.STR - Roll.Who.Combat.StatusPenalty("STR");
            if (Strength < 0)
            {
                Roll.DamageAbility = Strength;
            }
            else
            {
                Roll.DamageAbility = Strength / 2;
            }
        }

        protected override void DoWrite(BinaryWriter BW)
        {
        }

        public override TraitEffect LoadCopy(BinaryReader BR)
        {
            return new PropulsiveEffect();
        }
    }
}
