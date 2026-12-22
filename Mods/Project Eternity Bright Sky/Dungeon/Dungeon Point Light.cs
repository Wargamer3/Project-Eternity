using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A point light a script gives a character (_SET_NPC_PLIGHT, CFakePointLight): while the character stands within its outer range it takes the
    /// fourth light of the scene, when that one is free, from the light's side, whole up to the inner range and fading to nothing at the outer.
    /// </summary>
    public class DungeonPointLight
    {
        public const int LightSlot = 3;

        public readonly Vector3 Position;
        public readonly float InnerRange;
        public readonly float OuterRange;
        public readonly Vector3 Color;

        public DungeonPointLight(Vector3 Position, float InnerRange, float OuterRange, Vector3 Color)
        {
            this.Position = Position;
            this.InnerRange = InnerRange;
            this.OuterRange = OuterRange;
            this.Color = Color;
        }

        /// <summary>
        /// CCharacter::Draw's level of the light at a place: 1 up to the inner range, 0 from the outer one.
        /// </summary>
        public float GetLevel(Vector3 CharacterPosition)
        {
            float Distance = Vector3.Distance(Position, CharacterPosition);
            if (Distance > OuterRange)
            {
                return 0f;
            }

            if (Distance <= InnerRange)
            {
                return 1f;
            }

            return 1f - (Distance - InnerRange) / (OuterRange - InnerRange);
        }
    }
}
