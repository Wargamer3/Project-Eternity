using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the placements of a part model last put on it: the turns of its nodes and the look of its materials. Several placements may share one
    /// model, and building a pose again is slow (its blended triangles are placed anew), so it is only done when a placement asks for another
    /// one than the model has. It goes with its model.
    /// </summary>
    public class PlacedModelPose
    {
        private static readonly ConditionalWeakTable<Animated3DModel, PlacedModelPose> TablePoseByModel = new ConditionalWeakTable<Animated3DModel, PlacedModelPose>();

        private Dictionary<int, System.Numerics.Matrix4x4> DicNodeTurn;
        private Dictionary<int, ModelMaterialSample> DicMaterialSample;

        public PlacedModelPose()
        {
            DicNodeTurn = null;
            DicMaterialSample = null;
        }

        /// <summary>
        /// The pose of the model, or an unused one without a model.
        /// </summary>
        public static PlacedModelPose Get(Animated3DModel Model)
        {
            if (Model == null)
            {
                return new PlacedModelPose();
            }

            return TablePoseByModel.GetOrCreateValue(Model);
        }

        /// <summary>
        /// The model's nodes turned by DicNewTurn, null for its own pose. The turns must not change once given.
        /// </summary>
        public void ApplyTurns(Animated3DModel Model, Dictionary<int, System.Numerics.Matrix4x4> DicNewTurn)
        {
            if (!AreSameTurns(DicNodeTurn, DicNewTurn))
            {
                Model.SetNodeTurns(DicNewTurn);
                DicNodeTurn = DicNewTurn;
            }
        }

        /// <summary>
        /// The model's materials as DicNewSample has them. A mesh posed by the graphics card reads their colours at each draw; any other one bakes
        /// them in its pose, which is then built each time.
        /// </summary>
        public void ApplySamples(Animated3DModel Model, Dictionary<int, ModelMaterialSample> DicNewSample)
        {
            if (DicMaterialSample != DicNewSample || !Model.UsesGpuMesh)
            {
                Model.SetMaterialSamples(DicNewSample);
                DicMaterialSample = DicNewSample;
            }
        }

        public static bool AreSameTurns(Dictionary<int, System.Numerics.Matrix4x4> DicFirstTurn, Dictionary<int, System.Numerics.Matrix4x4> DicSecondTurn)
        {
            if (DicFirstTurn == DicSecondTurn)
            {
                return true;
            }

            if (DicFirstTurn == null || DicSecondTurn == null || DicFirstTurn.Count != DicSecondTurn.Count)
            {
                return false;
            }

            foreach (KeyValuePair<int, System.Numerics.Matrix4x4> ActiveTurn in DicFirstTurn)
            {
                System.Numerics.Matrix4x4 SecondTurn;
                if (!DicSecondTurn.TryGetValue(ActiveTurn.Key, out SecondTurn) || SecondTurn != ActiveTurn.Value)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
