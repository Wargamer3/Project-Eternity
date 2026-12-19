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
        public float Born;

        public WorldBurst(string AnimationName, Vector3 WorldPosition)
        {
            this.AnimationName = AnimationName;
            WorldX = WorldPosition.X;
            WorldZ = WorldPosition.Z;
            Height = WorldPosition.Y;
        }
    }
}
