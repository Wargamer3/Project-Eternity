using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The collision of an object a script can switch off (_SET_DRAW_FLAG on a name ending in _a), cut out of its part's mesh at its place.
    /// ListTriangle holds what the collision got while the object stands, and is null while it is switched off.
    /// A script can move the object (_SET_OBJHDL_POS): Offset is added to its place in its parent, whose matrix in the mesh ParentWorld keeps.
    /// It can turn it too (_SET_OBJHDL_ROT, the Moon Sea's swinging doors): Rotation then stands in for the object's own turn, as on its nodes;
    /// ObjectWorld is the object's own matrix in the mesh, where its triangles already are.
    /// </summary>
    public class DungeonSwitchCollision
    {
        public readonly string ObjectName;
        public readonly DungeonCollisionMesh Mesh;
        public readonly Matrix World;
        public readonly Matrix ParentWorld;
        public readonly Matrix ObjectWorld;
        public Vector3 Offset;
        public Vector3 Rotation;
        public bool IsTurned;
        public List<CollisionTriangle> ListTriangle;

        public DungeonSwitchCollision(string ObjectName, DungeonCollisionMesh Mesh, Matrix World, Matrix ParentWorld, Matrix ObjectWorld)
        {
            this.ObjectName = ObjectName;
            this.Mesh = Mesh;
            this.World = World;
            this.ParentWorld = ParentWorld;
            this.ObjectWorld = ObjectWorld;
            Offset = Vector3.Zero;
            Rotation = Vector3.Zero;
            IsTurned = false;
            ListTriangle = null;
        }

        /// <summary>
        /// Where the object's triangles go on the floor: the part's place, after the offset moved them in the parent's space.
        /// </summary>
        public Matrix GetPlacedWorld()
        {
            if (!IsTurned)
            {
                return Matrix.CreateTranslation(Vector3.TransformNormal(Offset, ParentWorld)) * World;
            }

            // Out of the object's own place, then its local matrix with the new turn (X, then Y, then Z) and the offset, back into its parent.
            Matrix Local = ObjectWorld * Matrix.Invert(ParentWorld);
            Vector3 Scale;
            Quaternion OwnTurn;
            Vector3 Translation;
            Local.Decompose(out Scale, out OwnTurn, out Translation);
            Matrix NewLocal = Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y)
                * Matrix.CreateRotationZ(Rotation.Z) * Matrix.CreateTranslation(Translation + Offset);
            return Matrix.Invert(ObjectWorld) * NewLocal * ParentWorld * World;
        }
    }
}
