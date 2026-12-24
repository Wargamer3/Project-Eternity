using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fire of a map (FUNC_DATA "fire", FUNC_FIRE_DATA), a flame in its glow, or a flare (FUNC_DATA "flare"), the glow of a lamp alone.
    /// </summary>
    public class GridMapFire
    {
        private const float FullColor = 128f;

        /// <summary>
        /// The colour of a fire whose file gives none (mapFUNC_FIRE_DATA).
        /// </summary>
        private static readonly Vector3 DefaultColor = new Vector3(128f, 90f, 38f);

        public readonly string Name;

        /// <summary>
        /// Whether it is a flare: a glow without a flame.
        /// </summary>
        public readonly bool IsFlare;

        /// <summary>
        /// FUNC_FLAG: the hours it burns, always when they are the same.
        /// </summary>
        public readonly float StartHour;
        public readonly float EndHour;

        /// <summary>
        /// On the PS2's scale, 128 keeping the picture's own colours.
        /// </summary>
        public readonly Vector3 FireColor;
        public readonly bool HasGlow;
        public readonly bool HasShimmer;
        public readonly bool IsLightingCharacters;
        public bool IsShown;
        public Vector3 Position;
        public Vector3 Scale;

        public GridMapFire(string Name, bool IsFlare, bool IsShown, float StartHour, float EndHour, GridMapStatement Statement)
        {
            this.Name = Name;
            this.IsFlare = IsFlare;
            this.IsShown = IsShown;
            this.StartHour = StartHour;
            this.EndHour = EndHour;
            FireColor = new Vector3(Statement.GetNumber(0), Statement.GetNumber(1), Statement.GetNumber(2)) * FullColor;
            if (FireColor.X + FireColor.Y + FireColor.Z == 0f)
            {
                FireColor = DefaultColor;
            }

            HasGlow = Statement.GetInteger(3) != 0;
            HasShimmer = Statement.GetInteger(4) != 0;
            IsLightingCharacters = Statement.GetInteger(5) != 0;
            Position = Vector3.Zero;
            Scale = Vector3.One;
        }

        /// <summary>
        /// The fire of a part placed on the map, on its own from there on.
        /// </summary>
        public GridMapFire(GridMapFire Other)
        {
            Name = Other.Name;
            IsFlare = Other.IsFlare;
            IsShown = Other.IsShown;
            StartHour = Other.StartHour;
            EndHour = Other.EndHour;
            FireColor = Other.FireColor;
            HasGlow = Other.HasGlow;
            HasShimmer = Other.HasShimmer;
            IsLightingCharacters = Other.IsLightingCharacters;
            Position = Other.Position;
            Scale = Other.Scale;
        }

        public bool IsOn(float Hour)
        {
            return IsShown && GridMapPiece.IsInHours(Hour, StartHour, EndHour);
        }
    }
}
