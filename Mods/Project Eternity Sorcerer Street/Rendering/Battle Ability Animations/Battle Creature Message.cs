using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleCreatureMessage : BattleAbilityAnimation
    {
        public readonly string Message;

        public BattleCreatureMessage(BattleCreatureInfo MessageCreature, string Message)
            : base(MessageCreature)
        {
            this.Message = Message;
        }

        public override void Start(BattleAbilityPlayback Playback, ContentManager Content)
        {
            Playback.ShowMessage(AnimatedCreature, Message);
        }
    }
}
