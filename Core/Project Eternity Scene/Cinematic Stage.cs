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
    /// is loaded when it is first asked for. The stage keeps its animations: a cue played again restarts the same one.
    /// </summary>
    public sealed class CinematicStage : IDisposable
    {
        public readonly CinematicScene Scene;
        public readonly SceneKeyIndex KeyIndex;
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

        public CinematicStage(CinematicScene Scene, string ScenePath, GraphicsDevice Device, ContentManager Content, Dictionary<string, Timeline> DicDialogueTimelineByType, string StoryPlayerModelPath, string StoryPlayerPortraitAnimationPath)
        {
            this.Scene = Scene;
            this.ScenePath = ScenePath;
            KeyIndex = new SceneKeyIndex(Scene);
            this.Device = Device;
            this.Content = Content;
            this.DicDialogueTimelineByType = DicDialogueTimelineByType;
            ListStageModel = new List<CinematicStageModel>();
            DicDialogueAnimationByPath = new Dictionary<string, QuotePlayback>(StringComparer.OrdinalIgnoreCase);
            DicTextureByPath = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            DicEffectAnimationByCue = new Dictionary<SceneAnimation, WorldAnimation>();
            DicEffectAnimationPathByCue = new Dictionary<SceneAnimation, string>();

            LoadModels(StoryPlayerModelPath);
            foreach (CinematicStageModel LoadedModel in ListStageModel)
            {
                if (LoadedModel.HasStoryPlayerModel)
                {
                    ShowsStoryPlayerModel = true;
                }
            }

            foreach (SceneOverlay OverlayCue in Scene.ListOverlay)
            {
                if (!string.IsNullOrEmpty(OverlayCue.TexturePath))
                {
                    GetTexture(OverlayCue.TexturePath);
                }
            }

            foreach (SceneTexture TextureCue in Scene.ListTexture)
            {
                if (!string.IsNullOrEmpty(TextureCue.TexturePath))
                {
                    GetTexture(TextureCue.TexturePath);
                }
            }

            foreach (SceneDialogue DialogueCue in Scene.ListDialogue)
            {
                if (DialogueCue.BoxAnimationPath.Length > 0)
                {
                    GetDialogueAnimation(DialogueCue.BoxAnimationPath);
                }

                foreach (SceneDialoguePage DialoguePage in DialogueCue.ListPage)
                {
                    string PortraitAnimationPath = GetPortraitAnimationPath(DialoguePage, StoryPlayerPortraitAnimationPath);

                    if (PortraitAnimationPath.Length > 0)
                    {
                        GetDialogueAnimation(PortraitAnimationPath);
                    }
                }
            }

            foreach (SceneAnimation AnimationCue in Scene.ListAnimation)
            {
                GetEffectAnimation(AnimationCue);
            }

            foreach (SceneVideo VideoCue in Scene.ListVideo)
            {
                if (!string.IsNullOrWhiteSpace(VideoCue.VideoPath))
                {
                    Content.Load<Video>(VideoCue.VideoPath);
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

        private void LoadModels(string StoryPlayerModelPath)
        {
            List<SceneModelClip> ListOrderedClip = new List<SceneModelClip>(Scene.ListModelClip);
            ListOrderedClip.Sort(CompareModelClipFrames);
            foreach (SceneModel ModelPlacement in Scene.ListModel)
            {
                bool HasStoryPlayerModel = ModelPlacement.UseStoryPlayerModel && !string.IsNullOrEmpty(StoryPlayerModelPath) && File.Exists(StoryPlayerModelPath);
                string ModelPath = StoryPlayerModelPath;
                if (!HasStoryPlayerModel)
                {
                    ModelPath = GetContentPath(ModelPlacement.ModelPath);
                }

                if (File.Exists(ModelPath))
                {
                    ListStageModel.Add(new CinematicStageModel(ModelPlacement, new Animated3DModel(Device, Content, ModelPath), ListOrderedClip, HasStoryPlayerModel));
                }
            }
        }

        private static int CompareModelClipFrames(SceneModelClip FirstClip, SceneModelClip SecondClip)
        {
            return FirstClip.Frame.CompareTo(SecondClip.Frame);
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
                DialogueAnimation = new QuotePlayback(Content, AnimationPath, Device, DicDialogueTimelineByType);
                DialogueAnimation.LoadResources(Device);
                DicDialogueAnimationByPath.Add(AnimationPath, DialogueAnimation);
            }

            return DialogueAnimation;
        }

        /// <summary>
        /// The effect animation the cue plays, with what its tracks draw and play loaded; null when its file is missing.
        /// </summary>
        public WorldAnimation GetEffectAnimation(SceneAnimation AnimationCue)
        {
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

            string AnimationPath = GetContentPath(AnimationCue.AnimationPath);
            if (string.IsNullOrEmpty(AnimationCue.AnimationPath) || !File.Exists(AnimationPath))
            {
                return null;
            }

            EffectAnimation = new WorldAnimation(AnimationPath, Content);
            EffectAnimation.LoadResources(Device);
            DicEffectAnimationByCue.Add(AnimationCue, EffectAnimation);
            DicEffectAnimationPathByCue.Add(AnimationCue, AnimationCue.AnimationPath);
            return EffectAnimation;
        }

        public void Dispose()
        {
            foreach (CinematicStageModel OwnedModel in ListStageModel)
            {
                OwnedModel.Model.Dispose();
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
