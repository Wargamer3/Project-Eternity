namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BattleItemDiscardAnimation
    {
        private const string InvaderAnimationPath = "Sorcerer Street/Item Discard Left Ability";
        private const string DefenderAnimationPath = "Sorcerer Street/Item Discard Right Ability";

        public static bool HasDefeatedItem(BattleCreatureInfo ItemHolder)
        {
            return ItemHolder.Item != null && BattleCardDeathAnimation.HasCardDeath(ItemHolder);
        }

        public static void QueueDefeatedItemDiscard(SorcererStreetBattleContext Context, BattleCreatureInfo ItemHolder)
        {
            if (HasDefeatedItem(ItemHolder))
            {
                QueueItemDiscard(Context, ItemHolder);
            }
        }

        public static void QueueItemDiscard(SorcererStreetBattleContext Context, BattleCreatureInfo ItemHolder)
        {
            if (ItemHolder.Item == null)
            {
                return;
            }

            string AnimationPath = InvaderAnimationPath;
            if (ItemHolder == Context.DefenderCreature)
            {
                AnimationPath = DefenderAnimationPath;
            }

            Context.AbilityPlayback.QueueAnimation(new SideOrientedAbilityAnimation(ItemHolder, AnimationPath, ItemHolder.Item));
            ItemHolder.Item = null;
        }
    }
}
