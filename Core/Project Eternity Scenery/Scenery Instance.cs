using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A placement of a mesh in the scenery, named as its node, with its light map or null. Its normals are placed by the inverse transpose
    /// of its placement, which keeps them square to their surface under any scale. Its blended primitives are drawn in its translucent pass,
    /// before the higher passes, or in SortedPass, with the others of that pass, deepest first by the placed center of its mesh's box.
    /// It is not drawn in a view whose camera is further than MaxDrawDistance from that center, as the original culls its components; 0 always draws it.
    /// A game moves an instance it places with MoveTo, and gives it the colour its materials' VertexColor reads and the values of their parameters,
    /// as a component's material instance would.
    /// </summary>
    public sealed class SceneryInstance
    {
        public const int SortedPass = 3;

        public readonly string Name;
        public readonly SceneryMesh Mesh;
        public readonly SceneryLightMap LightMap;
        public readonly int TranslucentPass;
        public readonly float MaxDrawDistance;
        public readonly Dictionary<string, Vector4> DicMaterialParameterByName;
        public Matrix MeshToScenery;
        public Matrix MeshNormalToScenery;
        public Vector3 BoundsOrigin;
        public Vector4 VertexColor;

        public SceneryInstance(string Name, SceneryMesh Mesh, Matrix MeshToScenery, SceneryLightMap LightMap, int TranslucentPass, float MaxDrawDistance)
        {
            this.Name = Name;
            this.Mesh = Mesh;
            this.LightMap = LightMap;
            this.TranslucentPass = TranslucentPass;
            this.MaxDrawDistance = MaxDrawDistance;
            DicMaterialParameterByName = new Dictionary<string, Vector4>();
            VertexColor = Vector4.One;
            MoveTo(MeshToScenery);
        }

        public void MoveTo(Matrix NewMeshToScenery)
        {
            MeshToScenery = NewMeshToScenery;
            MeshNormalToScenery = Matrix.Transpose(Matrix.Invert(NewMeshToScenery));
            BoundsOrigin = Vector3.Transform(Mesh.BoxCenter, NewMeshToScenery);
        }

        /// <summary>
        /// Sets a scalar parameter of the instance's materials, which fills every lane.
        /// </summary>
        public void SetMaterialParameter(string ParameterName, float Value)
        {
            DicMaterialParameterByName[ParameterName] = new Vector4(Value);
        }

        public void SetMaterialParameter(string ParameterName, Vector4 Value)
        {
            DicMaterialParameterByName[ParameterName] = Value;
        }

        /// <summary>
        /// Whether a camera at that place in the scenery's space is too far to draw the instance.
        /// </summary>
        public bool IsCulledFrom(Vector3 SceneryCameraPosition)
        {
            return MaxDrawDistance > 0f && Vector3.DistanceSquared(BoundsOrigin, SceneryCameraPosition) > MaxDrawDistance * MaxDrawDistance;
        }
    }
}
