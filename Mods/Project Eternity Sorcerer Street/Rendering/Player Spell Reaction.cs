using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PlayerSpellReaction
    {
        private readonly double Duration;
        public readonly int AnimationIndex;
        public double Seconds { get; private set; }
        public bool IsComplete => Seconds >= Duration;

        public PlayerSpellReaction(Animated3DModel PlayerModel, double SecondsSinceImpact)
        {
            AnimationIndex = -1;
            Duration = double.PositiveInfinity;
            Seconds = SecondsSinceImpact;
            if (PlayerModel != null)
            {
                for (int A = 0; A < PlayerModel.AnimationNames.Count; A++)
                {
                    if (PlayerModel.AnimationNames[A] == "SpellReaction")
                    {
                        AnimationIndex = A;
                        Duration = PlayerModel.AnimationDuration("SpellReaction");
                        return;
                    }
                }

                if (PlayerModel.ActiveAnimationName != null)
                {
                    Duration = PlayerModel.AnimationDuration(PlayerModel.ActiveAnimationName) - PlayerModel.AnimationSeconds;
                }
            }
        }

        public void Update(GameTime gameTime)
        {
            Seconds += gameTime.ElapsedGameTime.TotalSeconds;
        }
    }
}
