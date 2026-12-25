using System.Collections.Generic;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The brows, the eyes or the mouth of a face: joints that show the same mix of shapes.
    /// </summary>
    public sealed class StageFacePart
    {
        private readonly List<StageFaceJoint> ListJoint;
        private float ShownPart;

        public StageFacePart(List<StageFaceJoint> ListJoint)
        {
            this.ListJoint = ListJoint;
        }

        public void StartShapes()
        {
            ShownPart = 0;
        }

        /// <summary>
        /// Adds a shape to the mix. ShapeFrame: its frame, between two of them for a shape on its way from one to the other; Part: how much of it shows, all the shapes together making 1.
        /// </summary>
        public void AddShape(float ShapeFrame, float Part)
        {
            if (Part <= 0)
            {
                return;
            }

            // Each shape covers those before it, so it only takes its share of what is there so far. The first one hides the last picture's.
            ShownPart += Part;
            foreach (StageFaceJoint MixedJoint in ListJoint)
            {
                MixedJoint.Mix(ShapeFrame, Part / ShownPart);
            }
        }
    }
}
