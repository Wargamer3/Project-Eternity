namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BattleDisplacementAnimationHelper
    {
        public static void QueueCreatureDisplacementAnimation(SorcererStreetBattleContext Context, BattleCreatureInfo DisplacedCreature, string LeftAnimationPath, string RightAnimationPath)
        {
            string AnimationPath = LeftAnimationPath;
            if (DisplacedCreature == Context.DefenderCreature)
            {
                AnimationPath = RightAnimationPath;
            }

            Context.AbilityPlayback.QueueAnimation(new CreatureDisplacementAnimation(DisplacedCreature, AnimationPath));
        }
    }
}
