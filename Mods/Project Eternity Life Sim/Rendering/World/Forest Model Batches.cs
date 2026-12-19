using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ForestModelBatches
    {
        private readonly Dictionary<LifeSimForestModel, Matrix[]> DicWorldByModel;
        private readonly Dictionary<LifeSimForestModel, int> DicCountByModel;
        private readonly List<LifeSimForestModel> ListModel;

        public ForestModelBatches()
        {
            DicWorldByModel = new Dictionary<LifeSimForestModel, Matrix[]>();
            DicCountByModel = new Dictionary<LifeSimForestModel, int>();
            ListModel = new List<LifeSimForestModel>();
        }

        public void Clear()
        {
            DicWorldByModel.Clear();
            DicCountByModel.Clear();
            ListModel.Clear();
        }

        public void Reset()
        {
            for (int M = 0; M < ListModel.Count; M++)
            {
                DicCountByModel[ListModel[M]] = 0;
            }

            ListModel.Clear();
        }

        public void Add(LifeSimForestModel Model, Matrix World)
        {
            Matrix[] ArrayWorlds;
            if (!DicWorldByModel.TryGetValue(Model, out ArrayWorlds))
            {
                ArrayWorlds = new Matrix[64];
                DicWorldByModel.Add(Model, ArrayWorlds);
                DicCountByModel.Add(Model, 0);
            }

            int Count = DicCountByModel[Model];
            if (Count == 0)
            {
                ListModel.Add(Model);
            }

            if (Count == ArrayWorlds.Length)
            {
                Array.Resize(ref ArrayWorlds, ArrayWorlds.Length * 2);
                DicWorldByModel[Model] = ArrayWorlds;
            }

            ArrayWorlds[Count] = World;
            DicCountByModel[Model] = Count + 1;
        }

        public void Draw(Matrix View, Matrix Projection, bool Translucent)
        {
            for (int M = 0; M < ListModel.Count; M++)
            {
                LifeSimForestModel Model = ListModel[M];
                int Count = DicCountByModel[Model];
                if (Count > 0)
                {
                    RenderCostFrame Costs = LifeSimRenderResources.Get(Model.GraphicsDevice).Costs;
                    if (Costs.Enabled)
                    {
                        BeginCostGroup(Costs, Model, Count, Translucent);
                    }
                    Model.DrawMany(View, Projection, DicWorldByModel[Model], Count, Translucent);
                    Costs.EndGroup(Model.GraphicsDevice, Count, false);
                }
            }
        }

        // Starts the model's render cost group, named after its file and placed at the middle of its instances.
        void BeginCostGroup(RenderCostFrame Costs, LifeSimForestModel Model, int Count, bool Translucent)
        {
            Matrix[] ArrayWorlds = DicWorldByModel[Model];
            Vector3 Sum = Vector3.Zero;
            for (int W = 0; W < Count; W++)
            {
                Sum += ArrayWorlds[W].Translation;
            }

            string Label = Model.FileName;
            if (Translucent)
            {
                Label += " leaves";
            }
            Costs.BeginGroup(Model.GraphicsDevice, Label, RenderCostFrame.Categories.Trees, "Model batch", null, RenderCostFrame.GetWorldPoint(Sum / Count));
        }

        public void DrawDepth(Effect Depth, Matrix View, Matrix Projection, bool Leaves)
        {
            for (int M = 0; M < ListModel.Count; M++)
            {
                LifeSimForestModel Model = ListModel[M];
                int Count = DicCountByModel[Model];
                if (Count > 0)
                {
                    Model.DrawDepthMany(Depth, View, Projection, DicWorldByModel[Model], Count, Leaves);
                }
            }
        }
    }
}
