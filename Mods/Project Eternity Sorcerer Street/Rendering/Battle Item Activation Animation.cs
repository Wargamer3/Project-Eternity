namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Queues the animation that shows an item about to apply its effect, on the side of the creature holding it.</summary>
    public static class BattleItemActivationAnimation
    {
        private const string InvaderAnimationPath = "Sorcerer Street/Item Activation Left Ability";
        private const string DefenderAnimationPath = "Sorcerer Street/Item Activation Right Ability";

        public static void QueueItemActivation(SorcererStreetBattleContext Context, BattleCreatureInfo ItemHolder, Card ActivatedItem)
        {
            string AnimationPath = InvaderAnimationPath;
            if (ItemHolder == Context.DefenderCreature)
            {
                AnimationPath = DefenderAnimationPath;
            }

            Context.AbilityPlayback.QueueSideOrientedAnimation(ItemHolder, AnimationPath, ActivatedItem);
        }
    }
}
