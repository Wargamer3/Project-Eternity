using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An effect that stays on a body as it moves: at one of its bones, and as big as the body asks for.
    public sealed class BodyBurst
    {
        // The effects are made for a chest this high over the feet, which puts the ground that far under them.
        public const float ChestUnits = 40f;
        public const string ChestBoneName = "Spine2";
        private const float SmallestScale = .55f;
        private const float LargestScale = 4f;

        private readonly PlayerCharacter Body;
        private readonly string BoneName;
        public readonly WorldBurst Shown;

        // SizeShare: 1 for an effect at the size of the body.
        public BodyBurst(string AnimationName, PlayerCharacter Body, string BoneName, float SizeShare)
        {
            this.Body = Body;
            this.BoneName = BoneName;
            Shown = new WorldBurst(AnimationName, Body.Animation.GetAbsoluteBonePosition(BoneName), Matrix.CreateScale(GetScale(Body) * SizeShare));
            WorldBursts.Add(Shown);
        }

        public void Follow()
        {
            Shown.MoveTo(Body.Animation.GetAbsoluteBonePosition(BoneName), Shown.Turn);
        }

        private static float GetScale(PlayerCharacter Body)
        {
            float ChestHeight = Body.Animation.GetAbsoluteBonePosition(ChestBoneName).Y - Body.Animation.GetAbsoluteFeet().Y;
            return Math.Min(LargestScale, Math.Max(SmallestScale, ChestHeight / ChestUnits));
        }
    }
}
