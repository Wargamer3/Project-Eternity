using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class ShrinePlayerEnchantment
    {
        public const string NextMoveLifetime = "Next Shrine Move";

        public static void StartTollMovement(Player MovingPlayer, int PlayerIndex)
        {
            if (MovingPlayer.Enchant == null)
            {
                return;
            }

            foreach (BaseSkillActivation Activation in MovingPlayer.Enchant.Skill.CurrentSkillLevel.ListActivation)
            {
                foreach (BaseEffect ActiveEffect in Activation.ListEffect)
                {
                    foreach (BaseEffectLifetime ActiveLifetime in ActiveEffect.Lifetime)
                    {
                        if (ActiveLifetime.LifetimeType == NextMoveLifetime)
                        {
                            ActiveLifetime.LifetimeType = SkillEffect.LifetimeTypeTurns + PlayerIndex;
                        }
                    }
                }
            }
        }

        public static bool IsImprisoned(Player Player)
        {
            return Player.GetCurrentAbilities(EffectActivationPhases.Enchant).Imprisoned;
        }

        public static Player ReleaseImprisonedPlayers(SorcererStreetMap Map, int Roll)
        {
            if ((Roll & 1) != 0)
            {
                return null;
            }

            foreach (Player Prisoner in Map.ListPlayer)
            {
                if (IsImprisoned(Prisoner))
                {
                    Prisoner.Enchant = null;
                    Prisoner.ClearAbilities();
                    return Prisoner;
                }
            }
            return null;
        }
    }
}
