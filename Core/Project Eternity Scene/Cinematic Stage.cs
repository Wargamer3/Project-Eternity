using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Everything one scene of a cinematic shows, loaded before it plays: its models, the images its overlays and texture cues use,
    /// the dialog box and portrait animations of its pages, an effect animation for each animation cue and its videos,
    /// with the models, textures and sounds those animations use. Playing the scene then loads nothing; what an editor adds after loading
    /// is loaded when it is first asked for. What the answers of the player show is loaded too, whether they are chosen or not. The stage keeps its animations: a cue played again restarts the same one.
    /// </summary>
    public sealed class CinematicStage : IDisposable
    {
        // The scene as its file describes it.
        public readonly CinematicScene WrittenScene;
        // The scene that plays before any answer: the written one, or its boxes one after the other.
        public readonly CinematicScene JoinedScene;
        // The scene being played: the joined one, or the one the answers of the player lead through.
        public CinematicScene Scene;
        public SceneMotion Motion;
        // The camera follow cues at their story frames, in the order they start.
        public List<SceneCameraFollow> ListCameraFollow;
        public List<SceneCameraFocus> ListCameraFocus;
        public List<SceneColorGrade> ListColorGrade;
        public List<SceneFilmLook> ListFilmLook;
        public List<SceneAttachment> ListAttachment;
        // The faces the scene gives its models, and what it has them say sound by sound, at their story frames.
        public List<SceneFace> ListFace;
        public List<SceneSpeech> ListSpeech;
        // The texture cues at their story frames.
        public List<SceneTexture> ListTexture;
        // The Content-relative path another scene names to chain to this one; empty for the scene a playback starts with.
        public readonly string ScenePath;
        public readonly List<CinematicStageModel> ListStageModel;
        // Whether one of the scene's models is replaced by the story player's own; their lines then show the story player's portrait.
        public readonly bool ShowsStoryPlayerModel;
        private readonly Dictionary<string, QuotePlayback> DicDialogueAnimationByPath;
        private readonly Dictionary<string, Texture2D> DicTextureByPath;
        private readonly Dictionary<string, Timeline> DicDialogueTimelineByType;
        private readonly Dictionary<SceneAnimation, WorldAnimation> DicEffectAnimationByCue;
        // The file each cue's animation was loaded from; an editor that names another file gets that one loaded instead.
        private readonly Dictionary<SceneAnimation, string> DicEffectAnimationPathByCue;
        private readonly GraphicsDevice Device;
        private readonly ContentManager Content;
        private readonly ModelLibrary Library;
        // The game world the scene plays in; null when the scene plays alone.
        private readonly ICinematicWorld World;
        // Those that can make the preview models of the game's world; none when the scene plays in it.
        private readonly List<SceneModelPainter> ListModelPainter;
        // The preview models a painter gave, which stay its own.
        private readonly Dictionary<SceneWorldModel, Animated3DModel> DicPainterModel;

        public CinematicStage(CinematicScene Scene, string ScenePath, GraphicsDevice Device, ContentManager Content, Dictionary<string, Timeline> DicDialogueTimelineByType, string StoryPlayerModelPath, string StoryPlayerPortraitAnimationPath,
            ICinematicWorld World, List<CinematicWorldCharacter> ListLentCharacter, ModelLibrary Library, List<SceneModelPainter> ListModelPainter)
        {
            WrittenScene = Scene;
            this.Library = Library;
            this.World = World;
            this.ListModelPainter = ListModelPainter;
            this.ScenePath = ScenePath;
            JoinedScene = SceneRoute.CreateJoinedScene(Scene);
            SetScene(JoinedScene);
            this.Device = Device;
            this.Content = Content;
            this.DicDialogueTimelineByType = DicDialogueTimelineByType;
            ListStageModel = new List<CinematicStageModel>();
            DicPainterModel = new Dictionary<SceneWorldModel, Animated3DModel>();
            DicDialogueAnimationByPath = new Dictionary<string, QuotePlayback>(StringComparer.OrdinalIgnoreCase);
            DicTextureByPath = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            DicEffectAnimationByCue = new Dictionary<SceneAnimation, WorldAnimation>();
            DicEffectAnimationPathByCue = new Dictionary<SceneAnimation, string>();

            // Every model file is asked for before the first one is waited for, so they are all read at the same time.
            ShowsStoryPlayerModel = ReadModels(StoryPlayerModelPath);
            ReadAnimations(StoryPlayerPortraitAnimationPath);
            LoadModels(StoryPlayerModelPath, ListLentCharacter);
            foreach (QuotePlayback DialogueAnimation in DicDialogueAnimationByPath.Values)
            {
                DialogueAnimation.LoadResources(Device);
            }

            foreach (WorldAnimation EffectAnimation in DicEffectAnimationByCue.Values)
            {
                EffectAnimation.LoadResources(Device);
            }

            foreach (SceneMouthTexture MouthTexture in Scene.ListMouthTexture)
            {
                GetTexture(MouthTexture.OpenTexture);
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                LoadPictures(SceneTimeline);
            }
        }

        private void LoadPictures(CinematicScene SceneTimeline)
        {
            foreach (SceneOverlay OverlayCue in SceneTimeline.ListOverlay)
            {
                if (!string.IsNullOrEmpty(OverlayCue.TexturePath))
                {
                    GetTexture(OverlayCue.TexturePath);
                }
            }

            foreach (SceneTexture TextureCue in SceneTimeline.ListTexture)
            {
                if (!string.IsNullOrEmpty(TextureCue.TexturePath))
                {
                    GetTexture(TextureCue.TexturePath);
                }
            }

            foreach (SceneVideo VideoCue in SceneTimeline.ListVideo)
            {
                if (!string.IsNullOrWhiteSpace(VideoCue.VideoPath))
                {
                    Content.Load<Video>(VideoCue.VideoPath);
                }
            }
        }

        private void SetScene(CinematicScene PlayedScene)
        {
            Scene = PlayedScene;
            Motion = new SceneMotion(Scene);
            ListCameraFollow = Motion.GetOrderedFollows();
            ListCameraFocus = Motion.GetOrderedFocuses();
            ListColorGrade = Motion.GetOrderedColorGrades();
            ListFilmLook = Motion.GetOrderedFilmLooks();
            ListAttachment = Motion.GetOrderedAttachments();
            ListFace = Motion.GetOrderedFaces();
            ListSpeech = Motion.GetOrderedSpeeches();
            ListTexture = Motion.GetStoryTextures();
        }

        /// <summary>
        /// Plays the scene through the answers of the player, or as written, with what the stage already loaded.
        /// </summary>
        public void ShowScene(CinematicScene PlayedScene)
        {
            SetScene(PlayedScene);
            List<SceneModelClip> ListOrderedClip = Motion.GetOrderedClips();
            List<SceneGesture> ListOrderedGesture = Motion.GetOrderedGestures();
            foreach (CinematicStageModel StageObject in ListStageModel)
            {
                StageObject.ReplaceClips(ListOrderedClip, ListOrderedGesture);
            }
        }

        /// <summary>
        /// Takes the keys and placements an editor changed since the stage was loaded.
        /// </summary>
        public void ReloadPlacements()
        {
            SetScene(Scene);
            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                foreach (CinematicStageModel StageObject in ListStageModel)
                {
                    if (StageObject.Placement.Name == WorldModel.Name && !Scene.ListModel.Contains(StageObject.Placement))
                    {
                        StageObject.Placement.PositionText = WorldModel.PreviewPosition;
                        StageObject.Placement.Yaw = WorldModel.PreviewYaw;
                    }
                }
            }
        }

        /// <summary>
        /// The portrait a page shows: its own, the one of the model the scene shows for its speaker. When the scene shows the story player's own model,
        /// the story player's lines show the story player's portrait instead.
        /// </summary>
        public string GetPortraitAnimationPath(SceneDialoguePage DialoguePage, string StoryPlayerPortraitAnimationPath)
        {
            if (DialoguePage.SpeakerSource == SceneDialoguePage.SpeakerSources.StoryPlayer && ShowsStoryPlayerModel && StoryPlayerPortraitAnimationPath.Length > 0)
            {
                return StoryPlayerPortraitAnimationPath;
            }

            return DialoguePage.PortraitAnimationPath;
        }

        private bool UsesStoryPlayerModel(SceneModel ModelPlacement, string StoryPlayerModelPath)
        {
            return ModelPlacement.UseStoryPlayerModel && !string.IsNullOrEmpty(StoryPlayerModelPath) && File.Exists(StoryPlayerModelPath);
        }

        /// <summary>
        /// Starts reading the scene's own models. True when one of them is the story player's.
        /// </summary>
        private bool ReadModels(string StoryPlayerModelPath)
        {
            bool FoundStoryPlayerModel = false;
            foreach (SceneModel ModelPlacement in Scene.ListModel)
            {
                string ModelPath = GetContentPath(ModelPlacement.ModelPath);
                if (UsesStoryPlayerModel(ModelPlacement, StoryPlayerModelPath))
                {
                    ModelPath = StoryPlayerModelPath;
                    FoundStoryPlayerModel = true;
                }

                if (File.Exists(ModelPath))
                {
                    Library.Read(ModelPath);
                }
            }

            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneShadow ShadowCue in SceneTimeline.ListShadow)
                {
                    string ShadowModelPath = GetContentPath(ShadowCue.ShadowModelPath);
                    if (File.Exists(ShadowModelPath))
                    {
                        Library.Read(ShadowModelPath);
                    }
                }
            }

            if (World == null)
            {
                foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
                {
                    string PreviewModelPath = GetContentPath(WorldModel.PreviewModelPath);
                    if (File.Exists(PreviewModelPath) && !ReadPainterModel(WorldModel, PreviewModelPath))
                    {
                        Library.Read(PreviewModelPath);
                    }
                }
            }

            return FoundStoryPlayerModel;
        }

        /// <summary>
        /// Prepares the animations of the dialogues and of the animation cues, and starts reading their models.
        /// </summary>
        private void ReadAnimations(string StoryPlayerPortraitAnimationPath)
        {
            foreach (CinematicScene SceneTimeline in WrittenScene.GetAllTimelines())
            {
                foreach (SceneDialogue DialogueCue in SceneTimeline.ListDialogue)
                {
                    if (DialogueCue.BoxAnimationPath.Length > 0)
                    {
                        ReadDialogueAnimation(DialogueCue.BoxAnimationPath);
                    }

                    foreach (SceneDialoguePage DialoguePage in DialogueCue.ListPage)
                    {
                        string PortraitAnimationPath = GetPortraitAnimationPath(DialoguePage, StoryPlayerPortraitAnimationPath);

                        if (PortraitAnimationPath.Length > 0)
                        {
                            ReadDialogueAnimation(PortraitAnimationPath);
                        }
                    }
                }

                foreach (SceneAnimation AnimationCue in SceneTimeline.ListAnimation)
                {
                    ReadEffectAnimation(AnimationCue);
                }
            }
        }

        private void ReadDialogueAnimation(string AnimationPath)
        {
            if (!DicDialogueAnimationByPath.ContainsKey(AnimationPath))
            {
                QuotePlayback DialogueAnimation = new QuotePlayback(Content, AnimationPath, Device, DicDialogueTimelineByType);
                DialogueAnimation.ReadModels(Library);
                DicDialogueAnimationByPath.Add(AnimationPath, DialogueAnimation);
            }
        }

        private void ReadEffectAnimation(SceneAnimation AnimationCue)
        {
            string AnimationPath = GetContentPath(AnimationCue.AnimationPath);
            if (!string.IsNullOrEmpty(AnimationCue.AnimationPath) && File.Exists(AnimationPath))
            {
                WorldAnimation EffectAnimation = new WorldAnimation(AnimationPath, Content);
                EffectAnimation.ReadModels(Library);
                DicEffectAnimationByCue.Add(AnimationCue, EffectAnimation);
                DicEffectAnimationPathByCue.Add(AnimationCue, AnimationCue.AnimationPath);
            }
        }

        private void LoadModels(string StoryPlayerModelPath, List<CinematicWorldCharacter> ListLentCharacter)
        {
            List<SceneModelClip> ListOrderedClip = Motion.GetOrderedClips();
            List<SceneGesture> ListOrderedGesture = Motion.GetOrderedGestures();
            foreach (SceneModel ModelPlacement in Scene.ListModel)
            {
                bool HasStoryPlayerModel = UsesStoryPlayerModel(ModelPlacement, StoryPlayerModelPath);
                string ModelPath = StoryPlayerModelPath;
                if (!HasStoryPlayerModel)
                {
                    ModelPath = GetContentPath(ModelPlacement.ModelPath);
                }

                if (File.Exists(ModelPath))
                {
                    CinematicStageModel StageObject = new CinematicStageModel(ModelPlacement, new Animated3DModel(Device, Content, Library.Read(ModelPath)), Scene, ListOrderedClip, ListOrderedGesture, HasStoryPlayerModel);
                    ListStageModel.Add(StageObject);
                    // The shape was made for the scene's own model, not for the one the story player chose.
                    if (!HasStoryPlayerModel)
                    {
                        LoadShadowModels(StageObject, ListOrderedClip, ListOrderedGesture);
                    }
                }
            }

            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                if (World == null)
                {
                    string PreviewModelPath = GetContentPath(WorldModel.PreviewModelPath);
                    if (File.Exists(PreviewModelPath))
                    {
                        CinematicStageModel StandIn = new CinematicStageModel(WorldModel.CreatePreviewPlacement(), GetPreviewModel(WorldModel, PreviewModelPath), Scene, ListOrderedClip, ListOrderedGesture, false);
                        StandIn.IsWorldStandIn = WorldModel.WorldName.Length > 0;
                        ListStageModel.Add(StandIn);
                    }
                }
                else if (WorldModel.WorldName.Length > 0)
                {
                    ListStageModel.Add(new CinematicStageModel(WorldModel, GetLentCharacter(WorldModel.WorldName, ListLentCharacter), Scene, ListOrderedClip, ListOrderedGesture));
                }
            }
        }

        /// <summary>
        /// Takes the preview model from the first painter that has one for it. False when the scene has to load the file itself.
        /// </summary>
        private bool ReadPainterModel(SceneWorldModel WorldModel, string PreviewModelPath)
        {
            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                Animated3DModel PainterModel = ModelPainter.GetWorldModel(Content, PreviewModelPath);
                if (PainterModel != null)
                {
                    DicPainterModel.Add(WorldModel, PainterModel);
                    return true;
                }
            }

            return false;
        }

        private Animated3DModel GetPreviewModel(SceneWorldModel WorldModel, string PreviewModelPath)
        {
            if (DicPainterModel.TryGetValue(WorldModel, out Animated3DModel PainterModel))
            {
                return PainterModel;
            }

            return new Animated3DModel(Device, Content, Library.Read(PreviewModelPath));
        }

        private void LoadShadowModels(CinematicStageModel StageObject, List<SceneModelClip> ListOrderedClip, List<SceneGesture> ListOrderedGesture)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneShadow ShadowCue in SceneTimeline.ListShadow)
                {
                    string ShadowModelPath = GetContentPath(ShadowCue.ShadowModelPath);
                    if (ShadowCue.ModelName == StageObject.Placement.Name && !StageObject.DicShadowModelByPath.ContainsKey(ShadowCue.ShadowModelPath) && File.Exists(ShadowModelPath))
                    {
                        Animated3DModel ShadowModel = new Animated3DModel(Device, Content, Library.Read(ShadowModelPath));
                        StageObject.DicShadowModelByPath.Add(ShadowCue.ShadowModelPath, new CinematicStageModel(StageObject.Placement, ShadowModel, Scene, ListOrderedClip, ListOrderedGesture, false));
                    }
                }
            }
        }

        /// <summary>
        /// The character the world lends under that name. The scenes of a chain share it, so each one continues from where the last one left it.
        /// </summary>
        private CinematicWorldCharacter GetLentCharacter(string WorldName, List<CinematicWorldCharacter> ListLentCharacter)
        {
            foreach (CinematicWorldCharacter LentCharacter in ListLentCharacter)
            {
                if (LentCharacter.Name == WorldName)
                {
                    return LentCharacter;
                }
            }

            CinematicWorldCharacter NewLentCharacter = World.GetCharacter(WorldName);
            ListLentCharacter.Add(NewLentCharacter);
            return NewLentCharacter;
        }

        public void StartFromWorld()
        {
            foreach (CinematicStageModel StageObject in ListStageModel)
            {
                if (StageObject.WorldCharacter != null)
                {
                    StageObject.StartFromWorld();
                }
            }
        }

        public void TakeFromWorld()
        {
            foreach (CinematicStageModel StageObject in ListStageModel)
            {
                if (StageObject.WorldCharacter != null)
                {
                    StageObject.TakeFromWorld();
                }
            }
        }

        public void ReleaseToWorld()
        {
            foreach (CinematicStageModel StageObject in ListStageModel)
            {
                if (StageObject.WorldCharacter != null)
                {
                    StageObject.ReleaseToWorld();
                }
            }
        }

        private string GetContentPath(string AssetPath)
        {
            return ContentPaths.GetReadPath(Path.Combine(Content.RootDirectory, AssetPath));
        }

        public Texture2D GetTexture(string AssetPath)
        {
            Texture2D LoadedTexture;
            if (DicTextureByPath.TryGetValue(AssetPath, out LoadedTexture))
            {
                return LoadedTexture;
            }

            LoadedTexture = null;
            if (File.Exists(GetContentPath(AssetPath + ".xnb")))
            {
                LoadedTexture = Content.Load<Texture2D>(AssetPath);
            }

            DicTextureByPath.Add(AssetPath, LoadedTexture);
            return LoadedTexture;
        }

        public QuotePlayback GetDialogueAnimation(string AnimationPath)
        {
            if (!DicDialogueAnimationByPath.TryGetValue(AnimationPath, out QuotePlayback DialogueAnimation))
            {
                ReadDialogueAnimation(AnimationPath);
                DialogueAnimation = DicDialogueAnimationByPath[AnimationPath];
                DialogueAnimation.LoadResources(Device);
            }

            return DialogueAnimation;
        }

        /// <summary>
        /// The effect animation the cue plays, with what its tracks draw and play loaded; null when its file is missing.
        /// </summary>
        public WorldAnimation GetEffectAnimation(SceneAnimation PlayedCue)
        {
            SceneAnimation AnimationCue = PlayedCue.GetWrittenCue();
            if (DicEffectAnimationByCue.TryGetValue(AnimationCue, out WorldAnimation EffectAnimation))
            {
                if (DicEffectAnimationPathByCue[AnimationCue] == AnimationCue.AnimationPath)
                {
                    return EffectAnimation;
                }

                EffectAnimation.Unload();
                DicEffectAnimationByCue.Remove(AnimationCue);
                DicEffectAnimationPathByCue.Remove(AnimationCue);
            }

            ReadEffectAnimation(AnimationCue);
            if (DicEffectAnimationByCue.TryGetValue(AnimationCue, out EffectAnimation))
            {
                EffectAnimation.LoadResources(Device);
            }

            return EffectAnimation;
        }

        public void Dispose()
        {
            foreach (CinematicStageModel OwnedModel in ListStageModel)
            {
                if (OwnedModel.WorldCharacter == null && !DicPainterModel.ContainsValue(OwnedModel.DrawnModel))
                {
                    OwnedModel.DrawnModel.Dispose();
                }

                foreach (CinematicStageModel ShadowObject in OwnedModel.DicShadowModelByPath.Values)
                {
                    ShadowObject.DrawnModel.Dispose();
                }
            }

            foreach (QuotePlayback DialogueAnimation in DicDialogueAnimationByPath.Values)
            {
                DialogueAnimation.Unload();
            }

            foreach (WorldAnimation EffectAnimation in DicEffectAnimationByCue.Values)
            {
                EffectAnimation.Unload();
            }

            ListStageModel.Clear();
            DicDialogueAnimationByPath.Clear();
            DicTextureByPath.Clear();
            DicEffectAnimationByCue.Clear();
            DicEffectAnimationPathByCue.Clear();
        }
    }
}
