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
                    Model.DrawMany(View, Projection, DicWorldByModel[Model], Count, Translucent);
                }
            }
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
