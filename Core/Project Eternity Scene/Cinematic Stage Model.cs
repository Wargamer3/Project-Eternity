using System;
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
        // What the scene poses and dresses.
        public readonly IPosedModel Model;
        // The same model for the scene to draw; null for one the game world lent, which the world draws.
        public readonly Animated3DModel DrawnModel;
        // The name of each material of the model, in the order the textures and samples below number them.
        public readonly List<string> ListMaterialName;
        // The character this model belongs to when the game world lent it; null for a model the stage loaded itself.
        public readonly CinematicWorldCharacter WorldCharacter;
        // Whether it stands for a character of the game world while no game shows it.
        public bool IsWorldStandIn;
        private readonly bool HasTextureCue;
        private readonly bool HasMaterialSampleCue;
        private bool HeldByScene;
        // The node of its head, looked for the first time someone looks at it.
        private bool HeadIsKnown;
        private int HeadNodeIndex;
        public string IdleClip;
        public double IdleStartSeconds;
        public Vector3 StartPosition;
        public Quaternion StartRotation;
        public Vector3 StartScale;
        public readonly bool HasStoryPlayerModel;
        public readonly Matrix ModelUnitScale;
        public readonly Dictionary<int, Texture2D> DicTextureByMaterial;
        public readonly Dictionary<int, ModelMaterialSample> DicMaterialSample;
        // One for each expression the model speaks with; none for a model whose mouth never moves.
        public readonly List<SceneMouthTexture> ListMouthTexture;
        public readonly List<SceneModelClip> ListClip;
        public readonly List<Animated3DModel.AnimationPoseSample> ListPoseSample;
        // The gestures this model can make, in the order they start, and the layer each one moves.
        public readonly List<SceneGesture> ListGesture;
        public readonly List<ModelAnimationLayer> ListGestureLayer;
        // The models giving this one's shadow its shape, playing the same clips; empty when it casts its own.
        public readonly Dictionary<string, CinematicStageModel> DicShadowModelByPath;

        public CinematicStageModel(SceneModel Placement, Animated3DModel DrawnModel, CinematicScene Scene, List<SceneModelClip> ListOrderedClip, List<SceneGesture> ListOrderedGesture, bool HasStoryPlayerModel)
        {
            this.Placement = Placement;
            this.DrawnModel = DrawnModel;
            Model = DrawnModel;
            ListMaterialName = Model.GetMaterialNames();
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
            ListGesture = new List<SceneGesture>();
            ListGestureLayer = new List<ModelAnimationLayer>();
            DicShadowModelByPath = new Dictionary<string, CinematicStageModel>();
            AddClips(ListOrderedClip);
            AddGestures(ListOrderedGesture);
            ListMouthTexture = GetMouthTextures(Scene, Placement.Name);
            Model.SetMaterialTextures(DicTextureByMaterial);
            Model.SetAnimationLayers(ListGestureLayer);
        }

        public CinematicStageModel(SceneWorldModel WorldModel, CinematicWorldCharacter WorldCharacter, CinematicScene Scene, List<SceneModelClip> ListOrderedClip, List<SceneGesture> ListOrderedGesture)
        {
            this.WorldCharacter = WorldCharacter;
            Placement = WorldModel.CreatePreviewPlacement();
            Model = WorldCharacter.Model;
            ListMaterialName = Model.GetMaterialNames();
            IdleClip = Placement.IdleClip;
            ModelUnitScale = Matrix.Identity;
            DicTextureByMaterial = new Dictionary<int, Texture2D>();
            DicMaterialSample = new Dictionary<int, ModelMaterialSample>();
            ListClip = new List<SceneModelClip>();
            ListPoseSample = new List<Animated3DModel.AnimationPoseSample>();
            ListGesture = new List<SceneGesture>();
            ListGestureLayer = new List<ModelAnimationLayer>();
            DicShadowModelByPath = new Dictionary<string, CinematicStageModel>();
            AddClips(ListOrderedClip);
            AddGestures(ListOrderedGesture);
            ListMouthTexture = GetMouthTextures(Scene, Placement.Name);
            HasTextureCue = ListMouthTexture.Count > 0;
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                HasTextureCue |= HasTextureCueOf(SceneTimeline, Placement.Name);
                HasMaterialSampleCue |= HasMaterialSampleCueOf(SceneTimeline, Placement.Name);
            }
        }

        private static bool HasTextureCueOf(CinematicScene SceneTimeline, string ModelName)
        {
            foreach (SceneTexture TextureCue in SceneTimeline.ListTexture)
            {
                if (TextureCue.ModelName == ModelName)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasMaterialSampleCueOf(CinematicScene SceneTimeline, string ModelName)
        {
            foreach (SceneMaterialUvKey UvKey in SceneTimeline.ListMaterialUv)
            {
                if (UvKey.ModelName == ModelName)
                {
                    return true;
                }
            }

            foreach (SceneOpacity OpacityCue in SceneTimeline.ListOpacity)
            {
                if (OpacityCue.ObjectName == ModelName && OpacityCue.Material.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void AddClips(List<SceneModelClip> ListOrderedClip)
        {
            foreach (SceneModelClip ScheduledClip in ListOrderedClip)
            {
                if (ScheduledClip.ModelName == Placement.Name)
                {
                    ListClip.Add(ScheduledClip);
                }
            }
        }

        /// <summary>
        /// Takes the clips and gestures of the scene as an answer of the player changed it.
        /// </summary>
        public void ReplaceClips(List<SceneModelClip> ListOrderedClip, List<SceneGesture> ListOrderedGesture)
        {
            ListClip.Clear();
            AddClips(ListOrderedClip);
            ListGesture.Clear();
            ListGestureLayer.Clear();
            AddGestures(ListOrderedGesture);
            Model.SetAnimationLayers(ListGestureLayer);
            foreach (CinematicStageModel ShadowObject in DicShadowModelByPath.Values)
            {
                ShadowObject.ReplaceClips(ListOrderedClip, ListOrderedGesture);
            }
        }

        /// <summary>
        /// Keeps the gestures whose animation and bones the model has.
        /// </summary>
        private void AddGestures(List<SceneGesture> ListOrderedGesture)
        {
            foreach (SceneGesture ScheduledGesture in ListOrderedGesture)
            {
                if (ScheduledGesture.ModelName != Placement.Name || !HasClip(Model, ScheduledGesture.Clip))
                {
                    continue;
                }

                List<int> ListNodeIndex = Model.GetAttachedNodes(ScheduledGesture.GetBoneNames());
                if (ListNodeIndex.Count > 0)
                {
                    ListGesture.Add(ScheduledGesture);
                    ListGestureLayer.Add(Model.CreateAnimationLayer(ScheduledGesture.Clip, ListNodeIndex));
                }
            }
        }

        private static List<SceneMouthTexture> GetMouthTextures(CinematicScene Scene, string ModelName)
        {
            List<SceneMouthTexture> ListModelMouthTexture = new List<SceneMouthTexture>();
            foreach (SceneMouthTexture MouthTexture in Scene.ListMouthTexture)
            {
                if (MouthTexture.ModelName == ModelName)
                {
                    ListModelMouthTexture.Add(MouthTexture);
                }
            }

            return ListModelMouthTexture;
        }

        /// <summary>
        /// The texture a material shows once the mouth opens: the one it already shows when this expression has no open mouth.
        /// </summary>
        public string GetOpenMouthTexture(string MaterialName, string MaterialSlot, string ShownTexture)
        {
            foreach (SceneMouthTexture MouthTexture in ListMouthTexture)
            {
                if (MouthTexture.ClosedTexture == ShownTexture && (MouthTexture.Material == MaterialName || MouthTexture.Material == MaterialSlot))
                {
                    return MouthTexture.OpenTexture;
                }
            }

            return ShownTexture;
        }

        /// <summary>
        /// The node others look at when they look at this model: its head, or -1 when it has none.
        /// </summary>
        public int GetHeadNodeIndex()
        {
            if (!HeadIsKnown)
            {
                HeadIsKnown = true;
                HeadNodeIndex = -1;
                foreach (string NodeName in Model.GetNodeNames())
                {
                    if (NodeName.EndsWith("Head", StringComparison.OrdinalIgnoreCase))
                    {
                        HeadNodeIndex = Model.GetAttachedNodes(new List<string>() { NodeName })[0];
                        break;
                    }
                }
            }

            return HeadNodeIndex;
        }

        /// <summary>
        /// Starts the scene from where the lent character stands and from the animation it is playing.
        /// </summary>
        public void StartFromWorld()
        {
            StartPosition = WorldCharacter.Position;
            StartRotation = WorldCharacter.Rotation;
            StartScale = WorldCharacter.Scale;
            if (Placement.IdleClip.Length == 0 && Model.SelectedAnimationIndex >= 0)
            {
                IdleClip = Model.ActiveAnimationName;
                IdleStartSeconds = Model.AnimationSeconds;
            }
        }

        /// <summary>
        /// Gives the lent model the materials the scene changes. A model whose materials the scene leaves alone keeps those of the game.
        /// </summary>
        public void TakeFromWorld()
        {
            HeldByScene = true;
            Model.SetAnimationLayers(ListGestureLayer);
            if (HasTextureCue)
            {
                Model.SetMaterialTextures(DicTextureByMaterial);
            }
        }

        /// <summary>
        /// Gives the lent model back: its current clip without the scene's blending, and without the scene's materials.
        /// Once it is back, the game changes it freely and the scene leaves it alone.
        /// </summary>
        public void ReleaseToWorld()
        {
            if (!HeldByScene)
            {
                return;
            }

            HeldByScene = false;
            Model.SetAnimationSeconds(Model.AnimationSeconds);
            Model.SetAnimationLayers(null);
            if (HasTextureCue)
            {
                Model.SetMaterialTextures(null);
            }

            if (HasMaterialSampleCue)
            {
                DicMaterialSample.Clear();
                Model.SetMaterialSamples(null);
            }
        }

        private static bool HasClip(IPosedModel Model, string Clip)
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
