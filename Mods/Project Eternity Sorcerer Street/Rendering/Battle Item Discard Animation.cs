namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Queues the animation that discards the item a combatant used. Defeated combatants discard theirs after the card deaths, the others before the result.</summary>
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

            Context.AbilityPlayback.QueueSideOrientedAnimation(ItemHolder, AnimationPath, ItemHolder.Item);
            ItemHolder.Item = null;
        }
    }
}
