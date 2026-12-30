using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What stands around the one who listens: the walls of a dungeon, which muffle what is behind them and give the rest back. In the open, nothing does.
    public sealed class SoundSurroundings
    {
        // Behind this much rock a sound is as muffled as it gets.
        private const float ThickWallUnits = 2.5f * PracticeMath.UnitsPerMeter;
        private const float DungeonEcho = .45f;

        // The dungeon the listener stands in, and where, its height last. Null outside.
        private DungeonPlace Place;
        private Vector3 ListenerPoint;
        // What the room around the listener is like. It stays what it was while the listener stands at an edge of the rock. Null outside.
        private DungeonTheme _Theme;
        // The dungeon floor under the open sky that the listener stands on. Null anywhere else.
        private DungeonPlace _OpenPlace;

        public DungeonTheme Theme { get { return _Theme; } }
        public DungeonPlace OpenPlace { get { return _OpenPlace; } }

        // ListenerPosition: in absolute space, X and Z on the ground.
        public void Look(Vector3 ListenerPosition)
        {
            Vector2 ListenerGround = new Vector2(ListenerPosition.X, ListenerPosition.Z);
            Place = WorldStream.DungeonPlaces.GetHallsAt(ListenerGround);
            _OpenPlace = null;
            ListenerPoint = GetPoint(ListenerPosition);
            if (Place == null)
            {
                _Theme = null;
                _OpenPlace = WorldStream.DungeonPlaces.GetPlaceAt(ListenerGround);
                return;
            }

            DungeonTheme RoomTheme = Place.GetThemeAt(ListenerPoint);
            if (RoomTheme != null)
            {
                _Theme = RoomTheme;
            }
        }

        // Nobody listens from the world.
        public void LookAway()
        {
            Place = null;
            _Theme = null;
            _OpenPlace = null;
        }

        public DungeonPlace GetDungeon()
        {
            return Place;
        }

        public Vector3 GetListenerPoint()
        {
            return ListenerPoint;
        }

        // From 0 in the same room to 1 behind a thick wall. A corner on the way takes a little.
        public float GetMuffling(Vector3 SoundPosition)
        {
            if (Place == null)
            {
                return 0f;
            }

            return Math.Min(1f, Place.GetRockBetween(ListenerPoint, GetPoint(SoundPosition)) / ThickWallUnits);
        }

        public float GetEcho()
        {
            if (Place == null)
            {
                return 0f;
            }

            return DungeonEcho;
        }

        private static Vector3 GetPoint(Vector3 Position)
        {
            return new Vector3(Position.X, Position.Z, Position.Y);
        }
    }
}
