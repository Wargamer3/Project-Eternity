namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BattleItemAnimationHelper
    {
        // Shows the item on the previous holder's card. With a recipient, the item travels to the recipient's card.
        public static void QueueItemAnimation(SorcererStreetBattleContext Context, string AnimationPath, Card ShownItem, BattleCreatureInfo PreviousHolder, BattleCreatureInfo Recipient)
        {
            if (string.IsNullOrEmpty(AnimationPath))
            {
                return;
            }

            if (Context.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle || Context.InvaderCreature == null || Context.DefenderCreature == null)
            {
                return;
            }

            Context.AbilityPlayback.QueueBattleAnimation(PreviousHolder, AnimationPath, ShownItem, Recipient);
        }
    }
}
