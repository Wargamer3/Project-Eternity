using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How open to the sky the listener stands: 1 outdoors, IndoorLevel under a roof, 0 in a dungeon. It eases between them, so walking
    // through a door muffles the rain and thunder over a moment instead of at once.
    public class ListenerShelter
    {
        public const float IndoorLevel = 0.3f;
        // How far above a place a floor or roof must stand to count as its ceiling, so the floor under the feet never does.
        public const float CeilingClearance = PracticeMath.UnitsPerMeter;
        const float FadeSeconds = 0.7f;

        bool IsUnderRoof;
        float Openness = 1f;

        public void Advance(Vector3 ListenerPosition, bool IsInDungeon, float Seconds)
        {
            IsUnderRoof = WeatherDraw.IsCoveredAbove(ListenerPosition.X, ListenerPosition.Z, ListenerPosition.Y + CeilingClearance);
            float TargetOpenness = 1f;
            if (IsUnderRoof)
            {
                TargetOpenness = IndoorLevel;
            }

            if (IsInDungeon)
            {
                TargetOpenness = 0f;
            }

            float Step = (1f - IndoorLevel) * Seconds / FadeSeconds;
            if (Openness < TargetOpenness)
            {
                Openness = Math.Min(TargetOpenness, Openness + Step);
            }
            else
            {
                Openness = Math.Max(TargetOpenness, Openness - Step);
            }
        }

        public bool IsSheltered()
        {
            return IsUnderRoof;
        }

        // The gain the weather keeps at the listener.
        public float GetOpenness()
        {
            return Openness;
        }

        public void Reset()
        {
            IsUnderRoof = false;
            Openness = 1f;
        }
    }
}
