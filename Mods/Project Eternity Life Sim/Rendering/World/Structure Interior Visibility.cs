using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Leaves out the furniture inside the buildings drawn in detail when none of it can be seen: the eye stands outside and the inside
    // is too far, or the last occlusion query of the box around it found no pixel in front of the drawn depth. A query answers a frame
    // or more after it is asked.
    public sealed class StructureInteriorVisibility : IDisposable
    {
        private readonly GraphicsDevice Device;
        private readonly Dictionary<Structure, StructureInterior> DicInteriorByStructure;
        // The insides asked this frame, queried once every building is drawn.
        private readonly List<StructureInterior> ListMeasuredInterior;
        private readonly List<Structure> ListForgottenStructure;
        private int Frame;

        public StructureInteriorVisibility(GraphicsDevice Device)
        {
            this.Device = Device;
            DicInteriorByStructure = new Dictionary<Structure, StructureInterior>();
            ListMeasuredInterior = new List<StructureInterior>();
            ListForgottenStructure = new List<Structure>();
        }

        public void BeginFrame()
        {
            Frame++;
        }

        // The furniture of the building to draw this frame. Shift places the building in render space and Eye is in render space.
        public List<FurnitureItem> GetShownFurniture(Structure House, Vector3 Shift, Vector3 Eye, BoundingFrustum Frustum)
        {
            StructureInterior Interior;
            if (!DicInteriorByStructure.TryGetValue(House, out Interior))
            {
                Interior = new StructureInterior(Device);
                DicInteriorByStructure.Add(House, Interior);
            }

            if (Interior.Revision != House.Revision)
            {
                Interior.SortFurniture(House);
            }

            List<FurnitureItem> ListShownFurniture = Interior.GetShownFurniture(House, Shift, Eye, Frustum, Frame);
            if (Interior.IsMeasured)
            {
                ListMeasuredInterior.Add(Interior);
            }

            return ListShownFurniture;
        }

        // Queries the insides asked this frame. Every building must already be drawn, so the depth holds what stands in front of them.
        public void MeasureInteriors(Matrix View, Matrix Projection)
        {
            if (ListMeasuredInterior.Count == 0)
            {
                return;
            }

            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            foreach (StructureInterior MeasuredInterior in ListMeasuredInterior)
            {
                MeasuredInterior.Measure(View, Projection);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
            ListMeasuredInterior.Clear();
        }

        // Releases the queries of the buildings that are no longer drawn in detail.
        public void ForgetOtherStructures(List<Structure> ListDrawnStructure)
        {
            foreach (Structure DrawnStructure in ListDrawnStructure)
            {
                StructureInterior DrawnInterior;
                if (DicInteriorByStructure.TryGetValue(DrawnStructure, out DrawnInterior))
                {
                    DrawnInterior.ListedFrame = Frame;
                }
            }

            foreach (KeyValuePair<Structure, StructureInterior> ActiveInterior in DicInteriorByStructure)
            {
                if (ActiveInterior.Value.ListedFrame != Frame)
                {
                    ListForgottenStructure.Add(ActiveInterior.Key);
                }
            }

            foreach (Structure ForgottenStructure in ListForgottenStructure)
            {
                DicInteriorByStructure[ForgottenStructure].Dispose();
                DicInteriorByStructure.Remove(ForgottenStructure);
            }

            ListForgottenStructure.Clear();
        }

        public void Dispose()
        {
            foreach (StructureInterior ActiveInterior in DicInteriorByStructure.Values)
            {
                ActiveInterior.Dispose();
            }

            DicInteriorByStructure.Clear();
        }
    }
}
