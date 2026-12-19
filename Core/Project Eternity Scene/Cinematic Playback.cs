using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using FMOD;
using ProjectEternity.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.Core.Scene
{
    public sealed class CinematicPlayback : IDisposable
    {
        private sealed class LightingGroupSample
        {
            public readonly ScenePointLight[] ArrayPointLightCue;
            public readonly Vector3[] ArrayPointLightPosition;
            public SceneLight DirectionalLightCue;
            public float LightWeight = 1;
            public SceneLighting Lighting;

            public LightingGroupSample()
            {
                ArrayPointLightCue = new ScenePointLight[ScenePointLight.SlotCount];
                ArrayPointLightPosition = new Vector3[ScenePointLight.SlotCount];
                Lighting = SceneLighting.Unlit;
            }
        }

        private const int OverlayCanvasWidth = 1280;
        private const int OverlayCanvasHeight = 720;
        // The scene the playback starts with, then each scene it chains to, loaded before the first one plays.
        private readonly List<CinematicStage> ListStage;
        private CinematicStage Stage;
        private CinematicScene Scene;
        private readonly CinematicAudio Audio;
        private readonly string StoryPlayerName;
        private readonly string StoryPlayerModelPath;
        private readonly string StoryPlayerPortraitAnimationPath;
        private readonly ContentManager Content;
        private readonly GraphicsDevice Device;
        private readonly AlphaTestEffect ModelEffect;
        private readonly AnimatedModelDrawBatch ModelDrawBatch;
        private readonly Texture2D FadeTexture;
        private readonly Dictionary<string, SceneOverlay> DicVisibleOverlay;
        private readonly List<SceneOverlay> ListVisibleOverlay;
        private readonly ScenePointLight[] ArraySampledPointLight;
        private readonly Dictionary<string, LightingGroupSample> DicLightingGroup;
        private readonly Dictionary<SceneAnimation, WorldAnimation> DicPlayingAnimation;
        private readonly Dictionary<string, Timeline> DicDialogueTimelineByType;
        private SceneDialogue ActiveDialogue;
        private int DialoguePageIndex;
        private int DialogueStartupUpdates;
        private bool DialogueCanReveal;
        private double DialogueRevealFrames;
        private FMODSound PlayingVoice;
        private QuotePlayback BoxAnimation;
        private string LoadedBoxAnimationPath = "";
        private QuotePlayback PortraitAnimation;
        private string LoadedPortraitAnimationPath = "";
        private double VoiceDelayFrames;
        private bool VoicePending;

        private SceneDialoguePage DialoguePage => ActiveDialogue.ListPage[DialoguePageIndex];
        private double FullDialogueRevealFrames => DialoguePage.Text.Length * Convert.ToDouble(ActiveDialogue.RevealFramesPerCharacter);
        private double FrameRemainder;
        private double IdleSeconds;
        private double DialogueHoldFrames;
        private double DialogueCursorFrames;
        private int[] ArrayDialogueHoldFramesAtCue;
        private double FadeWaitFrames;
        private SceneFade ClosingFade;
        private VideoPlayer ScenePlayer;
        private Video PlayingVideo;
        private SceneVideo PlayingVideoCue;
        private bool VideoFrameHeld;
        private TimeSpan VideoStartPosition;

        public int Frame { get; private set; }
        public string PlayingScenePath { get; private set; } = string.Empty;
        // The scene being played: the one the playback was given, or one it chained to.
        public CinematicScene PlayingScene => Scene;
        public bool WaitingForConfirm { get; private set; }
        public bool Finished { get; private set; }
        // A scrubbed video starts playing to decode its frame, then pauses on it when Draw receives it.
        public bool WaitingForVideoFrame => PlayingVideoCue != null && VideoFrameHeld && ScenePlayer.State == MediaState.Playing;
        public bool IsPlayingVideo => PlayingVideo != null;
        public string PendingSignal { get; private set; } = "";
        public event EventHandler SignalRequested;

        public CinematicPlayback(CinematicScene Scene, GraphicsDevice Device, ContentManager Content, string StoryPlayerName = "", string StoryPlayerModelPath = "", string StoryPlayerPortraitAnimationPath = "")
        {
            this.StoryPlayerName = StoryPlayerName;
            this.StoryPlayerModelPath = StoryPlayerModelPath;
            this.StoryPlayerPortraitAnimationPath = StoryPlayerPortraitAnimationPath;
            Audio = new CinematicAudio(Content.RootDirectory);
            this.Device = Device;
            this.Content = Content;
            ModelEffect = new AlphaTestEffect(Device);
            ModelDrawBatch = new AnimatedModelDrawBatch(Device);
            FadeTexture = Content.Load<Texture2D>("Pixel");
            DicVisibleOverlay = new Dictionary<string, SceneOverlay>(StringComparer.Ordinal);
            ListVisibleOverlay = new List<SceneOverlay>();
            ArraySampledPointLight = new ScenePointLight[ScenePointLight.SlotCount];
            DicLightingGroup = new Dictionary<string, LightingGroupSample>(StringComparer.Ordinal);
            DicPlayingAnimation = new Dictionary<SceneAnimation, WorldAnimation>();
            ListStage = new List<CinematicStage>();
            DicDialogueTimelineByType = AnimationClass.LoadAllTimelines();
            foreach (KeyValuePair<string, Timeline> OwnedTimeline in AnimationClass.LoadAllTimelines(this))
            {
                DicDialogueTimelineByType[OwnedTimeline.Key] = OwnedTimeline.Value;
            }

            ListStage.Add(new CinematicStage(Scene, string.Empty, Device, Content, DicDialogueTimelineByType, StoryPlayerModelPath, StoryPlayerPortraitAnimationPath));
            Audio.LoadSounds(Scene);
            for (int S = 0; S < ListStage.Count; S++)
            {
                string NextScenePath = ListStage[S].Scene.NextScene.ScenePath;
                if (!string.IsNullOrEmpty(NextScenePath) && GetLoadedStage(NextScenePath) == null)
                {
                    ListStage.Add(LoadChainedStage(NextScenePath));
                }
            }

            SetStage(ListStage[0]);
        }

        private CinematicStage LoadChainedStage(string ScenePath)
        {
            CinematicScene ChainedScene = new CinematicScene(GetContentPath(ScenePath));
            Audio.LoadSounds(ChainedScene);
            return new CinematicStage(ChainedScene, ScenePath, Device, Content, DicDialogueTimelineByType, StoryPlayerModelPath, StoryPlayerPortraitAnimationPath);
        }

        private CinematicStage GetLoadedStage(string ScenePath)
        {
            foreach (CinematicStage LoadedStage in ListStage)
            {
                if (LoadedStage.ScenePath == ScenePath)
                {
                    return LoadedStage;
                }
            }

            return null;
        }

        private void SetStage(CinematicStage NextStage)
        {
            Stage = NextStage;
            Scene = NextStage.Scene;
            PlayingScenePath = NextStage.ScenePath;
            ArrayDialogueHoldFramesAtCue = new int[Math.Max(0, Scene.FrameCount)];
        }

        private string GetContentPath(string AssetPath)
        {
            return ContentPaths.GetReadPath(Path.Combine(Content.RootDirectory, AssetPath));
        }

        public void PlayFrom(int StartFrame)
        {
            ResetToFirstScene();
            SetFrame(StartFrame);
            Audio.PlayMusicAtFrame(Scene.ListAudio, Frame);
            Audio.PlaySoundsAtFrame(Scene.ListAudio, Frame);
            StartFramePlayback();
        }

        private void StartFramePlayback()
        {
            StartVideoAtFrame(false);
            Audio.PlayCues(Scene.ListAudio, Frame);
            BeginDialogueAtFrame();
            if (ActiveDialogue == null)
            {
                ActiveDialogue = FindDialogueAtFrame(false);
                if (ActiveDialogue != null)
                {
                    UpdateTimedDialogue(true);
                }
            }
            BeginSignalAtFrame();
            UpdateAnimations(true);
        }

        public void ScrubTo(int TargetFrame)
        {
            ResetToFirstScene();
            SetFrame(TargetFrame);
            StartVideoAtFrame(true);
            ActiveDialogue = FindDialogueAtFrame(true);
            if (ActiveDialogue != null)
            {
                if (ActiveDialogue.WaitForConfirm)
                {
                    DialoguePageIndex = 0;
                }
                else
                {
                    UpdateTimedDialogue(false);
                }
                DialogueRevealFrames = FullDialogueRevealFrames;
            }
            LoadDialogueAnimations();
            UpdateAnimations(false);
        }

        private void ResetToFirstScene()
        {
            Audio.StopAll();
            if (Stage != ListStage[0])
            {
                ClearStage();
                SetStage(ListStage[0]);
            }
        }

        private bool PlayNextScene()
        {
            if (string.IsNullOrEmpty(Scene.NextScene.ScenePath))
            {
                return false;
            }

            // An editor can name another scene after the chain was loaded; that one loads when it is reached.
            CinematicStage NextStage = GetLoadedStage(Scene.NextScene.ScenePath);
            if (NextStage == null)
            {
                NextStage = LoadChainedStage(Scene.NextScene.ScenePath);
                ListStage.Add(NextStage);
            }

            ClearStage();
            SetStage(NextStage);
            SetFrame(0);
            StartFramePlayback();
            return true;
        }

        private void SetFrame(int TargetFrame)
        {
            ClosingFade = null;
            StopVoice();
            ClearAnimations();
            Frame = Math.Clamp(TargetFrame, 0, Math.Max(0, Scene.FrameCount - 1));
            FrameRemainder = 0;
            FadeWaitFrames = 0;
            PendingSignal = string.Empty;
            IdleSeconds = Frame / Timeline.FramesPerSeconds;
            DialogueHoldFrames = 0;
            Array.Clear(ArrayDialogueHoldFramesAtCue, 0, ArrayDialogueHoldFramesAtCue.Length);
            WaitingForConfirm = false;
            Finished = Scene.FrameCount <= 0;
            ActiveDialogue = null;
            DialoguePageIndex = -1;
            LoadDialogueAnimations();
        }

        private SceneDialogue FindDialogueAtFrame(bool IncludeWaitingDialogue)
        {
            SceneDialogue LatestDialogue = null;
            foreach (SceneDialogue Subtitle in Scene.ListDialogue)
            {
                if (Subtitle.ListPage.Count > 0 && Subtitle.Frame <= Frame && Frame - Subtitle.Frame < Math.Max(1, Subtitle.Duration)
                    && (IncludeWaitingDialogue || !Subtitle.WaitForConfirm) && (LatestDialogue == null || Subtitle.Frame >= LatestDialogue.Frame))
                {
                    LatestDialogue = Subtitle;
                }
            }

            return LatestDialogue;
        }

        public void Update(double ElapsedSeconds, bool ConfirmPressed, bool ConfirmHeld = false)
        {
            Audio.Update(ElapsedSeconds);
            UpdateDialogueAnimations(ElapsedSeconds);
            UpdateCustomEvents(ElapsedSeconds);
            HoldVideoWithSceneClock(WaitingForConfirm || !string.IsNullOrEmpty(PendingSignal));
            if (ClosingFade == null)
            {
                IdleSeconds += ElapsedSeconds;
            }
            if (WaitingForConfirm || !string.IsNullOrEmpty(PendingSignal))
            {
                FadeWaitFrames += ElapsedSeconds * Timeline.FramesPerSeconds;
            }

            if (WaitingForConfirm)
            {
                DialogueHoldFrames += ElapsedSeconds * Timeline.FramesPerSeconds;
                DialogueCursorFrames += ElapsedSeconds * Timeline.FramesPerSeconds;
                UpdateDialogueVoice(ElapsedSeconds);
                UpdateWaitingDialogue(ElapsedSeconds, ConfirmPressed, ConfirmHeld);
                return;
            }

            DialogueCursorFrames = 0;

            if (!string.IsNullOrEmpty(PendingSignal))
            {
                return;
            }

            FrameRemainder += ElapsedSeconds * Timeline.FramesPerSeconds;
            while (FrameRemainder >= 1 && !WaitingForConfirm && string.IsNullOrEmpty(PendingSignal) && !Finished)
            {
                FrameRemainder--;
                if (Frame + 1 >= Scene.FrameCount)
                {
                    if (ClosingFade == null)
                    {
                        EndDialogue();
                        if (PlayNextScene())
                        {
                            return;
                        }

                        Audio.StopAll();
                        ClosingFade = GetScreenFade(Frame);
                    }

                    if (ClosingFade != null)
                    {
                        double FadeElapsedFrames = Frame - ClosingFade.Frame + FadeWaitFrames;
                        if (FadeElapsedFrames < ClosingFade.Duration)
                        {
                            FadeWaitFrames++;
                            if (FadeElapsedFrames + 1 >= ClosingFade.Duration)
                            {
                                // Draw the completed fade before the screen hands control back.
                                FrameRemainder = 0;
                                return;
                            }

                            continue;
                        }
                    }

                    Finished = true;
                    return;
                }

                if (ActiveDialogue != null)
                {
                    UpdateDialogueVoice(1d / Timeline.FramesPerSeconds);
                }

                Frame++;
                // Cue times stay on the scene clock. Clip sampling includes time spent in dialogue.
                DialogueHoldFrames = Math.Floor(DialogueHoldFrames);
                ArrayDialogueHoldFramesAtCue[Frame] = Convert.ToInt32(DialogueHoldFrames);
                if (GetVideoCue(Frame) != PlayingVideoCue)
                {
                    StartVideoAtFrame(false);
                }
                Audio.PlayCues(Scene.ListAudio, Frame);
                foreach (SceneFade FadeCue in Scene.ListFade)
                {
                    if (FadeCue.Frame == Frame)
                    {
                        FadeWaitFrames = 0;
                        break;
                    }
                }

                BeginDialogueAtFrame();
                if (ActiveDialogue != null && !WaitingForConfirm && ActiveDialogue.Frame < Frame)
                {
                    UpdateTimedDialogue(true);
                }

                BeginSignalAtFrame();
                UpdateAnimations(true);
                if (WaitingForConfirm || !string.IsNullOrEmpty(PendingSignal))
                {
                    FrameRemainder = 0;
                }
            }
        }

        private SceneVideo GetVideoCue(int TargetFrame)
        {
            SceneVideo LatestCue = null;
            foreach (SceneVideo VideoCue in Scene.ListVideo)
            {
                if (VideoCue.Frame <= TargetFrame && (LatestCue == null || VideoCue.Frame >= LatestCue.Frame))
                {
                    LatestCue = VideoCue;
                }
            }

            return LatestCue;
        }

        private void StartVideoAtFrame(bool HoldFrame)
        {
            SceneVideo VideoCue = GetVideoCue(Frame);
            if (VideoCue == null || string.IsNullOrWhiteSpace(VideoCue.VideoPath))
            {
                StopVideo();
                return;
            }

            Video CueVideo = Content.Load<Video>(VideoCue.VideoPath);
            TimeSpan StartPosition = TimeSpan.FromSeconds((Frame - VideoCue.Frame) / Timeline.FramesPerSeconds);
            if (StartPosition >= CueVideo.Duration)
            {
                StopVideo();
                // The cue stays current so the frame loop does not start the ended video again.
                PlayingVideoCue = VideoCue;
                return;
            }

            if (ScenePlayer == null)
            {
                ScenePlayer = new VideoPlayer(Device);
            }

            PlayingVideo = CueVideo;
            PlayingVideoCue = VideoCue;
            VideoFrameHeld = HoldFrame;
            VideoStartPosition = StartPosition;
            // A held frame is decoded silently; the soundtrack only plays with the scene.
            if (HoldFrame)
            {
                ScenePlayer.Volume = 0;
            }
            else
            {
                ScenePlayer.Volume = VideoCue.Volume;
            }

            ScenePlayer.Play(PlayingVideo, StartPosition);
        }

        /// <summary>
        /// Moves the scene to the frame where the playing video ends, or to the next scene when the video ends this one.
        /// </summary>
        public void SkipVideo()
        {
            int VideoEndFrame = PlayingVideoCue.Frame + Convert.ToInt32(Math.Ceiling(PlayingVideo.Duration.TotalSeconds * Timeline.FramesPerSeconds));
            StopVideo();
            if (VideoEndFrame >= Scene.FrameCount - 1)
            {
                EndDialogue();
                if (PlayNextScene())
                {
                    return;
                }

                Audio.StopAll();
                Finished = true;
                return;
            }

            // The sounds started under the video end with it; the music the scene has at the end frame plays from there.
            Audio.StopAll();
            SetFrame(VideoEndFrame);
            Audio.PlayMusicAtFrame(Scene.ListAudio, Frame);
            StartFramePlayback();
        }

        private void HoldVideoWithSceneClock(bool SceneClockHeld)
        {
            if (PlayingVideo == null || VideoFrameHeld)
            {
                return;
            }

            MediaState VideoState = ScenePlayer.State;
            if (SceneClockHeld && VideoState == MediaState.Playing)
            {
                ScenePlayer.Pause();
            }
            else if (!SceneClockHeld && VideoState == MediaState.Paused)
            {
                ScenePlayer.Resume();
            }
        }

        private void StopVideo()
        {
            if (PlayingVideo != null && ScenePlayer.State != MediaState.Stopped)
            {
                ScenePlayer.Stop();
            }

            PlayingVideo = null;
            PlayingVideoCue = null;
            VideoFrameHeld = false;
        }

        public void CompleteSignal(string SignalName)
        {
            if (PendingSignal == SignalName)
            {
                PendingSignal = string.Empty;
            }
        }

        private void BeginSignalAtFrame()
        {
            foreach (SceneSignalWait SignalCue in Scene.ListSignalWait)
            {
                if (SignalCue.Frame == Frame && !string.IsNullOrEmpty(SignalCue.SignalName))
                {
                    PendingSignal = SignalCue.SignalName;
                    if (SignalRequested != null)
                    {
                        SignalRequested(this, EventArgs.Empty);
                    }

                    return;
                }
            }
        }

        private void BeginDialogueAtFrame()
        {
            foreach (SceneDialogue DialogueCue in Scene.ListDialogue)
            {
                if (DialogueCue.Frame == Frame && DialogueCue.ListPage.Count > 0)
                {
                    ActiveDialogue = DialogueCue;
                    WaitingForConfirm = DialogueCue.WaitForConfirm;
                    DialogueStartupUpdates = 0;
                    DialogueCanReveal = false;
                    ShowDialoguePage(0, true);
                    return;
                }
            }
        }

        private void ShowDialoguePage(int PageIndex, bool PlayVoice)
        {
            StopVoice();
            DialoguePageIndex = PageIndex;
            DialogueRevealFrames = 0;
            LoadDialogueAnimations();
            if (PlayVoice && !string.IsNullOrEmpty(DialoguePage.VoicePath))
            {
                PlayingVoice = Audio.CreatePlayableSound(DialoguePage.VoicePath);
                if (PlayingVoice != null)
                {
                    VoiceDelayFrames = DialoguePage.VoiceDelay;
                    if (VoiceDelayFrames == 0)
                    {
                        StartDialogueVoice();
                    }
                    else
                    {
                        VoicePending = true;
                    }
                }
            }
        }

        private void StartDialogueVoice()
        {
            VoicePending = false;
            PlayingVoice.SetLoop(false);
            PlayingVoice.Play(DialoguePage.VoiceVolume);
        }

        private void UpdateDialogueVoice(double ElapsedSeconds)
        {
            if (VoicePending)
            {
                VoiceDelayFrames -= ElapsedSeconds * Timeline.FramesPerSeconds;
                if (VoiceDelayFrames < 0)
                {
                    StartDialogueVoice();
                }
            }
        }

        private void UpdateWaitingDialogue(double ElapsedSeconds, bool ConfirmPressed, bool ConfirmHeld)
        {
            if (!DialogueCanReveal)
            {
                DialogueStartupUpdates = Math.Min(ActiveDialogue.OpeningDelay, DialogueStartupUpdates + 1);
                DialogueCanReveal = DialogueStartupUpdates == ActiveDialogue.OpeningDelay && !ConfirmHeld && !ConfirmPressed;
                return;
            }

            if (ConfirmPressed)
            {
                Audio.PlaySound(ActiveDialogue.ConfirmSoundPath, ActiveDialogue.ConfirmSoundVolume);
                if (DialogueRevealFrames < FullDialogueRevealFrames)
                {
                    DialogueRevealFrames = FullDialogueRevealFrames;
                }
                else if (DialoguePageIndex + 1 < ActiveDialogue.ListPage.Count)
                {
                    ShowDialoguePage(DialoguePageIndex + 1, true);
                }
                else
                {
                    EndDialogue();
                }
            }
            else
            {
                DialogueRevealFrames = Math.Min(FullDialogueRevealFrames, DialogueRevealFrames + ElapsedSeconds * Timeline.FramesPerSeconds);
            }
        }

        private void UpdateTimedDialogue(bool PlayVoice)
        {
            int ElapsedFrames = Frame - ActiveDialogue.Frame;
            int Duration = Math.Max(1, ActiveDialogue.Duration);
            if (ElapsedFrames >= Duration)
            {
                EndDialogue();
                return;
            }

            int PageCount = ActiveDialogue.ListPage.Count;
            int PageIndex = Convert.ToInt32(Convert.ToInt64(ElapsedFrames) * PageCount / Duration);
            if (DialoguePageIndex != PageIndex)
            {
                ShowDialoguePage(PageIndex, PlayVoice);
            }

            long PageStartFrame = (Convert.ToInt64(PageIndex) * Duration + PageCount - 1) / PageCount;
            DialogueRevealFrames = ElapsedFrames - PageStartFrame;
        }

        private void EndDialogue()
        {
            StopVoice();
            WaitingForConfirm = false;
            ActiveDialogue = null;
            DialoguePageIndex = -1;
            LoadDialogueAnimations();
        }

        private void StopVoice()
        {
            if (PlayingVoice != null)
            {
                PlayingVoice.Stop();
                SoundSystem.ReleaseSound(PlayingVoice);
                PlayingVoice = null;
            }

            VoicePending = false;
        }

        private void UpdateAnimations(bool PlaySounds)
        {
            foreach (SceneAnimation AnimationCue in Scene.ListAnimation)
            {
                if (AnimationCue.Frame > Frame || string.IsNullOrEmpty(AnimationCue.AnimationPath))
                {
                    continue;
                }

                if (AnimationCue.StopFrame >= 0 && Frame >= AnimationCue.StopFrame)
                {
                    if (DicPlayingAnimation.Remove(AnimationCue, out WorldAnimation StoppedAnimation))
                    {
                        StoppedAnimation.StopActiveSounds();
                    }

                    continue;
                }

                double AnimationSeconds = (Frame - AnimationCue.Frame) / Timeline.FramesPerSeconds;
                if (!DicPlayingAnimation.TryGetValue(AnimationCue, out WorldAnimation PlayingAnimation))
                {
                    PlayingAnimation = Stage.GetEffectAnimation(AnimationCue);
                    if (PlayingAnimation == null)
                    {
                        continue;
                    }

                    PlayingAnimation.Restart();

                    if (Frame > AnimationCue.Frame)
                    {
                        PlayingAnimation.PlaySounds = false;
                        PlayingAnimation.AdvanceTo((Frame - AnimationCue.Frame - 1) / Timeline.FramesPerSeconds);
                    }

                    DicPlayingAnimation.Add(AnimationCue, PlayingAnimation);
                }

                if (AnimationSeconds < PlayingAnimation.Duration)
                {
                    PlayingAnimation.PlaySounds = PlaySounds;
                    PlayingAnimation.AdvanceTo(AnimationSeconds);
                }
                else
                {
                    PlayingAnimation.StopActiveSounds();
                }
            }
        }

        private void ClearAnimations()
        {
            foreach (WorldAnimation PlayingAnimation in DicPlayingAnimation.Values)
            {
                PlayingAnimation.StopActiveSounds();
            }

            DicPlayingAnimation.Clear();
        }

        public void Draw(CustomSpriteBatch g, Rectangle Canvas)
        {
            g.End();
            Device.Clear(Color.Black);
            float FadeSampleFrame = Frame + Convert.ToSingle(Math.Min(FrameRemainder, 1));
            float SampleFrame = FadeSampleFrame;
            if (ClosingFade != null)
            {
                SampleFrame = Frame;
            }
            SceneCameraCut CameraCut = Scene.GetCameraCut(SampleFrame);
            if (CameraCut != null)
            {
                Vector3 Eye = Stage.KeyIndex.GetCameraPosition(CameraCut.CameraName, SampleFrame);
                Vector3 LookAt = Stage.KeyIndex.GetCameraTarget(CameraCut.CameraName, SampleFrame);
                float FieldOfView = Stage.KeyIndex.GetCameraFieldOfView(CameraCut.CameraName, SampleFrame);

                ApplyCameraShake(SampleFrame, ref Eye, ref LookAt);
                if (Vector3.DistanceSquared(Eye, LookAt) < 0.0001f)
                {
                    Eye += Vector3.Backward;
                }

                Vector3 CameraUp = Vector3.Up;
                if (Math.Abs(Vector3.Dot(Vector3.Normalize(Eye - LookAt), CameraUp)) > 0.999f)
                {
                    CameraUp = Vector3.Backward;
                }

                Matrix View = Matrix.CreateLookAt(Eye, LookAt, CameraUp);
                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(Math.Clamp(FieldOfView, 10, 120)), Canvas.Width / (float)Canvas.Height, 0.02f, 5000);
                bool SceneFogEnabled = Scene.Fog.Enabled && Scene.Fog.HasValidDistances();
                if (SceneFogEnabled)
                {
                    ModelEffect.FogStart = Scene.Fog.StartDistance;
                    ModelEffect.FogEnd = Scene.Fog.EndDistance;
                    ModelEffect.FogColor = Vector3.Clamp(CinematicScene.ReadVector(Scene.Fog.Color, new Vector3(0.6f, 0.65f, 0.7f)), Vector3.Zero, Vector3.One);
                }

                SceneTransparency ActiveTransparency = GetTransparencyCue(SampleFrame);
                if (ActiveTransparency != null)
                {
                    ModelDrawBatch.Begin(View, Projection, ActiveTransparency.TransparencyMode);
                }

                foreach (CinematicStageModel VisibleModel in Stage.ListStageModel)
                {
                    ModelEffect.FogEnabled = SceneFogEnabled && ModelReceivesFog(VisibleModel.Placement.Name, SampleFrame);
                    DrawModel(VisibleModel, SampleFrame, View, Projection, ActiveTransparency != null);
                }

                if (ActiveTransparency != null)
                {
                    DrawStageAnimations(View, Projection, SampleFrame, ModelDrawBatch, false);
                    ModelDrawBatch.Draw();
                }

                DrawStageAnimations(View, Projection, SampleFrame, null, ActiveTransparency != null);
            }

            if (PlayingVideo != null)
            {
                DrawVideo(g, Canvas);
            }

            if (Scene.ListOverlay.Count != 0)
            {
                DrawOverlays(g, Canvas, SampleFrame);
            }

            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            DrawCustomEvents(g);
            DrawDialogue(g, Canvas);

            DrawScreenFade(g, Canvas, FadeSampleFrame);
        }

        private void DrawOverlays(CustomSpriteBatch g, Rectangle Canvas, float SampleFrame)
        {
            DicVisibleOverlay.Clear();
            foreach (SceneOverlay OverlayCue in Scene.ListOverlay)
            {
                if (OverlayCue.Frame <= SampleFrame && (!DicVisibleOverlay.TryGetValue(OverlayCue.Name, out SceneOverlay PreviousPlacement) || OverlayCue.Frame >= PreviousPlacement.Frame))
                {
                    DicVisibleOverlay[OverlayCue.Name] = OverlayCue;
                }
            }

            ListVisibleOverlay.Clear();
            foreach (SceneOverlay OverlayPlacement in DicVisibleOverlay.Values)
            {
                if (!string.IsNullOrWhiteSpace(OverlayPlacement.TexturePath))
                {
                    ListVisibleOverlay.Add(OverlayPlacement);
                }
            }

            if (ListVisibleOverlay.Count == 0)
            {
                return;
            }

            ListVisibleOverlay.Sort(CompareOverlayLayers);
            float CanvasScale = Math.Min(Canvas.Width / (float)OverlayCanvasWidth, Canvas.Height / (float)OverlayCanvasHeight);
            float CanvasLeft = Canvas.X + (Canvas.Width - OverlayCanvasWidth * CanvasScale) / 2;
            float CanvasTop = Canvas.Y + (Canvas.Height - OverlayCanvasHeight * CanvasScale) / 2;
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            foreach (SceneOverlay OverlayPlacement in ListVisibleOverlay)
            {
                Scene.SampleOpacity(OverlayPlacement.Name, SampleFrame, out float OverlayOpacity);
                if (OverlayOpacity == 0)
                {
                    continue;
                }

                Texture2D OverlayImage = Stage.GetTexture(OverlayPlacement.TexturePath);
                if (OverlayImage != null)
                {
                    int ImageLeft = Convert.ToInt32(CanvasLeft + (OverlayPlacement.CenterX - OverlayPlacement.Width / 2f) * CanvasScale);
                    int ImageTop = Convert.ToInt32(CanvasTop + (OverlayPlacement.CenterY - OverlayPlacement.Height / 2f) * CanvasScale);
                    int ImageRight = Convert.ToInt32(CanvasLeft + (OverlayPlacement.CenterX + OverlayPlacement.Width / 2f) * CanvasScale);
                    int ImageBottom = Convert.ToInt32(CanvasTop + (OverlayPlacement.CenterY + OverlayPlacement.Height / 2f) * CanvasScale);
                    g.Draw(OverlayImage, new Rectangle(ImageLeft, ImageTop, ImageRight - ImageLeft, ImageBottom - ImageTop), Color.White * OverlayOpacity);
                }
            }
            g.End();
        }

        private void DrawVideo(CustomSpriteBatch g, Rectangle Canvas)
        {
            TimeSpan FramePosition = ScenePlayer.LatestFramePosition;
            if (FramePosition < TimeSpan.Zero)
            {
                return;
            }

            if (VideoFrameHeld && FramePosition >= VideoStartPosition && ScenePlayer.State == MediaState.Playing)
            {
                ScenePlayer.Pause();
            }

            Texture2D VideoFrame = ScenePlayer.GetTexture();
            float CanvasScale = Math.Min(Canvas.Width / (float)OverlayCanvasWidth, Canvas.Height / (float)OverlayCanvasHeight);
            float CanvasLeft = Canvas.X + (Canvas.Width - OverlayCanvasWidth * CanvasScale) / 2;
            float CanvasTop = Canvas.Y + (Canvas.Height - OverlayCanvasHeight * CanvasScale) / 2;
            int VideoLeft = Convert.ToInt32(CanvasLeft + (PlayingVideoCue.CenterX - PlayingVideoCue.Width / 2f) * CanvasScale);
            int VideoTop = Convert.ToInt32(CanvasTop + (PlayingVideoCue.CenterY - PlayingVideoCue.Height / 2f) * CanvasScale);
            int VideoRight = Convert.ToInt32(CanvasLeft + (PlayingVideoCue.CenterX + PlayingVideoCue.Width / 2f) * CanvasScale);
            int VideoBottom = Convert.ToInt32(CanvasTop + (PlayingVideoCue.CenterY + PlayingVideoCue.Height / 2f) * CanvasScale);
            g.Begin(SpriteSortMode.Deferred, BlendState.Opaque);
            g.Draw(VideoFrame, new Rectangle(VideoLeft, VideoTop, VideoRight - VideoLeft, VideoBottom - VideoTop), Color.White);
            g.End();
        }

        private static int CompareOverlayLayers(SceneOverlay FirstOverlay, SceneOverlay SecondOverlay)
        {
            int LayerComparison = FirstOverlay.Layer.CompareTo(SecondOverlay.Layer);
            if (LayerComparison == 0)
            {
                return string.CompareOrdinal(FirstOverlay.Name, SecondOverlay.Name);
            }

            return LayerComparison;
        }

        private void DrawStageAnimations(Matrix View, Matrix Projection, float SampleFrame, AnimatedModelDrawBatch DrawBatch, bool SkipQueuedModels)
        {
            foreach (KeyValuePair<SceneAnimation, WorldAnimation> PlayingAnimation in DicPlayingAnimation)
            {
                SceneAnimation AnimationCue = PlayingAnimation.Key;
                double AnimationSeconds = (Frame - AnimationCue.Frame) / Timeline.FramesPerSeconds;
                if (AnimationSeconds < PlayingAnimation.Value.Duration)
                {
                    Scene.SampleOpacity(AnimationCue.Name, SampleFrame, out float Opacity);
                    if (Opacity == 0)
                    {
                        continue;
                    }

                    Vector3 InitialPosition = CinematicScene.ReadVector(AnimationCue.PositionText, Vector3.Zero);
                    Matrix World = GetObjectTransform(AnimationCue.Name, InitialPosition, Quaternion.Identity, Vector3.One, SampleFrame);
                    SceneLighting AnimationLighting = GetGroupLighting(AnimationCue.LightingGroup, SampleFrame);
                    if (DrawBatch != null)
                    {
                        PlayingAnimation.Value.QueueModels(Device, World, View, Projection, AnimationLighting, DrawBatch, Opacity);
                    }
                    else
                    {
                        PlayingAnimation.Value.Draw(Device, World, View, Projection, AnimationLighting, SkipQueuedModels, Opacity);
                    }
                }
            }
        }

        private SceneFade GetScreenFade(float SampleFrame)
        {
            SceneFade ActiveFade = null;
            foreach (SceneFade FadeCue in Scene.ListFade)
            {
                if (FadeCue.Frame <= SampleFrame && (ActiveFade == null || FadeCue.Frame >= ActiveFade.Frame))
                {
                    ActiveFade = FadeCue;
                }
            }

            return ActiveFade;
        }

        private void DrawScreenFade(CustomSpriteBatch g, Rectangle Canvas, float SampleFrame)
        {
            SceneFade ActiveFade = GetScreenFade(SampleFrame);
            if (ActiveFade == null || ActiveFade.Duration <= 0)
            {
                return;
            }

            float FadeProgress = Math.Clamp(Convert.ToSingle((SampleFrame - ActiveFade.Frame + FadeWaitFrames) / ActiveFade.Duration), 0, 1);
            bool FadeFromColor = ActiveFade.Fade == SceneFade.FadeStyles.FromBlack || ActiveFade.Fade == SceneFade.FadeStyles.FromWhite;
            bool FadeWithWhite = ActiveFade.Fade == SceneFade.FadeStyles.FromWhite || ActiveFade.Fade == SceneFade.FadeStyles.ToWhite;
            Color FadeColor = Color.Black;
            if (FadeWithWhite)
            {
                FadeColor = Color.White;
            }

            float Opacity = FadeProgress;
            if (FadeFromColor)
            {
                Opacity = 1 - FadeProgress;
            }

            if (Opacity > 0)
            {
                g.End();
                g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
                g.Draw(FadeTexture, Canvas, FadeColor * Opacity);
                g.End();
                g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            }
        }

        private void ApplyCameraShake(float SampleFrame, ref Vector3 Eye, ref Vector3 LookAt)
        {
            SceneShake ActiveShake = null;
            foreach (SceneShake ShakeCue in Scene.ListShake)
            {
                if (ShakeCue.Frame <= SampleFrame && (ActiveShake == null || ShakeCue.Frame >= ActiveShake.Frame))
                {
                    ActiveShake = ShakeCue;
                }
            }

            if (ActiveShake == null || ActiveShake.Duration == 0)
            {
                return;
            }

            float Strength = ActiveShake.Strength;
            if (ActiveShake.Duration > 0)
            {
                int EndFrame = ActiveShake.Frame + ActiveShake.Duration;
                Strength *= Math.Max(0, (EndFrame - SampleFrame) / ActiveShake.Duration);
            }

            // Sampling by frame keeps the camera path reproducible when scrubbing.
            int Seed = Convert.ToInt32(Math.Floor(SampleFrame)) * 7;
            Random ShakeRandom = new Random(Seed);
            Eye += GetShakeOffset(ShakeRandom, Strength);
            LookAt += GetShakeOffset(ShakeRandom, Strength);
        }

        private static Vector3 GetShakeOffset(Random ShakeRandom, float Strength)
        {
            return new Vector3(Convert.ToSingle(ShakeRandom.NextDouble() * 2 - 1), Convert.ToSingle(ShakeRandom.NextDouble() * 2 - 1),
                Convert.ToSingle(ShakeRandom.NextDouble() * 2 - 1)) * Strength;
        }

        private SceneTransparency GetTransparencyCue(float Frame)
        {
            SceneTransparency ActiveTransparency = null;
            foreach (SceneTransparency TransparencyCue in Scene.ListTransparency)
            {
                if (TransparencyCue.Frame <= Frame && (ActiveTransparency == null || TransparencyCue.Frame >= ActiveTransparency.Frame))
                {
                    ActiveTransparency = TransparencyCue;
                }
            }

            return ActiveTransparency;
        }

        private bool ModelReceivesFog(string ModelName, float Frame)
        {
            bool FogEnabled = true;
            int LastCueFrame = -1;
            foreach (SceneObjectFog ObjectFogCue in Scene.ListObjectFog)
            {
                if (ObjectFogCue.ModelName == ModelName && ObjectFogCue.Frame <= Frame && ObjectFogCue.Frame >= LastCueFrame)
                {
                    FogEnabled = ObjectFogCue.Enabled;
                    LastCueFrame = ObjectFogCue.Frame;
                }
            }

            return FogEnabled;
        }

        private void DrawModel(CinematicStageModel StageObject, float SampleFrame, Matrix View, Matrix Projection, bool UseModelDrawBatch)
        {
            SceneModel Placement = StageObject.Placement;
            float Opacity = GetModelOpacity(StageObject, SampleFrame, 0);
            if (Opacity == 0)
            {
                return;
            }

            ApplyModelMaterials(StageObject, SampleFrame);
            DrawModelClip(StageObject, SampleFrame);
            StageObject.Model.SetTextureSeconds(IdleSeconds);
            SceneLighting Lighting = GetGroupLighting(Placement.LightingGroup, SampleFrame);
            if (StageObject.Model.Lighting != Lighting)
            {
                StageObject.Model.Lighting = Lighting;
            }

            Matrix World = GetModelWorld(StageObject, SampleFrame, 0);
            if (UseModelDrawBatch)
            {
                ModelDrawBatch.Add(StageObject.Model, ModelEffect, World, Opacity);
            }
            else
            {
                StageObject.Model.Draw(Device, new GameTime(), ModelEffect, View, Projection, World, Opacity);
            }
        }

        private CinematicStageModel GetParentModel(CinematicStageModel ChildModel)
        {
            foreach (CinematicStageModel ParentModel in Stage.ListStageModel)
            {
                if (ParentModel != ChildModel && ParentModel.Placement.Name == ChildModel.Placement.ParentModelName)
                {
                    return ParentModel;
                }
            }
            return null;
        }

        private Matrix GetModelWorld(CinematicStageModel StageObject, float Frame, int ParentDepth)
        {
            SceneModel Placement = StageObject.Placement;
            Vector3 InitialPosition = CinematicScene.ReadVector(Placement.PositionText, Vector3.Zero);
            Quaternion InitialRotation = Quaternion.CreateFromAxisAngle(Vector3.Up, MathHelper.ToRadians(Placement.Yaw));
            Matrix World = StageObject.ModelUnitScale * GetObjectTransform(Placement.Name, InitialPosition, InitialRotation, new Vector3(Placement.Scale), Frame);
            if (!string.IsNullOrEmpty(Placement.ParentModelName) && ParentDepth < Stage.ListStageModel.Count)
            {
                CinematicStageModel ParentModel = GetParentModel(StageObject);
                if (ParentModel != null)
                {
                    DrawModelClip(ParentModel, Frame);
                    Matrix ParentWorld = GetModelWorld(ParentModel, Frame, ParentDepth + 1);
                    World *= ParentModel.Model.GetNodeModelTransform(Placement.ParentNodeIndex) * ParentWorld;
                }
            }
            return World;
        }

        private float GetModelOpacity(CinematicStageModel StageObject, float Frame, int ParentDepth)
        {
            Scene.SampleOpacity(StageObject.Placement.Name, Frame, out float Opacity);
            if (!string.IsNullOrEmpty(StageObject.Placement.ParentModelName) && ParentDepth < Stage.ListStageModel.Count)
            {
                CinematicStageModel ParentModel = GetParentModel(StageObject);
                if (ParentModel != null)
                {
                    Opacity *= GetModelOpacity(ParentModel, Frame, ParentDepth + 1);
                }
            }
            return Opacity;
        }

        private Matrix GetObjectTransform(string ObjectName, Vector3 InitialPosition, Quaternion InitialRotation, Vector3 InitialScale, float Frame)
        {
            Vector3 Position = Stage.KeyIndex.GetObjectPosition(ObjectName, InitialPosition, Frame);
            Quaternion Rotation = Stage.KeyIndex.GetObjectRotation(ObjectName, InitialRotation, Frame);
            Vector3 Scale = Stage.KeyIndex.GetObjectScale(ObjectName, InitialScale, Frame);
            return Matrix.CreateScale(Scale) * Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Position);
        }

        private void DrawModelClip(CinematicStageModel StageObject, float Frame)
        {
            Animated3DModel Model = StageObject.Model;
            List<SceneModelClip> ListClip = StageObject.ListClip;
            int ActiveClipIndex = ListClip.Count - 1;
            while (ActiveClipIndex >= 0 && ListClip[ActiveClipIndex].Frame > Frame)
            {
                ActiveClipIndex--;
            }

            if (ActiveClipIndex < 0 || !ClipIsActive(StageObject, ListClip[ActiveClipIndex], Frame))
            {
                string IdleClip = StageObject.IdleClip;
                if (HasClip(Model, IdleClip))
                {
                    Model.PlayAnimation(IdleClip);
                    Model.SetAnimationSeconds(GetClipTime(Model, IdleClip, IdleSeconds, true));
                }
                else
                {
                    Model.StopAnimation();
                    Model.SetAnimationSeconds(0);
                }

                return;
            }

            SceneModelClip ActiveClip = ListClip[ActiveClipIndex];
            float MotionFrame = Frame + Convert.ToSingle(DialogueHoldFrames);
            float ClipFrame = MotionFrame - GetMotionCueFrame(ActiveClip);
            if (ClipFrame >= ActiveClip.BlendFrames - 1)
            {
                Model.PlayAnimation(ActiveClip.Clip);
                Model.SetAnimationSeconds(GetSceneClipTime(Model, ActiveClip, ClipFrame));
                return;
            }

            SetBlendedClipPose(StageObject, ActiveClipIndex, MotionFrame);
        }

        private int GetMotionCueFrame(SceneModelClip Clip)
        {
            if (Clip.Frame < 0 || Clip.Frame >= ArrayDialogueHoldFramesAtCue.Length)
            {
                return Clip.Frame;
            }

            return Clip.Frame + ArrayDialogueHoldFramesAtCue[Clip.Frame];
        }

        private void SetBlendedClipPose(CinematicStageModel StageObject, int ActiveClipIndex, float MotionFrame)
        {
            List<SceneModelClip> ListClip = StageObject.ListClip;
            Animated3DModel Model = StageObject.Model;
            int FirstBlendIndex = ActiveClipIndex;
            while (FirstBlendIndex > 0)
            {
                SceneModelClip PreviousClip = ListClip[FirstBlendIndex - 1];
                SceneModelClip FirstBlendClip = ListClip[FirstBlendIndex];
                int PreviousMotionFrame = GetMotionCueFrame(FirstBlendClip) - 1;
                if (!ClipIsActive(StageObject, PreviousClip, FirstBlendClip.Frame - 1) || PreviousMotionFrame - GetMotionCueFrame(PreviousClip) >= PreviousClip.BlendFrames - 1)
                {
                    break;
                }

                FirstBlendIndex--;
            }

            SceneModelClip FirstClip = ListClip[FirstBlendIndex];
            int InitialPoseMotionFrame = GetMotionCueFrame(FirstClip) - 1;
            List<Animated3DModel.AnimationPoseSample> ListPoseSample = StageObject.ListPoseSample;
            ListPoseSample.Clear();
            if (FirstBlendIndex > 0 && ClipIsActive(StageObject, ListClip[FirstBlendIndex - 1], FirstClip.Frame - 1))
            {
                SceneModelClip InitialClip = ListClip[FirstBlendIndex - 1];
                ListPoseSample.Add(new Animated3DModel.AnimationPoseSample(InitialClip.Clip, GetSceneClipTime(Model, InitialClip, InitialPoseMotionFrame - GetMotionCueFrame(InitialClip)), 1));
            }
            else
            {
                string IdleClip = StageObject.IdleClip;
                double IdleTime = 0;
                if (HasClip(Model, IdleClip))
                {
                    IdleTime = GetClipTime(Model, IdleClip, Math.Max(0, InitialPoseMotionFrame) / Timeline.FramesPerSeconds, true);
                }
                else
                {
                    IdleClip = string.Empty;
                }
                ListPoseSample.Add(new Animated3DModel.AnimationPoseSample(IdleClip, IdleTime, 1));
            }

            // Each step blends into the pose left by the preceding step. A replacement clip resets the
            // remaining duration while keeping that pose. Re-evaluate the same steps when scrubbing.
            int LastWholeMotionFrame = Convert.ToInt32(Math.Floor(MotionFrame));
            for (int C = FirstBlendIndex; C <= ActiveClipIndex; C++)
            {
                SceneModelClip BlendingClip = ListClip[C];
                int MotionCueFrame = GetMotionCueFrame(BlendingClip);
                int LastBlendFrame = LastWholeMotionFrame;
                if (C < ActiveClipIndex)
                {
                    LastBlendFrame = GetMotionCueFrame(ListClip[C + 1]) - 1;
                }

                for (int F = MotionCueFrame; F <= LastBlendFrame; F++)
                {
                    int ClipFrame = F - MotionCueFrame;
                    float Weight = 1f / (BlendingClip.BlendFrames - ClipFrame);
                    ListPoseSample.Add(new Animated3DModel.AnimationPoseSample(BlendingClip.Clip, GetSceneClipTime(Model, BlendingClip, ClipFrame), Weight));
                }
            }

            float FractionalFrame = MotionFrame - LastWholeMotionFrame;
            if (FractionalFrame > 0)
            {
                SceneModelClip ActiveClip = ListClip[ActiveClipIndex];
                int MotionCueFrame = GetMotionCueFrame(ActiveClip);
                float Weight = FractionalFrame / (ActiveClip.BlendFrames - (LastWholeMotionFrame - MotionCueFrame) - 1);
                ListPoseSample.Add(new Animated3DModel.AnimationPoseSample(ActiveClip.Clip, GetSceneClipTime(Model, ActiveClip, MotionFrame - MotionCueFrame), Weight));
            }

            Model.SetAnimationPoseSequence(ListPoseSample);
        }

        private static bool ClipIsActive(CinematicStageModel StageObject, SceneModelClip Clip, float Frame)
        {
            return Frame >= Clip.Frame && (Clip.EndFrame < 0 || Frame < Clip.EndFrame) && HasClip(StageObject.Model, Clip.Clip);
        }

        private static double GetSceneClipTime(Animated3DModel Model, SceneModelClip Clip, float ClipFrame)
        {
            return GetClipTime(Model, Clip.Clip, ClipFrame / Timeline.FramesPerSeconds, Clip.Loop);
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

        private static double GetClipTime(Animated3DModel Model, string Clip, double Seconds, bool Loop)
        {
            double Duration = Model.AnimationDuration(Clip);
            if (Loop && Duration > 0)
            {
                return Seconds % Duration;
            }

            return Math.Min(Seconds, Duration);
        }

        private void ApplyModelMaterials(CinematicStageModel StageObject, float Frame)
        {
            StageObject.DicTextureByMaterial.Clear();
            if (Scene.ListTexture.Count == 0 && Scene.ListOpacity.Count == 0 && Scene.ListMaterialUv.Count == 0 && StageObject.DicMaterialSample.Count == 0)
            {
                return;
            }

            bool MaterialSamplesChanged = false;
            for (int M = 0; M < StageObject.Model.Definition.Materials.Count; M++)
            {
                string MaterialName = StageObject.Model.Definition.Materials[M].Name;
                string MaterialSlot = M.ToString(CultureInfo.InvariantCulture);
                bool ReplaceOpacity = Scene.SampleOpacity(StageObject.Placement.Name, Frame, out float MaterialOpacity, MaterialName, MaterialSlot);
                bool HasUvOffset = Scene.SampleMaterialUv(StageObject.Placement.Name, MaterialName, MaterialSlot, Frame, out Vector2 TextureOffset);
                if (ReplaceOpacity || HasUvOffset)
                {
                    if (!StageObject.DicMaterialSample.TryGetValue(M, out ModelMaterialSample PreviousSample)
                        || PreviousSample.Opacity != MaterialOpacity || PreviousSample.ReplaceOpacity != ReplaceOpacity || PreviousSample.TextureOffset != TextureOffset)
                    {
                        StageObject.DicMaterialSample[M] = new ModelMaterialSample(TextureOffset, MaterialOpacity, ReplaceOpacity);
                        MaterialSamplesChanged = true;
                    }
                }
                else
                {
                    MaterialSamplesChanged |= StageObject.DicMaterialSample.Remove(M);
                }

                SceneTexture ActiveTexture = null;
                foreach (SceneTexture TextureCue in Scene.ListTexture)
                {
                    if (TextureCue.ModelName == StageObject.Placement.Name && (TextureCue.Material == MaterialName || TextureCue.Material == MaterialSlot)
                        && TextureCue.Frame <= Frame
                        && (ActiveTexture == null || TextureCue.Frame >= ActiveTexture.Frame))
                    {
                        ActiveTexture = TextureCue;
                    }
                }

                if (ActiveTexture != null && !string.IsNullOrWhiteSpace(ActiveTexture.TexturePath))
                {
                    Texture2D ReplacementTexture = Stage.GetTexture(ActiveTexture.TexturePath);

                    if (ReplacementTexture != null)
                    {
                        StageObject.DicTextureByMaterial.Add(M, ReplacementTexture);
                    }
                }
            }

            if (MaterialSamplesChanged)
            {
                StageObject.Model.SetMaterialSamples(StageObject.DicMaterialSample);
            }
        }

        private SceneLighting GetGroupLighting(string LightingGroup, float Frame)
        {
            if (!DicLightingGroup.TryGetValue(LightingGroup, out LightingGroupSample GroupSample))
            {
                GroupSample = new LightingGroupSample();
                DicLightingGroup.Add(LightingGroup, GroupSample);
            }

            SceneLight ActiveLight = null;
            foreach (SceneLight LightCue in Scene.ListLight)
            {
                if (LightCue.LightingGroup == LightingGroup && LightCue.Frame <= Frame && (ActiveLight == null || LightCue.Frame >= ActiveLight.Frame))
                {
                    ActiveLight = LightCue;
                }
            }

            float LightWeight = GetLightingTransitionWeight(LightingGroup, ActiveLight, Frame);
            SamplePointLights(LightingGroup, Frame);
            bool LightingChanged = ActiveLight != GroupSample.DirectionalLightCue || LightWeight != GroupSample.LightWeight;
            bool HasPointLightCues = false;
            for (int P = 0; P < ArraySampledPointLight.Length; P++)
            {
                ScenePointLight PointLightCue = ArraySampledPointLight[P];
                Vector3 Position = Vector3.Zero;
                if (PointLightCue != null && PointLightCue.Radius > 0)
                {
                    Position = GetPointLightPosition(PointLightCue, Frame);
                }

                LightingChanged |= PointLightCue != GroupSample.ArrayPointLightCue[P] || Position != GroupSample.ArrayPointLightPosition[P];
                HasPointLightCues |= PointLightCue != null;
                GroupSample.ArrayPointLightCue[P] = PointLightCue;
                GroupSample.ArrayPointLightPosition[P] = Position;
            }

            if (!LightingChanged)
            {
                return GroupSample.Lighting;
            }

            GroupSample.DirectionalLightCue = ActiveLight;
            GroupSample.LightWeight = LightWeight;
            bool HasDirectionalLighting = ActiveLight != null && ActiveLight.Enabled;
            if (!HasDirectionalLighting && !HasPointLightCues)
            {
                GroupSample.Lighting = SceneLighting.Unlit;
                return GroupSample.Lighting;
            }

            SceneLighting Lighting = new SceneLighting();
            float LightIntensity = 0.3f + 0.7f * LightWeight;
            if (HasDirectionalLighting)
            {
                Lighting.Ambient = Vector3.Lerp(new Vector3(0.25f), CinematicScene.ReadVector(ActiveLight.Ambient, Vector3.One), LightWeight);
                Lighting.LightDirections = new Vector4[]
                {
                    new Vector4(CinematicScene.ReadVector(ActiveLight.Direction, Vector3.Up), 1),
                    new Vector4(CinematicScene.ReadVector(ActiveLight.FillDirection, Vector3.Up), 1)
                };
                Lighting.LightColors = new Vector3[]
                {
                    CinematicScene.ReadVector(ActiveLight.Color, Vector3.Zero) * LightIntensity,
                    CinematicScene.ReadVector(ActiveLight.FillColor, Vector3.Zero) * LightIntensity
                };
            }

            for (int P = 0; P < GroupSample.ArrayPointLightCue.Length; P++)
            {
                ScenePointLight PointLightCue = GroupSample.ArrayPointLightCue[P];
                if (PointLightCue != null && PointLightCue.Radius > 0)
                {
                    // Point lights use three times the authored RGB at full intensity.
                    Vector3 Color = CinematicScene.ReadVector(PointLightCue.Color, Vector3.One) * 3;
                    Lighting.ListPointLight.Add(new PointLight(GroupSample.ArrayPointLightPosition[P], Color, PointLightCue.Radius));
                }
            }

            GroupSample.Lighting = Lighting;
            return Lighting;
        }

        private Vector3 GetPointLightPosition(ScenePointLight PointLightCue, float Frame)
        {
            Vector3 Position = CinematicScene.ReadVector(PointLightCue.Position, Vector3.Zero);
            if (string.IsNullOrEmpty(PointLightCue.PositionNode))
            {
                return Position;
            }

            foreach (SceneModel StagePlacement in Scene.ListModel)
            {
                if (StagePlacement.Name == PointLightCue.PositionNode)
                {
                    Vector3 InitialPosition = CinematicScene.ReadVector(StagePlacement.PositionText, Vector3.Zero);
                    Quaternion InitialRotation = Quaternion.CreateFromAxisAngle(Vector3.Up, MathHelper.ToRadians(StagePlacement.Yaw));
                    Matrix World = GetObjectTransform(StagePlacement.Name, InitialPosition, InitialRotation, new Vector3(StagePlacement.Scale), Frame);
                    return Vector3.Transform(Position, World);
                }
            }

            return Stage.KeyIndex.GetObjectPosition(PointLightCue.PositionNode, Position, Frame);
        }

        private void SamplePointLights(string LightingGroup, float Frame)
        {
            Array.Clear(ArraySampledPointLight, 0, ArraySampledPointLight.Length);
            foreach (ScenePointLight PointLightCue in Scene.ListPointLight)
            {
                if (PointLightCue.LightingGroup != LightingGroup || PointLightCue.Frame > Frame || PointLightCue.Slot < 1 || PointLightCue.Slot > ArraySampledPointLight.Length)
                {
                    continue;
                }

                int SlotIndex = PointLightCue.Slot - 1;
                ScenePointLight PreviousCue = ArraySampledPointLight[SlotIndex];
                if (PreviousCue == null || PointLightCue.Frame >= PreviousCue.Frame)
                {
                    ArraySampledPointLight[SlotIndex] = PointLightCue;
                }
            }
        }

        private float GetLightingTransitionWeight(string LightingGroup, SceneLight ActiveLight, float Frame)
        {
            SceneLightingTransition ActiveTransition = null;
            if (ActiveLight != null && ActiveLight.Enabled)
            {
                foreach (SceneLightingTransition TransitionCue in Scene.ListLightingTransition)
                {
                    if (TransitionCue.Frame >= ActiveLight.Frame && TransitionCue.Frame <= Frame
                        && (string.IsNullOrEmpty(TransitionCue.LightingGroup) || TransitionCue.LightingGroup == LightingGroup)
                        && (ActiveTransition == null || TransitionCue.Frame >= ActiveTransition.Frame))
                    {
                        ActiveTransition = TransitionCue;
                    }
                }
            }

            if (ActiveTransition == null)
            {
                return 1;
            }

            return 1 - Math.Clamp((Frame - ActiveTransition.Frame) / Math.Max(1, ActiveTransition.Duration), 0, 1);
        }

        private string GetPortraitAnimationPath()
        {
            return Stage.GetPortraitAnimationPath(DialoguePage, StoryPlayerPortraitAnimationPath);
        }

        // The box and the portrait are animations that follow the current dialogue page; one shared by consecutive pages keeps playing.
        private void LoadDialogueAnimations()
        {
            string BoxAnimationPath = string.Empty;
            string PortraitAnimationPath = string.Empty;
            if (ActiveDialogue != null)
            {
                BoxAnimationPath = ActiveDialogue.BoxAnimationPath;
                PortraitAnimationPath = GetPortraitAnimationPath();
            }

            if (BoxAnimationPath != LoadedBoxAnimationPath)
            {
                ReleaseBoxAnimation();
                LoadedBoxAnimationPath = BoxAnimationPath;
                if (BoxAnimationPath.Length > 0)
                {
                    BoxAnimation = Stage.GetDialogueAnimation(BoxAnimationPath);
                    BoxAnimation.Restart();
                }
            }

            if (PortraitAnimationPath != LoadedPortraitAnimationPath)
            {
                ReleasePortraitAnimation();
                LoadedPortraitAnimationPath = PortraitAnimationPath;
                if (PortraitAnimationPath.Length > 0)
                {
                    PortraitAnimation = Stage.GetDialogueAnimation(PortraitAnimationPath);
                    PortraitAnimation.Restart();
                }
            }
        }

        private void UpdateDialogueAnimations(double ElapsedSeconds)
        {
            GameTime ElapsedTime = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(ElapsedSeconds));
            if (BoxAnimation != null)
            {
                BoxAnimation.Update(ElapsedTime);
            }
            if (PortraitAnimation != null)
            {
                PortraitAnimation.Update(ElapsedTime);
            }
        }

        // The stage owns the box and portrait animations; letting one go only silences it.
        private void ReleaseBoxAnimation()
        {
            if (BoxAnimation != null)
            {
                BoxAnimation.StopActiveSounds();
                BoxAnimation = null;
            }
            LoadedBoxAnimationPath = string.Empty;
        }

        private void ReleasePortraitAnimation()
        {
            if (PortraitAnimation != null)
            {
                PortraitAnimation.StopActiveSounds();
                PortraitAnimation = null;
            }
            LoadedPortraitAnimationPath = string.Empty;
        }

        public string GetDialogueSpeakerName()
        {
            return DialoguePage.GetSpeakerName(StoryPlayerName);
        }

        public string GetDialogueText()
        {
            return DialoguePage.Text;
        }

        public int GetVisibleDialogueCharacterCount()
        {
            return Convert.ToInt32(Math.Min(DialoguePage.Text.Length, Math.Floor(DialogueRevealFrames / ActiveDialogue.RevealFramesPerCharacter)));
        }

        public double GetDialogueCursorFrames()
        {
            return DialogueCursorFrames;
        }

        private void UpdateCustomEvents(double ElapsedSeconds)
        {
            GameTime ElapsedTime = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(ElapsedSeconds));
            foreach (SceneEvent CustomEvent in Scene.ListCustomEvent)
            {
                if (CustomEvent.Frame <= Frame)
                {
                    CustomEvent.Update(ElapsedTime);
                }
            }
        }

        private void DrawCustomEvents(CustomSpriteBatch g)
        {
            foreach (SceneEvent CustomEvent in Scene.ListCustomEvent)
            {
                if (CustomEvent.Frame <= Frame)
                {
                    CustomEvent.Draw(g);
                }
            }
        }

        private void DrawDialogue(CustomSpriteBatch g, Rectangle Canvas)
        {
            if (BoxAnimation != null)
            {
                BoxAnimation.DrawPortrait(g, Canvas, SpriteEffects.None);
            }
            if (PortraitAnimation != null)
            {
                PortraitAnimation.DrawPortrait(g, Canvas, SpriteEffects.None);
            }
        }

        private void ClearStage()
        {
            StopVideo();
            StopVoice();
            ReleaseBoxAnimation();
            ReleasePortraitAnimation();
            ClearAnimations();
            DicVisibleOverlay.Clear();
            ListVisibleOverlay.Clear();
            DicLightingGroup.Clear();
        }

        public void Dispose()
        {
            Audio.StopAll();
            ClearStage();
            foreach (CinematicStage LoadedStage in ListStage)
            {
                LoadedStage.Dispose();
            }

            Audio.ReleaseSounds();

            if (ScenePlayer != null)
            {
                ScenePlayer.Dispose();
            }
            ModelDrawBatch.Dispose();
            ModelEffect.Dispose();
        }
    }
}
