using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Sets what the material shader's SpeedTree techniques read: the camera's axes the leaf cards face, a placement's turn and placement, its model's
    /// wind, and the alpha adjustment a part's level of detail hands the material as the vertex colour's alpha, which is 1 for everything else.
    /// </summary>
    public sealed class ScenerySpeedTreeParameters
    {
        private readonly EffectTechnique BranchTechnique;
        private readonly EffectTechnique LeafCardTechnique;
        private readonly EffectTechnique LeafMeshTechnique;
        private readonly EffectTechnique BillboardTechnique;
        private readonly EffectParameter VertexColorAlphaParameter;
        private readonly EffectParameter SpeedTreeRotationOnlyParameter;
        private readonly EffectParameter SpeedTreePlacementToWorldParameter;
        private readonly EffectParameter WindMatricesParameter;
        private readonly EffectParameter WindMatrixOffsetParameter;
        private readonly EffectParameter LeafRockAnglesParameter;
        private readonly EffectParameter LeafRustleAnglesParameter;
        private readonly EffectParameter LeafAngleScalarsParameter;
        private readonly EffectParameter CameraAlignParameter;

        public ScenerySpeedTreeParameters(Effect MaterialEffect)
        {
            BranchTechnique = MaterialEffect.Techniques["SpeedTreeBranch"];
            LeafCardTechnique = MaterialEffect.Techniques["SpeedTreeLeafCard"];
            LeafMeshTechnique = MaterialEffect.Techniques["SpeedTreeLeafMesh"];
            BillboardTechnique = MaterialEffect.Techniques["SpeedTreeBillboard"];
            VertexColorAlphaParameter = MaterialEffect.Parameters["VertexColorAlpha"];
            SpeedTreeRotationOnlyParameter = MaterialEffect.Parameters["SpeedTreeRotationOnly"];
            SpeedTreePlacementToWorldParameter = MaterialEffect.Parameters["SpeedTreePlacementToWorld"];
            WindMatricesParameter = MaterialEffect.Parameters["WindMatrices"];
            WindMatrixOffsetParameter = MaterialEffect.Parameters["WindMatrixOffset"];
            LeafRockAnglesParameter = MaterialEffect.Parameters["LeafRockAngles"];
            LeafRustleAnglesParameter = MaterialEffect.Parameters["LeafRustleAngles"];
            LeafAngleScalarsParameter = MaterialEffect.Parameters["LeafAngleScalars"];
            CameraAlignParameter = MaterialEffect.Parameters["CameraAlign"];
        }

        public EffectTechnique GetTechnique(ScenerySpeedTreePart.Shapes Shape)
        {
            switch (Shape)
            {
                case ScenerySpeedTreePart.Shapes.LeafCard:
                    return LeafCardTechnique;

                case ScenerySpeedTreePart.Shapes.LeafMesh:
                    return LeafMeshTechnique;

                case ScenerySpeedTreePart.Shapes.Billboard:
                    return BillboardTechnique;

                default:
                    return BranchTechnique;
            }
        }

        /// <summary>
        /// Sets the camera's right, up and forward in Unreal's space as the rows of CameraAlign, as the original's inverse view without translation holds them.
        /// </summary>
        public void ApplyCamera(Vector3 CameraRight, Vector3 CameraUp, Vector3 CameraForward)
        {
            CameraAlignParameter.SetValue(new Matrix(CameraRight.X, CameraRight.Y, CameraRight.Z, 0f, CameraUp.X, CameraUp.Y, CameraUp.Z, 0f,
                CameraForward.X, CameraForward.Y, CameraForward.Z, 0f, 0f, 0f, 0f, 1f));
        }

        /// <summary>
        /// Sets a placement and its model's wind; the original hands the same leaf angles to its shaders for the rocking and the rustling.
        /// </summary>
        public void ApplyTree(ScenerySpeedTree ActiveTree)
        {
            ScenerySpeedTreeModel Model = ActiveTree.Model;
            SpeedTreeRotationOnlyParameter.SetValue(ActiveTree.RotationOnly);
            SpeedTreePlacementToWorldParameter.SetValue(ActiveTree.PlacementToWorld);
            WindMatricesParameter.SetValue(Model.ArrayWindMatrix);
            WindMatrixOffsetParameter.SetValue(System.Convert.ToSingle(ActiveTree.WindMatrixOffset));
            LeafRockAnglesParameter.SetValue(Model.LeafAngles);
            LeafRustleAnglesParameter.SetValue(Model.LeafAngles);
            LeafAngleScalarsParameter.SetValue(new Vector2(Model.LeafRockScalar, Model.LeafRustleScalar));
        }

        public void ApplyVertexColorAlpha(float VertexColorAlpha)
        {
            VertexColorAlphaParameter.SetValue(VertexColorAlpha);
        }
    }
}
