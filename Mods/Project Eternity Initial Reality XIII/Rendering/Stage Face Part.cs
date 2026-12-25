using System.Collections.Generic;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The brows, the eyes or the mouth of a face: joints that show a mix of the shapes of an animation.
    /// </summary>
    public sealed class StageFacePart
    {
        private readonly StagePosedModel PosedModel;
        private readonly string ShapesName;
        private readonly float ShapesPerSecond;
        private readonly List<int> ListNodeIndex;
        // One for each shape shown at the same time, made when it is first needed.
        private readonly List<ModelAnimationLayer> ListLayer;
        private int ShapeCount;
        private float ShownPart;

        public StageFacePart(StagePosedModel PosedModel, string ShapesName, float ShapesPerSecond, List<int> ListNodeIndex)
        {
            this.PosedModel = PosedModel;
            this.ShapesName = ShapesName;
            this.ShapesPerSecond = ShapesPerSecond;
            this.ListNodeIndex = ListNodeIndex;
            ListLayer = new List<ModelAnimationLayer>();
        }

        public void StartShapes()
        {
            ShapeCount = 0;
            ShownPart = 0;
        }

        /// <summary>
        /// Adds a shape to the mix. ShapeFrame: its frame, between two of them for a shape on its way from one to the other; Part: how much of it shows, all the shapes together making 1.
        /// </summary>
        public void AddShape(List<ModelAnimationLayer> ListShownLayer, float ShapeFrame, float Part)
        {
            if (Part <= 0)
            {
                return;
            }

            if (ShapeCount == ListLayer.Count)
            {
                ListLayer.Add(PosedModel.CreateAnimationLayer(ShapesName, ListNodeIndex));
            }

            // Each layer covers those before it, so it only takes its share of what is there so far. The first one hides the pose of the body.
            ShownPart += Part;
            ModelAnimationLayer Layer = ListLayer[ShapeCount];
            Layer.Seconds = ShapeFrame / ShapesPerSecond;
            Layer.Weight = Part / ShownPart;
            ListShownLayer.Add(Layer);
            ShapeCount++;
        }
    }
}
