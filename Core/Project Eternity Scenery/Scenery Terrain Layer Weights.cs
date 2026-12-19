using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The weight of each terrain layer at each vertex. From the last layer down, each layer weighs its alpha of the share the layers after it leave,
    /// and the first layer weighs all the share left; a hidden layer weighs nothing and leaves the share as it is. The layers are drawn times their
    /// weights and add up to the terrain.
    /// </summary>
    public static class SceneryTerrainLayerWeights
    {
        /// <summary>
        /// ListLayerAlpha holds each layer's alpha per vertex, or null for a layer without alpha, whose alpha is 0.
        /// </summary>
        public static List<float[]> GetWeights(List<float[]> ListLayerAlpha, List<bool> ListLayerHidden, int VertexCount)
        {
            List<float[]> ListLayerWeight = new List<float[]>();
            for (int L = 0; L < ListLayerAlpha.Count; L++)
            {
                ListLayerWeight.Add(new float[VertexCount]);
            }

            for (int V = 0; V < VertexCount; V++)
            {
                float RemainingShare = 1f;
                for (int L = ListLayerAlpha.Count - 1; L >= 0; L--)
                {
                    if (ListLayerHidden[L])
                    {
                        continue;
                    }

                    float LayerShare = RemainingShare;
                    if (L > 0)
                    {
                        LayerShare = GetAlpha(ListLayerAlpha[L], V) * RemainingShare;
                    }

                    RemainingShare -= LayerShare;
                    ListLayerWeight[L][V] = LayerShare;
                }
            }

            return ListLayerWeight;
        }

        private static float GetAlpha(float[] ArrayAlpha, int VertexIndex)
        {
            if (ArrayAlpha == null)
            {
                return 0f;
            }

            return ArrayAlpha[VertexIndex];
        }
    }
}
