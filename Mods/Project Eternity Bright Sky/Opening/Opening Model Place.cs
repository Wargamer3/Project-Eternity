using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A model of an opening scene's scenery, from a cfg's GND or BLD line or from a scene's own table: its file, its shadow's when it has one,
    /// where it stands and how it is turned (radians about X, then Y, then Z), with the frames that turn by themselves (OBJ_ROT).
    /// </summary>
    public class OpeningModelPlace
    {
        public readonly string ModelPath;
        public readonly string ShadowPath;
        public Vector3 Position;
        public readonly Vector3 Rotation;
        public readonly List<OpeningNodeTurn> ListTurn;
        public readonly List<string> ListHiddenNode;
        public bool IsShown;

        public OpeningModelPlace(string ModelPath, string ShadowPath, Vector3 Position, Vector3 Rotation)
        {
            this.ModelPath = ModelPath;
            this.ShadowPath = ShadowPath;
            this.Position = Position;
            this.Rotation = Rotation;
            ListTurn = new List<OpeningNodeTurn>();
            ListHiddenNode = new List<string>();
            IsShown = true;
        }

        public Matrix World
        {
            get
            {
                return Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                    * Matrix.CreateTranslation(Position);
            }
        }

        public void StepTurns()
        {
            foreach (OpeningNodeTurn ActiveTurn in ListTurn)
            {
                ActiveTurn.Angles += ActiveTurn.Step;
            }
        }
    }
}
