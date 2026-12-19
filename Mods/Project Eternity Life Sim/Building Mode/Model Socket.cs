using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A point a model names for snapping, such as where a lid sits or where two modular pieces meet, in the model's own coordinates.
    public sealed class ModelSocket
    {
        public readonly string Name;
        // glTF coordinates, Y up, before the piece's pose.
        public readonly Vector3 Position;

        public ModelSocket(string Name, Vector3 Position)
        {
            this.Name = Name;
            this.Position = Position;
        }
    }
}
