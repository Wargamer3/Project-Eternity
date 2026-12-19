using System;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A blended primitive of an instance to draw, in the order Fatal Inertia's translucent set draws them: the instances' passes in turn,
    /// then, in a pass, the deepest first by the view depth of the instance's bounds origin, then the instances and their primitives in their order.
    /// </summary>
    public sealed class SceneryBlendedPrimitive : IComparable<SceneryBlendedPrimitive>
    {
        public readonly SceneryInstance Instance;
        public readonly int InstanceIndex;
        public readonly int PrimitiveIndex;
        public readonly float ViewDepth;

        public SceneryBlendedPrimitive(SceneryInstance Instance, int InstanceIndex, int PrimitiveIndex, float ViewDepth)
        {
            this.Instance = Instance;
            this.InstanceIndex = InstanceIndex;
            this.PrimitiveIndex = PrimitiveIndex;
            this.ViewDepth = ViewDepth;
        }

        public int CompareTo(SceneryBlendedPrimitive OtherPrimitive)
        {
            if (Instance.TranslucentPass != OtherPrimitive.Instance.TranslucentPass)
            {
                return Instance.TranslucentPass.CompareTo(OtherPrimitive.Instance.TranslucentPass);
            }

            if (ViewDepth != OtherPrimitive.ViewDepth)
            {
                return OtherPrimitive.ViewDepth.CompareTo(ViewDepth);
            }

            if (InstanceIndex != OtherPrimitive.InstanceIndex)
            {
                return InstanceIndex.CompareTo(OtherPrimitive.InstanceIndex);
            }

            return PrimitiveIndex.CompareTo(OtherPrimitive.PrimitiveIndex);
        }
    }
}
