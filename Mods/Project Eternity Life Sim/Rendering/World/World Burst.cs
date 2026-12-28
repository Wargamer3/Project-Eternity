using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A one-shot effect playing at a place in the world: sparks of a blow, dust of a step, spray of a splash.
    public sealed class WorldBurst
    {
        // The animation in Content/Animations/Life Sim, without its extension.
        public string AnimationName;
        // Where it plays, in absolute world coordinates; Height is the world height.
        public double WorldX;
        public double WorldZ;
        public float Height;
        // How it is turned and how big it is. Upright at its own size when the caller gives none.
        public Matrix Turn;
        // Everything it shows stays within this of its place.
        public float Radius;
        public float Born;
        // The light it throws around. Null for none.
        public BurstLight Light;
        // How loud and how high its sounds are, 1 for as they were made.
        public float Volume;
        public float Pitch;
        // The first frame of its sounds that hasn't been heard.
        public int NextSoundFrame;

        public WorldBurst(string AnimationName, Vector3 WorldPosition, Matrix Turn)
        {
            this.AnimationName = AnimationName;
            Volume = 1f;
            Pitch = 1f;
            MoveTo(WorldPosition, Turn);
        }

        public WorldBurst(string AnimationName, Vector3 WorldPosition, Matrix Turn, float Radius)
        {
            this.AnimationName = AnimationName;
            Volume = 1f;
            Pitch = 1f;
            MoveTo(WorldPosition, Turn, Radius);
        }

        // Where it plays, in absolute space.
        public Vector3 GetPlace()
        {
            return new Vector3(Convert.ToSingle(WorldX), Height, Convert.ToSingle(WorldZ));
        }

        public void MoveTo(Vector3 WorldPosition, Matrix NewTurn)
        {
            MoveTo(WorldPosition, NewTurn, WorldBursts.LargestRadius * NewTurn.Up.Length());
        }

        public void MoveTo(Vector3 WorldPosition, Matrix NewTurn, float NewRadius)
        {
            Turn = NewTurn;
            Radius = NewRadius;
            WorldX = WorldPosition.X;
            WorldZ = WorldPosition.Z;
            Height = WorldPosition.Y;
        }
    }
}
