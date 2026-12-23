using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The materials of a map model the game subtracts from the screen (code aNN), such as the wet sand along the waves. The map draws the model
    /// without them, then adds them alone to the inverted screen (see ScreenInversion). It goes with its model.
    /// </summary>
    public class ModelSubtraction
    {
        private static readonly ConditionalWeakTable<Animated3DModel, ModelSubtraction> TableSubtractionByModel =
            new ConditionalWeakTable<Animated3DModel, ModelSubtraction>();

        private readonly List<int> ListSubtractedMaterial;
        private readonly List<int> ListOtherMaterial;

        private ModelSubtraction(ModelRoot Root)
        {
            ListSubtractedMaterial = new List<int>();
            ListOtherMaterial = new List<int>();
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                if (BrightSkyModelMetadata.IsSubtractive(ActiveMaterial))
                {
                    ListSubtractedMaterial.Add(ActiveMaterial.LogicalIndex);
                }
                else
                {
                    ListOtherMaterial.Add(ActiveMaterial.LogicalIndex);
                }
            }
        }

        /// <summary>
        /// Keeps the subtracted materials of a model made from Root, if it has any.
        /// </summary>
        public static void Add(Animated3DModel Model, ModelRoot Root)
        {
            ModelSubtraction Subtraction = new ModelSubtraction(Root);
            if (Subtraction.ListSubtractedMaterial.Count > 0)
            {
                TableSubtractionByModel.AddOrUpdate(Model, Subtraction);
            }
        }

        /// <summary>
        /// Null for a model without subtracted materials.
        /// </summary>
        public static ModelSubtraction Get(Animated3DModel Model)
        {
            ModelSubtraction Subtraction;
            if (Model != null && TableSubtractionByModel.TryGetValue(Model, out Subtraction))
            {
                return Subtraction;
            }

            return null;
        }

        /// <summary>
        /// Fills DicShownSample with what the materials of DicOwnSample look like in the model's own draw.
        /// </summary>
        public void ShowOthers(Dictionary<int, ModelMaterialSample> DicOwnSample, Dictionary<int, ModelMaterialSample> DicShownSample)
        {
            foreach (int MaterialIndex in ListOtherMaterial)
            {
                DicShownSample[MaterialIndex] = DicOwnSample[MaterialIndex];
            }

            foreach (int MaterialIndex in ListSubtractedMaterial)
            {
                DicShownSample[MaterialIndex] = new ModelMaterialSample(0f);
            }
        }

        /// <summary>
        /// Fills DicShownSample for the draw on the inverted screen.
        /// </summary>
        public void ShowSubtracted(Dictionary<int, ModelMaterialSample> DicOwnSample, Dictionary<int, ModelMaterialSample> DicShownSample)
        {
            foreach (int MaterialIndex in ListOtherMaterial)
            {
                DicShownSample[MaterialIndex] = new ModelMaterialSample(0f);
            }

            foreach (int MaterialIndex in ListSubtractedMaterial)
            {
                ModelMaterialSample AddedSample = new ModelMaterialSample(null, Vector2.Zero, 1f, true);
                DicShownSample[MaterialIndex] = AddedSample.MultiplyColor(DicOwnSample[MaterialIndex].Color);
            }
        }
    }
}
