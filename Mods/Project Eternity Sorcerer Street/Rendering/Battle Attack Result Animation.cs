using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Chooses the animations for the built-in results of one hit: critical hit, penetration and neutralization. The attacking card's own animation is chosen by the attack panel, and a reflection's defense is played once the damage is taken.</summary>
    public static class BattleAttackResultAnimation
    {
        public const string CriticalHitAnimationPath = "Sorcerer Street/Critical Hit Ability 3D";
        public const string DefenseAnimationPath = "Sorcerer Street/Defense Ability 3D";

        public static bool WasAttackDefended(BattleCreatureInfo Attacker)
        {
            return Attacker.AttackWasNeutralized || Attacker.DamageNeutralizedByOpponent > 0;
        }

        public static void AddResultAnimations(List<BattleAttackAnimation> ListAttackAnimation, BattleCreatureInfo Attacker, BattleCreatureInfo Defender,
            SorcererStreetBattleContext Context)
        {
            if (Attacker.DamageWasCritical)
            {
                ListAttackAnimation.Add(new BattleAttackAnimation(Attacker, CriticalHitAnimationPath));
            }

            if (Attacker.DamageWasPenetrating)
            {
                ListAttackAnimation.Add(new BattleAttackAnimation(Defender, GetPenetrationAnimationPath(Defender, Context)));
            }

            if (WasAttackDefended(Attacker))
            {
                ListAttackAnimation.Add(new BattleAttackAnimation(Defender, DefenseAnimationPath));
            }
        }

        public static string GetPenetrationAnimationPath(BattleCreatureInfo Defender, SorcererStreetBattleContext Context = null)
        {
            string LandType = null;
            if (Context != null && Context.BattleTerritory != null && Defender == Context.DefenderCreature)
            {
                LandType = Context.TerrainHolder.ListTerrainType[Context.BattleTerritory.TerrainTypeIndex];
            }

            switch (LandType)
            {
                case TerrainSorcererStreet.FireElement:
                    return "Sorcerer Street/Penetration 421 Ability 3D";

                case TerrainSorcererStreet.WaterElement:
                    return "Sorcerer Street/Penetration 420 Ability 3D";

                case TerrainSorcererStreet.EarthElement:
                    return "Sorcerer Street/Penetration 419 Ability 3D";

                case TerrainSorcererStreet.AirElement:
                    return "Sorcerer Street/Penetration 422 Ability 3D";

                case TerrainSorcererStreet.MultiElement:
                case TerrainSorcererStreet.MorphElement:
                    return "Sorcerer Street/Penetration 424 Ability 3D";

                default:
                    return "Sorcerer Street/Penetration 423 Ability 3D";
            }
        }
    }
}
