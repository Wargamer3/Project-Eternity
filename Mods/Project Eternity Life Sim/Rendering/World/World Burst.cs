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
        public float Born;

        public WorldBurst(string AnimationName, Vector3 WorldPosition, Matrix Turn)
        {
            this.AnimationName = AnimationName;
            this.Turn = Turn;
            WorldX = WorldPosition.X;
            WorldZ = WorldPosition.Z;
            Height = WorldPosition.Y;
        }
    }
}
