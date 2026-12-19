using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A model a cinematic stage shows: its placement in the scene, the loaded model, and the clips the scene plays on it in frame order.
    /// </summary>
    public sealed class CinematicStageModel
    {
        public readonly SceneModel Placement;
        public readonly Animated3DModel Model;
        public readonly string IdleClip;
        public readonly bool HasStoryPlayerModel;
        public readonly Matrix ModelUnitScale;
        public readonly Dictionary<int, Texture2D> DicTextureByMaterial;
        public readonly Dictionary<int, ModelMaterialSample> DicMaterialSample;
        public readonly List<SceneModelClip> ListClip;
        public readonly List<Animated3DModel.AnimationPoseSample> ListPoseSample;

        public CinematicStageModel(SceneModel Placement, Animated3DModel Model, List<SceneModelClip> ListOrderedClip, bool HasStoryPlayerModel)
        {
            this.Placement = Placement;
            this.Model = Model;
            IdleClip = Placement.IdleClip;
            this.HasStoryPlayerModel = HasStoryPlayerModel;
            ModelUnitScale = Matrix.Identity;
            if (HasStoryPlayerModel)
            {
                ModelUnitScale = Matrix.CreateScale(Placement.StoryPlayerModelScale);
                if (!HasClip(Model, IdleClip) && Model.AnimationNames.Count > 0)
                {
                    IdleClip = Model.AnimationNames[0];
                }
            }

            DicTextureByMaterial = new Dictionary<int, Texture2D>();
            DicMaterialSample = new Dictionary<int, ModelMaterialSample>();
            ListClip = new List<SceneModelClip>();
            ListPoseSample = new List<Animated3DModel.AnimationPoseSample>();
            foreach (SceneModelClip ScheduledClip in ListOrderedClip)
            {
                if (ScheduledClip.ModelName == Placement.Name)
                {
                    ListClip.Add(ScheduledClip);
                }
            }

            Model.SetMaterialTextures(DicTextureByMaterial);
        }

        private static bool HasClip(Animated3DModel Model, string Clip)
        {
            foreach (string AvailableClip in Model.AnimationNames)
            {
                if (AvailableClip == Clip)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
