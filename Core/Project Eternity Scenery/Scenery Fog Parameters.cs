using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Sets the scenery's fog layers on the material shader in the order a view crosses them toward the camera, as Fatal Inertia orders them:
    /// the layers below the camera from the lowest up, then the others from the highest down, so that the camera's own layer comes last.
    /// The shader takes the first MaxFogLayerCount.
    /// </summary>
    public sealed class SceneryFogParameters
    {
        private const int MaxFogLayerCount = 4;

        private readonly EffectParameter FogLayerCountParameter;
        private readonly EffectParameter FogMinHeightParameter;
        private readonly EffectParameter FogMaxHeightParameter;
        private readonly EffectParameter FogExtinctionParameter;
        private readonly EffectParameter FogStartDistanceParameter;
        private readonly EffectParameter FogExtinctionDistanceParameter;
        private readonly EffectParameter FogColorParameter;
        private readonly List<SceneryFogLayer> ListOrderedFogLayer;
        private readonly float[] ArrayMinHeight;
        private readonly float[] ArrayMaxHeight;
        private readonly float[] ArrayExtinction;
        private readonly float[] ArrayStartDistance;
        private readonly float[] ArrayExtinctionDistance;
        private readonly Vector3[] ArrayColor;

        public SceneryFogParameters(Effect MaterialEffect)
        {
            FogLayerCountParameter = MaterialEffect.Parameters["FogLayerCount"];
            FogMinHeightParameter = MaterialEffect.Parameters["FogMinHeight"];
            FogMaxHeightParameter = MaterialEffect.Parameters["FogMaxHeight"];
            FogExtinctionParameter = MaterialEffect.Parameters["FogExtinction"];
            FogStartDistanceParameter = MaterialEffect.Parameters["FogStartDistance"];
            FogExtinctionDistanceParameter = MaterialEffect.Parameters["FogExtinctionDistance"];
            FogColorParameter = MaterialEffect.Parameters["FogColor"];
            ListOrderedFogLayer = new List<SceneryFogLayer>();
            ArrayMinHeight = new float[MaxFogLayerCount];
            ArrayMaxHeight = new float[MaxFogLayerCount];
            ArrayExtinction = new float[MaxFogLayerCount];
            ArrayStartDistance = new float[MaxFogLayerCount];
            ArrayExtinctionDistance = new float[MaxFogLayerCount];
            ArrayColor = new Vector3[MaxFogLayerCount];
        }

        /// <summary>
        /// The layers are highest first, the camera's height along the scenery's Y.
        /// </summary>
        public void Apply(List<SceneryFogLayer> ListFogLayer, float CameraHeight)
        {
            ListOrderedFogLayer.Clear();
            int LowestAboveCamera = ListFogLayer.Count - 1;
            while (LowestAboveCamera >= 0 && ListFogLayer[LowestAboveCamera].MaxHeight <= CameraHeight)
            {
                ListOrderedFogLayer.Add(ListFogLayer[LowestAboveCamera]);
                LowestAboveCamera--;
            }

            for (int F = 0; F <= LowestAboveCamera; F++)
            {
                ListOrderedFogLayer.Add(ListFogLayer[F]);
            }

            int LayerCount = 0;
            foreach (SceneryFogLayer OrderedLayer in ListOrderedFogLayer)
            {
                if (LayerCount == MaxFogLayerCount)
                {
                    break;
                }

                ArrayMinHeight[LayerCount] = OrderedLayer.MinHeight;
                ArrayMaxHeight[LayerCount] = OrderedLayer.MaxHeight;
                ArrayExtinction[LayerCount] = OrderedLayer.Extinction;
                ArrayStartDistance[LayerCount] = OrderedLayer.StartDistance;
                ArrayExtinctionDistance[LayerCount] = OrderedLayer.ExtinctionDistance;
                ArrayColor[LayerCount] = OrderedLayer.Color;
                LayerCount++;
            }

            FogLayerCountParameter.SetValue(System.Convert.ToSingle(LayerCount));
            FogMinHeightParameter.SetValue(ToVector(ArrayMinHeight));
            FogMaxHeightParameter.SetValue(ToVector(ArrayMaxHeight));
            FogExtinctionParameter.SetValue(ToVector(ArrayExtinction));
            FogStartDistanceParameter.SetValue(ToVector(ArrayStartDistance));
            FogExtinctionDistanceParameter.SetValue(ToVector(ArrayExtinctionDistance));
            FogColorParameter.SetValue(ArrayColor);
        }

        private static Vector4 ToVector(float[] ArrayValue)
        {
            return new Vector4(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3]);
        }
    }
}
