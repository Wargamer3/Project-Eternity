namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BattleDisplacementAnimationHelper
    {
        private const string DisplacementMessage = "Blown away";

        // Shows the displaced creature's card leaving the battle screen. Each side has its own animation file, so playback never mirrors it.
        public static void QueueCreatureDisplacementAnimation(SorcererStreetBattleContext Context, BattleCreatureInfo DisplacedCreature, string LeftAnimationPath, string RightAnimationPath)
        {
            string AnimationPath = LeftAnimationPath;
            if (DisplacedCreature == Context.DefenderCreature)
            {
                AnimationPath = RightAnimationPath;
            }

            if (string.IsNullOrEmpty(AnimationPath))
            {
                return;
            }

            Context.AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(DisplacedCreature, AnimationPath, DisplacedCreature.Creature, null, false, -1, true, DisplacementMessage));
        }
    }
}
