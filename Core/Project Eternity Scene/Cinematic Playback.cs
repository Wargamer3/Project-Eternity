using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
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
        private const float SceneNearPlane = 0.02f;
        private const float SceneFarPlane = 5000;
        // Time the rest of a page's motion takes once the player asks for the next page.
        private const int PageSkipDuration = 15;
        // As long as the result of a button stays on screen, in seconds.
        private const double PromptGuardDuration = 0.5;
        // Frames a mouth stays closed, then open, while the text of a line without a voice appears.
        private const int TextMouthFrames = 6;
        // Frames a face takes to change for the expression of a line.
        private const int LineExpressionFrames = 12;
        // Frames a mouth takes to close once the last sound is said.
        private const int ClosingMouthFrames = 5;
        // Frames the answers are shown before confirm chooses one, so the press that ends the text doesn't choose too.
        private const int AnswerDelay = 15;
        // The scene the playback starts with, then each scene it chains to, loaded before the first one plays.
        private readonly List<CinematicStage> ListStage;
        private CinematicStage Stage;
        private CinematicScene Scene;
        private readonly CinematicAudio Audio;
        private readonly string StoryPlayerName;
        private readonly string StoryPlayerModelPath;
        private readonly string StoryPlayerPortraitAnimationPath;
        private readonly ContentManager Content;
        // The game world the scene plays in; null when the scene plays alone.
        private readonly ICinematicWorld World;
        private readonly List<CinematicWorldCharacter> ListLentCharacter;
        private readonly GraphicsDevice Device;
        private readonly AlphaTestEffect ModelEffect;
        private readonly AnimatedModelDrawBatch ModelDrawBatch;
        private readonly ModelShadowVolumes ShadowVolumes;
        private readonly SceneStagePicture StagePicture;
        // The last picture of a camera that fades out over the next one; null in a scene without any.
        private SceneDissolve Dissolve;
        // The frame being played, while the last one of the previous camera is shown for its picture.
        private int PlayedFrame;
        private double PlayedFrameRemainder;
        private double PlayedPageMotionFrames;
        private readonly Texture2D FadeTexture;
        private readonly Dictionary<string, SceneOverlay> DicVisibleOverlay;
        private readonly List<SceneOverlay> ListVisibleOverlay;
        private readonly ScenePointLight[] ArraySampledPointLight;
        private readonly Dictionary<string, LightingGroupSample> DicLightingGroup;
        private readonly Dictionary<SceneAnimation, WorldAnimation> DicPlayingAnimation;
        private readonly Dictionary<string, Timeline> DicDialogueTimelineByType;
        // What the mods draw on the models of a scene played alone; empty when the scene plays in a game's world.
        private readonly List<SceneModelPainter> ListModelPainter;
        // The models of the picture under way whose shadow the painters answer for: they are drawn over the shadows.
        private readonly HashSet<CinematicStageModel> SetPaintedShadow;
        private SceneDialogue ActiveDialogue;
        private int DialoguePageIndex;
        private int SelectedAnswerIndex;
        private double AnswerWaitFrames;
        // The button the player is asked to press on this frame; null when there is none.
        private SceneChoice PromptChoice;
        // How long the presses that come too many still count for nothing else, once a button was pressed enough or its time is over.
        private double PromptGuardSeconds;
        // Draws the buttons to press; null until a scene has some.
        private ScenePromptDisplay PromptDisplay;
        // Whether the texts are drawn after the fade, or under it.
        private bool AreTextsOverFades;
        // Made for the first choice.
        private SceneAnswerMenu AnswerMenu;
        // Those of the dialogue on screen that the answers given so far allow.
        private List<SceneAnswer> ListOfferedAnswer;
        // The answers given so far, in order: those of the player and those the scene took by itself.
        private readonly List<SceneGivenAnswer> ListChosenAnswer;
        // The QTEs missed so far in the groups that aren't judged yet.
        private readonly Dictionary<string, int> DicMissCountByGroup;
        // The moment of the scene until which what the player does was counted.
        private double PromptFollowedFrame;
        // The story answers the conditions still look at: once a scene is played again, what it leads to only knows the answers given this time.
        private readonly List<string> ListRememberedAnswer;
        // What happened before the first scene, and before the one being played.
        private readonly SceneStory FirstStory;
        private readonly SceneStory PlayedStory;
        // The answers an editor shows the scene through; empty in a game.
        private HashSet<SceneAnswer> SetShownAnswer;
        // The one it has open, shown in its whole length even while it holds nothing; null in a game.
        private SceneAnswer OpenAnswer;
        // The first scene played through those answers, and every answer it goes through.
        private CinematicScene ShownScene;
        private readonly List<SceneGivenAnswer> ListShownAnswer;
        private int DialogueStartupUpdates;
        private bool DialogueCanReveal;
        private double DialogueRevealFrames;
        private FMODSound PlayingVoice;
        private QuotePlayback BoxAnimation;
        private string LoadedBoxAnimationPath = "";
        // A box can set the speed of its text on its own timeline; the dialogue's speed is used otherwise.
        private bool BoxSetsTextSpeed;
        private float BoxLettersPerFrame;
        private bool BoxShowsSpacesAtOnce;
        private QuotePlayback PortraitAnimation;
        private string LoadedPortraitAnimationPath = "";
        private double VoiceDelayFrames;
        private bool VoicePending;
        // Time since the face of its speaker started to change for the page; all of it on a frame an editor shows, as for its text.
        private double LineExpressionTime;
        // The sounds of the last line a face said; null before the first one.
        private SceneLineSpeech LineSpeech;
        // Time since the page appeared; its voice starts after its delay.
        private double DialoguePageFrames;

        private SceneDialoguePage DialoguePage => ActiveDialogue.ListPage[DialoguePageIndex];
        private double FullDialogueRevealFrames => GetTimedCharacterCount(DialoguePage.Text) * Convert.ToDouble(ActiveDialogue.RevealFramesPerCharacter);
        private double FrameRemainder;
        private double IdleSeconds;
        private double DialogueHoldFrames;
        private double DialogueCursorFrames;
        private int[] ArrayDialogueHoldFramesAtCue;
        // The timeline of the page on screen; null while the scene's own timeline or a page without one plays.
        private SceneMotionSegment PageMotion;
        private double PageMotionFrames;
        // Page motion frames played per frame while the player skips to the next page; 0 when they don't.
        private double PageSkipSpeed;
        // Length of the page timelines played so far; the scene frame plus this is the story frame of the motion.
        private int StoryOffset;
        private double FadeWaitFrames;
        private SceneFade ClosingFade;
        private VideoPlayer ScenePlayer;
        private Video PlayingVideo;
        private SceneVideo PlayingVideoCue;
        private bool VideoFrameHeld;
        private TimeSpan VideoStartPosition;
        private readonly ModelLibrary Library;
        // A view an editor looks through instead of the scene's cameras. It shows the stage alone, without shake, video, overlay, dialogue or fade; null for the scene's own cameras.
        public SceneCameraPose FreeCamera;
        // The part of the day whose lights an editor shows, whatever the hour of the game world; always for those of its hour.
        public SceneLight.Hours ShownHour;
        // The film look an editor is changing, shown in full whatever the frame; null for those of the scene.
        public SceneFilmLook EditedLook;
        // The names of the answers the player gave in the scenes played before, for the conditions that ask for them. A game that keeps them adds them before it plays the scene.
        public readonly List<string> ListStoryAnswer;

        // The game asked by the conditions on its state; without one, it says no to all of them.
        public ICinematicFacts Facts
        {
            get
            {
                return PlayedStory.Facts;
            }
            set
            {
                FirstStory.Facts = value;
                PlayedStory.Facts = value;
            }
        }

        public int Frame { get; private set; }
        public string PlayingScenePath { get; private set; } = string.Empty;
        // The scene being played: the one the playback was given, or one it chained to.
        public CinematicScene PlayingScene
        {
            get
            {
                return Stage.WrittenScene;
            }
        }

        // The same scene played through the answers chosen or shown so far. Its frames are those of the playback.
        public CinematicScene PlayingRoute
        {
            get
            {
                return Scene;
            }
        }

        public bool WaitingForConfirm { get; private set; }
        public bool Finished { get; private set; }
        // A scrubbed video starts playing to decode its frame, then pauses on it when Draw receives it.
        public bool WaitingForVideoFrame => PlayingVideoCue != null && VideoFrameHeld && ScenePlayer.State == MediaState.Playing;
        public bool IsPlayingVideo => PlayingVideo != null;
        // The last button asked for, until the scene moves elsewhere; null when there is none.
        public SceneButtonPrompt ShownPrompt { get; private set; }
        // How far the player is with it, whether that was enough, and the frames played since that is known.
        public ScenePromptProgress PromptProgress { get; private set; }
        public SceneButtonPrompt.Results PromptResult { get; private set; }
        public int PromptResultFrames { get; private set; }

        /// <summary>
        /// The button the player has to press while the scene goes on; null when there is none.
        /// </summary>
        public SceneButtonPrompt AskedPrompt
        {
            get
            {
                if (PromptChoice == null)
                {
                    return null;
                }

                return PromptChoice.Prompt;
            }
        }

        // Whether the scene, or one it leads to, asks for buttons.
        public bool AsksButtons
        {
            get
            {
                return PromptDisplay != null;
            }
        }

        // Whether the buttons of the player belong to the scene: it asks for one, or just did. The game must not take them for anything else, like skipping the scene.
        public bool HoldsButtons
        {
            get
            {
                // A dialogue that waits holds the time to press the button, and its page is passed as usual.
                bool AsksButton = PromptChoice != null && !WaitingForConfirm;
                return AsksButton || PromptGuardSeconds > 0;
            }
        }

        public string PendingSignal { get; private set; } = "";
        public event EventHandler SignalRequested;
        // Raised when the scene goes on with an answer, chosen by the player or taken by itself; ChosenAnswer is that one.
        public event EventHandler AnswerChosen;

        // The last answer given; null before the first one.
        public SceneAnswer ChosenAnswer
        {
            get
            {
                if (ListChosenAnswer.Count == 0)
                {
                    return null;
                }

                return ListChosenAnswer[ListChosenAnswer.Count - 1].Answer;
            }
        }

        // Whether the answers of the dialogue on screen are shown.
        public bool ChoosingAnswer
        {
            get
            {
                return ActiveDialogue != null && AsksPlayer() && ActiveDialogue.Frame == Frame && PageSkipSpeed == 0
                    && DialoguePageIndex == ActiveDialogue.ListPage.Count - 1 && DialogueRevealFrames >= FullDialogueRevealFrames;
            }
        }

        // The page on screen while its dialogue waits for the player; null while none does.
        public SceneDialoguePage WaitingPage
        {
            get
            {
                if (!WaitingForConfirm)
                {
                    return null;
                }

                return DialoguePage;
            }
        }

        // The page whose timeline is playing, and the frame it is on.
        public SceneDialoguePage MovingPage
        {
            get
            {
                if (PageMotion == null)
                {
                    return null;
                }

                return PageMotion.Page;
            }
        }

        public int PageFrame
        {
            get
            {
                return Convert.ToInt32(Math.Floor(PageMotionFrames));
            }
        }

        public CinematicPlayback(CinematicScene Scene, GraphicsDevice Device, ContentManager Content, string StoryPlayerName = "", string StoryPlayerModelPath = "", string StoryPlayerPortraitAnimationPath = "")
            : this(Scene, Device, Content, StoryPlayerName, StoryPlayerModelPath, StoryPlayerPortraitAnimationPath, null)
        {
        }

        public CinematicPlayback(CinematicScene Scene, GraphicsDevice Device, ContentManager Content, string StoryPlayerName, string StoryPlayerModelPath, string StoryPlayerPortraitAnimationPath, ICinematicWorld World)
            : this(Scene, Device, Content, StoryPlayerName, StoryPlayerModelPath, StoryPlayerPortraitAnimationPath, World, new ModelLibrary())
        {
            // The models are made: a game has no more use for their files.
            Library.Clear();
        }

        /// <summary>
        /// Plays a scene whose model files stay in the caller's library, for an editor that loads the same scene again after each change.
        /// </summary>
        public CinematicPlayback(CinematicScene Scene, GraphicsDevice Device, ContentManager Content, string StoryPlayerName, string StoryPlayerModelPath, string StoryPlayerPortraitAnimationPath, ICinematicWorld World, ModelLibrary Library)
        {
            this.World = World;
            this.Library = Library;
            ListLentCharacter = new List<CinematicWorldCharacter>();
            ListOfferedAnswer = new List<SceneAnswer>();
            ListChosenAnswer = new List<SceneGivenAnswer>();
            DicMissCountByGroup = new Dictionary<string, int>();
            ListStoryAnswer = new List<string>();
            ListRememberedAnswer = new List<string>();
            FirstStory = new SceneStory(ListStoryAnswer);
            PlayedStory = new SceneStory(ListRememberedAnswer);
            ListShownAnswer = new List<SceneGivenAnswer>();
            SetShownAnswer = new HashSet<SceneAnswer>();
            this.StoryPlayerName = StoryPlayerName;
            this.StoryPlayerModelPath = StoryPlayerModelPath;
            this.StoryPlayerPortraitAnimationPath = StoryPlayerPortraitAnimationPath;
            Audio = new CinematicAudio(Content.RootDirectory);
            this.Device = Device;
            this.Content = Content;
            ModelEffect = new AlphaTestEffect(Device);
            ModelDrawBatch = new AnimatedModelDrawBatch(Device);
            ShadowVolumes = new ModelShadowVolumes(Device);
            StagePicture = new SceneStagePicture(Device, Content.RootDirectory);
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

            ListModelPainter = new List<SceneModelPainter>();
            SetPaintedShadow = new HashSet<CinematicStageModel>();
            if (World == null)
            {
                LoadModelPainters();
            }

            ListStage.Add(new CinematicStage(Scene, string.Empty, Device, Content, DicDialogueTimelineByType, StoryPlayerModelPath, StoryPlayerPortraitAnimationPath, World, ListLentCharacter, Library, ListModelPainter));
            ShownScene = ListStage[0].JoinedScene;
            Audio.LoadSounds(Scene);
            for (int S = 0; S < ListStage.Count; S++)
            {
                LoadNextStage(ListStage[S].Scene.NextScene.ScenePath);
                foreach (CinematicScene StageTimeline in ListStage[S].Scene.GetAllTimelines())
                {
                    if (PromptDisplay == null && StageTimeline.ListButtonPrompt.Count > 0)
                    {
                        PromptDisplay = new ScenePromptDisplay(Device, Content);
                    }
                }

                foreach (SceneAnswer StageAnswer in ListStage[S].Scene.GetAllAnswers())
                {
                    AnswerMenu = GetAnswerMenu();
                    if (StageAnswer.Destination == SceneAnswer.Destinations.AnotherScene)
                    {
                        LoadNextStage(StageAnswer.NextScenePath);
                    }
                }
            }

            PrepareStagePicture();
            SetStage(ListStage[0]);
            Stage.StartFromWorld();
        }

        private void LoadModelPainters()
        {
            foreach (Assembly ActiveAssembly in ReflectionHelper.GetPluginAssemblies("Timelines", SearchOption.AllDirectories))
            {
                ListModelPainter.AddRange(ReflectionHelper.GetObjectsFromBaseTypes<SceneModelPainter>(typeof(SceneModelPainter), ActiveAssembly.GetTypes(), this, Device));
            }
        }

        private void PrepareStagePicture()
        {
            bool UsesFocus = false;
            bool UsesColors = false;
            bool UsesFilm = false;
            foreach (CinematicStage LoadedStage in ListStage)
            {
                foreach (CinematicScene SceneTimeline in LoadedStage.WrittenScene.GetAllTimelines())
                {
                    foreach (SceneColorGrade ColorCue in SceneTimeline.ListColorGrade)
                    {
                        if (ColorCue.TablePath.Length > 0)
                        {
                            StagePicture.PrepareTable(ColorCue.TablePath);
                        }
                    }

                    UsesFocus |= SceneTimeline.ListCameraFocus.Count > 0;
                    UsesColors |= SceneTimeline.ListColorGrade.Count > 0;
                    UsesFilm |= SceneTimeline.ListFilmLook.Count > 0;
                }
            }

            if (UsesFocus || UsesColors || UsesFilm)
            {
                StagePicture.Prepare(UsesFocus, UsesColors, UsesFilm);
            }

            PrepareDissolve();
        }

        private void PrepareDissolve()
        {
            if (Dissolve != null)
            {
                Dissolve.Clear();
                return;
            }

            foreach (CinematicStage LoadedStage in ListStage)
            {
                foreach (CinematicScene SceneTimeline in LoadedStage.WrittenScene.GetAllTimelines())
                {
                    foreach (SceneCameraCut CameraCut in SceneTimeline.ListCameraCut)
                    {
                        if (CameraCut.DissolveFrames > 0 && Dissolve == null)
                        {
                            Dissolve = new SceneDissolve(Device, Content.RootDirectory);
                            Dissolve.Prepare();
                        }
                    }
                }
            }
        }

        private void LoadNextStage(string NextScenePath)
        {
            if (!string.IsNullOrEmpty(NextScenePath) && GetLoadedStage(NextScenePath) == null)
            {
                ListStage.Add(LoadChainedStage(NextScenePath));
            }
        }

        private CinematicStage LoadChainedStage(string ScenePath)
        {
            CinematicScene ChainedScene = new CinematicScene(GetContentPath(ScenePath));
            Audio.LoadSounds(ChainedScene);
            return new CinematicStage(ChainedScene, ScenePath, Device, Content, DicDialogueTimelineByType, StoryPlayerModelPath, StoryPlayerPortraitAnimationPath, World, ListLentCharacter, Library, ListModelPainter);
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
            if (Stage != null)
            {
                Stage.ReleaseToWorld();
                foreach (SceneAnswer PlayedAnswer in Stage.WrittenScene.GetAllAnswers())
                {
                    ListRememberedAnswer.Remove(PlayedAnswer.Name);
                }
            }

            Stage = NextStage;
            if (Stage.Scene != Stage.JoinedScene)
            {
                // It was played before, through answers the player can give again.
                Stage.ShowScene(Stage.JoinedScene);
            }

            Stage.TakeFromWorld();
            Scene = NextStage.Scene;
            PlayingScenePath = NextStage.ScenePath;
            ArrayDialogueHoldFramesAtCue = new int[NextStage.Motion.StoryLength];
        }

        private string GetContentPath(string AssetPath)
        {
            return ContentPaths.GetReadPath(Path.Combine(Content.RootDirectory, AssetPath));
        }

        public void PlayFrom(int StartFrame)
        {
            ShowFirstSceneFrom(StartFrame);
            SetFrame(StartFrame);
            StartAudioAt(Frame + StoryOffset);
            StartFramePlayback();
        }

        // The music and sounds started before a story frame go on from there.
        private void StartAudioAt(int StoryFrame)
        {
            List<SceneAudio> ListStoryAudio = Stage.Motion.GetStoryAudio();
            Audio.PlayMusicAtFrame(ListStoryAudio, StoryFrame);
            Audio.PlaySoundsAtFrame(ListStoryAudio, StoryFrame);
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
                    OfferAnswers();
                    UpdateTimedDialogue(true);
                }
            }
            AskPromptAtFrame();
            BeginSignalAtFrame();
            UpdateAnimations(true);
        }

        public void ScrubTo(int TargetFrame)
        {
            ResetToFirstScene(ShownScene, ListShownAnswer, TargetFrame);
            SetFrame(TargetFrame);
            AskPromptAtFrame();
            StartVideoAtFrame(true);
            ActiveDialogue = FindDialogueAtFrame(true);
            if (ActiveDialogue != null)
            {
                OfferAnswers();
                if (ActiveDialogue.WaitForConfirm)
                {
                    DialoguePageIndex = 0;
                    DialoguePageFrames = 0;
                    if (ActiveDialogue.Frame == Frame)
                    {
                        ScrubToFirstPageMotion();
                    }
                }
                else
                {
                    UpdateTimedDialogue(false);
                }
            }
            LoadDialogueAnimations();
            if (ActiveDialogue != null)
            {
                DialogueRevealFrames = FullDialogueRevealFrames;
                LineExpressionTime = LineExpressionFrames;
            }
            UpdateAnimations(false);
        }

        /// <summary>
        /// Shows a frame of a dialogue page's timeline. The pages before it are played through.
        /// </summary>
        public void ScrubToPage(SceneDialogue PageDialogue, int PageIndex, int PageFrame)
        {
            SceneDialogue Dialogue = GetPlayedDialogue(ShownScene, PageDialogue);
            ResetToFirstScene(ShownScene, ListShownAnswer, Dialogue.Frame);
            SetFrame(Dialogue.Frame);
            StartVideoAtFrame(true);
            ActiveDialogue = Dialogue;
            DialoguePageIndex = PageIndex;
            OfferAnswers();
            StoryOffset = Stage.Motion.GetPageStoryFrame(Dialogue, PageIndex, 0) - Frame;
            PageMotion = Stage.Motion.GetPageSegment(DialoguePage);
            if (PageMotion != null)
            {
                PageMotionFrames = Math.Min(PageFrame, PageMotion.Length);
            }

            IdleSeconds += PageFrame / Timeline.FramesPerSeconds;
            DialoguePageFrames = PageFrame;
            LoadDialogueAnimations();
            DialogueRevealFrames = FullDialogueRevealFrames;
            LineExpressionTime = LineExpressionFrames;
            UpdateAnimations(false);
        }

        /// <summary>
        /// Plays the scene from a frame of a dialogue page's timeline.
        /// </summary>
        public void PlayFromPage(SceneDialogue PageDialogue, int PageIndex, int PageFrame)
        {
            int DialogueFrame = GetPlayedDialogue(ShownScene, PageDialogue).Frame;
            ShowFirstSceneFrom(DialogueFrame);
            SetFrame(DialogueFrame);
            PlayPage(GetPlayedDialogue(Scene, PageDialogue), PageIndex, PageFrame);
        }

        private void PlayPage(SceneDialogue Dialogue, int PageIndex, int PageFrame)
        {
            int StoryFrame = Stage.Motion.GetPageStoryFrame(Dialogue, PageIndex, PageFrame);
            if (Stage.Motion.GetPageSegment(Dialogue.ListPage[PageIndex]) == null)
            {
                // A page without a timeline comes after the cues of the frame it waits on.
                StoryFrame++;
            }

            StartAudioAt(StoryFrame);
            StartVideoAtFrame(false);
            StoryOffset = Stage.Motion.GetPageStoryFrame(Dialogue, PageIndex, 0) - Frame;
            StartDialogue(Dialogue, PageIndex, PageFrame);
            UpdateAnimations(true);
        }

        /// <summary>
        /// The dialogue of a played scene that shows the pages of a written one: an answer before it gives it another frame.
        /// </summary>
        private static SceneDialogue GetPlayedDialogue(CinematicScene PlayedScene, SceneDialogue PageDialogue)
        {
            foreach (SceneDialogue PlayedDialogue in PlayedScene.ListDialogue)
            {
                if (PlayedDialogue.ListPage == PageDialogue.ListPage)
                {
                    return PlayedDialogue;
                }
            }

            return PageDialogue;
        }

        /// <summary>
        /// Gets the answers of the dialogue on screen ready. The selected one is that an editor shows the scene through, or the first one.
        /// </summary>
        private void OfferAnswers()
        {
            ListOfferedAnswer = ActiveDialogue.GetOfferedAnswers(ListChosenAnswer, PlayedStory);
            SelectedAnswerIndex = 0;
            for (int A = 0; A < ListOfferedAnswer.Count; A++)
            {
                if (SetShownAnswer.Contains(ListOfferedAnswer[A]))
                {
                    SelectedAnswerIndex = A;
                }
            }
        }

        /// <summary>
        /// Whether the player has to choose an answer to the dialogue on screen.
        /// </summary>
        private bool AsksPlayer()
        {
            return ListOfferedAnswer.Count > 0 && !ListOfferedAnswer[0].Automatic;
        }

        /// <summary>
        /// Shows the first scene through the answers before a frame. Those of the choices still to come are left to the player.
        /// </summary>
        private void ShowFirstSceneFrom(int StartFrame)
        {
            List<SceneGivenAnswer> ListGivenAnswer = new List<SceneGivenAnswer>();
            CinematicScene PlayedScene = SceneRoute.CreateShownScene(ListStage[0].JoinedScene, SetShownAnswer, OpenAnswer, StartFrame, ListGivenAnswer, FirstStory);
            ResetToFirstScene(PlayedScene, ListGivenAnswer, StartFrame);
        }

        private void ResetToFirstScene(CinematicScene PlayedScene, List<SceneGivenAnswer> ListGivenAnswer, int StartFrame)
        {
            Audio.StopAll();
            ListChosenAnswer.Clear();
            ListChosenAnswer.AddRange(SceneGivenAnswer.GetAnswersBefore(ListGivenAnswer, StartFrame));
            if (Stage != ListStage[0])
            {
                ClearStage();
                SetStage(ListStage[0]);
            }

            ListRememberedAnswer.Clear();
            ListRememberedAnswer.AddRange(ListStoryAnswer);
            ShowScene(PlayedScene);
        }

        /// <summary>
        /// Goes on with the scene as the answers of the player change it. What it already played is the same.
        /// </summary>
        private void ShowScene(CinematicScene PlayedScene)
        {
            if (Scene == PlayedScene)
            {
                return;
            }

            Stage.ShowScene(PlayedScene);
            Scene = PlayedScene;
            if (PromptChoice != null && !Scene.ListButtonPrompt.Contains(PromptChoice.Prompt))
            {
                // The answer to a dialogue interrupted it.
                PromptChoice = null;
                ShownPrompt = null;
            }

            Array.Resize(ref ArrayDialogueHoldFramesAtCue, Stage.Motion.StoryLength);
            foreach (SceneAnimation AnimationCue in Scene.ListAnimation)
            {
                // An animation that ends after the choice has another cue now, but goes on.
                WorldAnimation PlayingAnimation;
                if (AnimationCue.GetWrittenCue() != AnimationCue && RemovePlayingAnimation(AnimationCue.GetWrittenCue(), out PlayingAnimation))
                {
                    DicPlayingAnimation.Add(AnimationCue, PlayingAnimation);
                }
            }
        }

        private bool RemovePlayingAnimation(SceneAnimation WrittenCue, out WorldAnimation PlayingAnimation)
        {
            foreach (SceneAnimation PlayingCue in DicPlayingAnimation.Keys)
            {
                if (PlayingCue.GetWrittenCue() == WrittenCue)
                {
                    return DicPlayingAnimation.Remove(PlayingCue, out PlayingAnimation);
                }
            }

            PlayingAnimation = null;
            return false;
        }

        /// <summary>
        /// Shows the first scene through these answers from the next scrub on; playing it still asks the choices after the frame it starts from. For an editor.
        /// </summary>
        public void ShowAnswers(HashSet<SceneAnswer> SetShownAnswer, SceneAnswer OpenAnswer)
        {
            this.SetShownAnswer = SetShownAnswer;
            this.OpenAnswer = OpenAnswer;
            ShownScene = SceneRoute.CreateShownScene(ListStage[0].JoinedScene, SetShownAnswer, OpenAnswer, int.MaxValue, ListShownAnswer, FirstStory);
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
            Stage.StartFromWorld();
            SetFrame(0);
            StartFramePlayback();
            return true;
        }

        private void SetFrame(int TargetFrame)
        {
            ClosingFade = null;
            StopVoice();
            ClearAnimations();
            if (Dissolve != null)
            {
                Dissolve.Clear();
            }

            Frame = Math.Clamp(TargetFrame, 0, Math.Max(0, Scene.FrameCount - 1));
            FrameRemainder = 0;
            FadeWaitFrames = 0;
            PendingSignal = string.Empty;
            PromptChoice = null;
            ShownPrompt = null;
            DicMissCountByGroup.Clear();
            IdleSeconds = Frame / Timeline.FramesPerSeconds;
            DialogueHoldFrames = 0;
            Array.Clear(ArrayDialogueHoldFramesAtCue, 0, ArrayDialogueHoldFramesAtCue.Length);
            PageMotion = null;
            PageMotionFrames = 0;
            PageSkipSpeed = 0;
            StoryOffset = Stage.Motion.GetStoryOffset(Frame);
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
            if (Dissolve != null)
            {
                float StoryFrame = GetStoryFrame(Frame + Convert.ToSingle(FrameRemainder));
                SceneCameraCut CameraCut = Stage.Motion.GetCameraCut(StoryFrame, out int CutStoryFrame);
                Dissolve.Update(CameraCut, StoryFrame - CutStoryFrame, ElapsedSeconds * Timeline.FramesPerSeconds);
            }

            Audio.Update(ElapsedSeconds);
            UpdateDialogueAnimations(ElapsedSeconds);
            UpdateCustomEvents(ElapsedSeconds);
            HoldVideoWithSceneClock(WaitingForConfirm || !string.IsNullOrEmpty(PendingSignal));
            bool PassesPage = ConfirmPressed && PromptGuardSeconds <= 0;
            PromptGuardSeconds = Math.Max(0, PromptGuardSeconds - ElapsedSeconds);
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
                double ElapsedFrames = ElapsedSeconds * Timeline.FramesPerSeconds;
                // The clips keep playing through the dialogue: a page's motion advances their clock itself, the rest of the wait is held time.
                DialogueHoldFrames += ElapsedFrames - AdvancePageMotion(ElapsedFrames);
                DialogueCursorFrames += ElapsedSeconds * Timeline.FramesPerSeconds;
                UpdateDialogueVoice(ElapsedSeconds);
                UpdateWaitingDialogue(ElapsedSeconds, PassesPage, ConfirmHeld);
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
                if (PromptChoice != null && Frame == PromptChoice.Frame)
                {
                    GivePromptAnswer();
                }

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
                if (PromptResult != SceneButtonPrompt.Results.Pending)
                {
                    PromptResultFrames++;
                }

                // Cue times stay on the scene clock. Clip sampling includes time spent in dialogue.
                DialogueHoldFrames = Math.Floor(DialogueHoldFrames);
                ArrayDialogueHoldFramesAtCue[Frame + StoryOffset] = Convert.ToInt32(DialogueHoldFrames);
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

                AskPromptAtFrame();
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
                if (VideoCue.IsPlaying(TargetFrame) && VideoCue.TakesOver(LatestCue))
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
        /// Moves the scene to the next choice asked during the playing video. Without one, to the frame where the video ends, or to the next scene when the video ends this one.
        /// </summary>
        public void SkipVideo()
        {
            if (PromptChoice != null)
            {
                // The player still has to press the button.
                return;
            }

            int VideoEndFrame = PlayingVideoCue.Frame + Convert.ToInt32(Math.Ceiling(PlayingVideo.Duration.TotalSeconds * Timeline.FramesPerSeconds));
            int FirstFrame = Frame + 1;
            if (ActiveDialogue != null && AsksPlayer() && ActiveDialogue.Frame == Frame)
            {
                FirstFrame = Frame;
            }

            SceneChoice NextChoice = Scene.GetNextChoice(FirstFrame);
            if (NextChoice != null && NextChoice.AskedFrame < VideoEndFrame)
            {
                if (ActiveDialogue != null && ActiveDialogue == NextChoice.Dialogue && DialoguePageIndex == ActiveDialogue.ListPage.Count - 1)
                {
                    DialogueRevealFrames = FullDialogueRevealFrames;
                    return;
                }

                Audio.StopAll();
                GoToChoice(NextChoice);
                return;
            }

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
            Audio.PlayMusicAtFrame(Stage.Motion.GetStoryAudio(), Frame + StoryOffset);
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
                // Paused any sooner, a video that just started would show nothing.
                if (ScenePlayer.LatestFramePosition >= VideoStartPosition)
                {
                    ScenePlayer.Pause();
                }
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
                    if (DialogueCue.OnlyDecides())
                    {
                        TakeAutomaticAnswer(new SceneChoice(DialogueCue));
                    }
                    else
                    {
                        StartDialogue(DialogueCue, 0, 0);
                    }

                    return;
                }
            }
        }

        /// <summary>
        /// Goes on with what the scene decides by itself, on the same frame. Without any answer to take, it goes on as if nothing was there.
        /// </summary>
        private void TakeAutomaticAnswer(SceneChoice DecidedChoice)
        {
            SceneAnswer TakenAnswer = DecidedChoice.GetAutomaticAnswer(ListChosenAnswer, PlayedStory);
            if (TakenAnswer != null)
            {
                GiveAnswer(DecidedChoice, DecidedChoice.Frame, TakenAnswer);
            }
        }

        private void StartDialogue(SceneDialogue DialogueCue, int PageIndex, int PageFrame)
        {
            ActiveDialogue = DialogueCue;
            WaitingForConfirm = DialogueCue.WaitForConfirm;
            DialogueStartupUpdates = 0;
            DialogueCanReveal = false;
            OfferAnswers();
            AnswerWaitFrames = 0;
            ShowDialoguePage(PageIndex, PageFrame, true);
        }

        private void ShowDialoguePage(int PageIndex, int PageFrame, bool PlayVoice)
        {
            StopVoice();
            DialoguePageIndex = PageIndex;
            DialoguePageFrames = 0;
            LineExpressionTime = 0;
            DialogueRevealFrames = 0;
            if (WaitingForConfirm)
            {
                StartPageMotion(PageFrame);
            }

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

        private void ScrubToFirstPageMotion()
        {
            PageMotion = Stage.Motion.GetPageSegment(DialoguePage);
            if (PageMotion != null)
            {
                StoryOffset = PageMotion.StoryStart - Frame;
            }
        }

        private void StartPageMotion(int StartFrame)
        {
            FinishPageMotion();
            PageMotion = Stage.Motion.GetPageSegment(DialoguePage);
            if (PageMotion != null)
            {
                // The page starts on the next story frame at the same moment, so the clips' clock gives that frame back.
                DialogueHoldFrames = Math.Floor(DialogueHoldFrames) - (PageMotion.StoryStart - Frame - StoryOffset);
                StoryOffset = PageMotion.StoryStart - Frame;
                ArrayDialogueHoldFramesAtCue[PageMotion.StoryStart] = Convert.ToInt32(DialogueHoldFrames);
                MovePageTo(Math.Min(StartFrame, PageMotion.Length));
                Audio.PlayCues(PageMotion.Timeline.ListAudio, PageFrame);
            }
        }

        /// <summary>
        /// Leaves the page on the last pose of its timeline.
        /// </summary>
        private void FinishPageMotion()
        {
            if (PageMotion != null)
            {
                StoryOffset = PageMotion.StoryStart + PageMotion.Length - Frame;
                PageMotion = null;
            }

            PageMotionFrames = 0;
            PageSkipSpeed = 0;
        }

        /// <summary>
        /// Plays the page's timeline and returns how many of the elapsed frames it used; the others are spent waiting on its last pose.
        /// </summary>
        private double AdvancePageMotion(double ElapsedFrames)
        {
            if (PageMotion == null || PageMotionFrames >= PageMotion.Length)
            {
                return 0;
            }

            int PreviousFrame = PageFrame;
            if (PageSkipSpeed > 0)
            {
                MovePageTo(Math.Min(PageMotion.Length, PageMotionFrames + ElapsedFrames * PageSkipSpeed));
                for (int F = PreviousFrame + 1; F <= PageFrame; F++)
                {
                    Audio.PlaySkippedCues(PageMotion.Timeline.ListAudio, F);
                }

                return ElapsedFrames;
            }

            double UsedFrames = Math.Min(ElapsedFrames, PageMotion.Length - PageMotionFrames);
            MovePageTo(PageMotionFrames + UsedFrames);
            for (int F = PreviousFrame + 1; F <= PageFrame; F++)
            {
                Audio.PlayCues(PageMotion.Timeline.ListAudio, F);
            }

            return UsedFrames;
        }

        private void MovePageTo(double NextMotionFrames)
        {
            int LastFrame = Convert.ToInt32(Math.Floor(NextMotionFrames));
            for (int F = PageFrame + 1; F <= LastFrame; F++)
            {
                ArrayDialogueHoldFramesAtCue[PageMotion.StoryStart + F] = Convert.ToInt32(DialogueHoldFrames);
            }

            PageMotionFrames = NextMotionFrames;
        }

        /// <summary>
        /// The moment of the motion for a scene frame being drawn, page timelines included.
        /// </summary>
        private float GetStoryFrame(float SceneFrame)
        {
            return SceneFrame + StoryOffset + Convert.ToSingle(PageMotionFrames);
        }

        private void StartDialogueVoice()
        {
            VoicePending = false;
            PlayingVoice.SetLoop(false);
            PlayingVoice.Play(DialoguePage.VoiceVolume);
        }

        private void UpdateDialogueVoice(double ElapsedSeconds)
        {
            DialoguePageFrames += ElapsedSeconds * Timeline.FramesPerSeconds;
            LineExpressionTime += ElapsedSeconds * Timeline.FramesPerSeconds;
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

            if (PageSkipSpeed > 0)
            {
                if (PageMotionFrames >= PageMotion.Length)
                {
                    ShowNextPage();
                }

                return;
            }

            if (ChoosingAnswer)
            {
                AnswerWaitFrames += ElapsedSeconds * Timeline.FramesPerSeconds;
                if (ConfirmPressed && AnswerWaitFrames >= AnswerDelay)
                {
                    ChooseAnswer(SelectedAnswerIndex);
                }

                return;
            }

            if (ConfirmPressed)
            {
                Audio.PlaySound(ActiveDialogue.ConfirmSoundPath, ActiveDialogue.ConfirmSoundVolume);
                if (DialogueRevealFrames < FullDialogueRevealFrames)
                {
                    DialogueRevealFrames = FullDialogueRevealFrames;
                }
                else
                {
                    LeavePage();
                }
            }
            else
            {
                DialogueRevealFrames = Math.Min(FullDialogueRevealFrames, DialogueRevealFrames + GetRevealFrames(ElapsedSeconds * Timeline.FramesPerSeconds));
            }
        }

        /// <summary>
        /// Shows the next page, once the rest of this one's motion has quickly played.
        /// </summary>
        private void LeavePage()
        {
            if (PageMotion != null && PageMotionFrames < PageMotion.Length)
            {
                PageSkipSpeed = Math.Max(1, (PageMotion.Length - PageMotionFrames) / PageSkipDuration);
            }
            else
            {
                ShowNextPage();
            }
        }

        /// <summary>
        /// Moves the selection in the list of answers, from the last one back to the first.
        /// </summary>
        public void MoveAnswerSelection(int Step)
        {
            if (ChoosingAnswer)
            {
                int AnswerCount = ListOfferedAnswer.Count;
                SelectedAnswerIndex = (SelectedAnswerIndex + Step + AnswerCount) % AnswerCount;
            }
        }

        /// <summary>
        /// Gives the player's answer to the dialogue on screen, counted among those offered. The scene goes on with it.
        /// </summary>
        public void ChooseAnswer(int AnswerIndex)
        {
            if (ChoosingAnswer && PromptGuardSeconds <= 0)
            {
                SelectedAnswerIndex = AnswerIndex;
                Audio.PlaySound(ActiveDialogue.ConfirmSoundPath, ActiveDialogue.ConfirmSoundVolume);
                LeavePage();
            }
        }

        /// <summary>
        /// The answer shown at a point of the canvas; -1 when there is none.
        /// </summary>
        public int GetAnswerAt(Rectangle Canvas, Vector2 CanvasPoint)
        {
            if (!ChoosingAnswer || FreeCamera != null)
            {
                return -1;
            }

            return GetAnswerMenu().GetAnswerAt(Canvas, ListOfferedAnswer, CanvasPoint);
        }

        /// <summary>
        /// One of the answers offered by the dialogue on screen.
        /// </summary>
        public SceneAnswer GetOfferedAnswer(int AnswerIndex)
        {
            return ListOfferedAnswer[AnswerIndex];
        }

        private SceneAnswerMenu GetAnswerMenu()
        {
            if (AnswerMenu == null)
            {
                AnswerMenu = new SceneAnswerMenu(Content);
            }

            return AnswerMenu;
        }

        private void GoOnWithAnswer()
        {
            SceneDialogue AskingDialogue = ActiveDialogue;
            SceneAnswer GivenAnswer = ListOfferedAnswer[SelectedAnswerIndex];
            EndDialogue();
            GiveAnswer(new SceneChoice(AskingDialogue), AskingDialogue.Frame, GivenAnswer);
        }

        private void AskPromptAtFrame()
        {
            if (PromptChoice != null)
            {
                return;
            }

            PromptChoice = Scene.GetPromptChoiceOnFrame(Frame);
            if (PromptChoice != null)
            {
                ShownPrompt = PromptChoice.Prompt;
                PromptProgress = new ScenePromptProgress(ShownPrompt);
                PromptFollowedFrame = Frame;
                PromptResult = SceneButtonPrompt.Results.Pending;
            }
        }

        /// <summary>
        /// Has the buttons to press drawn with the look of a game. The playback disposes of it.
        /// </summary>
        public void SetPromptDisplay(ScenePromptDisplay GameDisplay)
        {
            if (PromptDisplay != null)
            {
                PromptDisplay.Dispose();
            }

            PromptDisplay = GameDisplay;
        }

        /// <summary>
        /// Lets one read the texts while the screen is black or white. Without this, a fade hides them with the stage.
        /// </summary>
        public void KeepTextsOverFades()
        {
            AreTextsOverFades = true;
        }

        // Whether what the player does counts: the scene asks for something, still misses it, and nothing else holds it.
        private bool FollowsPrompt()
        {
            bool IsSceneHeld = WaitingForConfirm || !string.IsNullOrEmpty(PendingSignal);
            return PromptChoice != null && PromptResult == SceneButtonPrompt.Results.Pending && !IsSceneHeld;
        }

        /// <summary>
        /// Tells the scene what the player does with the controls of the game.
        /// </summary>
        public void FollowInput(ScenePromptInput Input)
        {
            if (!FollowsPrompt())
            {
                return;
            }

            double PlayedFrame = Frame + FrameRemainder;
            bool IsPressed = PromptProgress.Follow(Input, PlayedFrame - PromptFollowedFrame);
            PromptFollowedFrame = PlayedFrame;
            CountPromptProgress(IsPressed);
        }

        /// <summary>
        /// Presses the button the scene asks for once, whichever it is in the game, or does the whole gesture. For an editor.
        /// </summary>
        public void PressAskedButton()
        {
            if (!FollowsPrompt())
            {
                return;
            }

            bool IsPress = PromptChoice.Prompt.Action == SceneButtonPrompt.Actions.Press;
            if (IsPress)
            {
                PromptProgress.Press();
            }
            else
            {
                PromptProgress.Complete();
            }

            CountPromptProgress(IsPress);
        }

        private void CountPromptProgress(bool IsPressed)
        {
            // A gesture is heard once it is done, a button each time it is pressed.
            if (IsPressed || PromptProgress.IsDone())
            {
                Audio.PlaySound(PromptChoice.Prompt.PressSoundPath, PromptChoice.Prompt.PressSoundVolume);
            }

            if (!PromptProgress.IsDone())
            {
                return;
            }

            SetPromptResult(SceneButtonPrompt.Results.Success);
            if (PromptChoice.Prompt.GoesOnAtOnce && PromptChoice.ListAnswer.Count > 0)
            {
                GivePromptAnswer();
            }
        }

        /// <summary>
        /// The share of its time the player still has to press the button asked for, from one down to zero.
        /// </summary>
        public float GetPromptTimeLeft()
        {
            float ElapsedFrames = Frame - PromptChoice.AskedFrame + Convert.ToSingle(Math.Min(FrameRemainder, 1));
            return 1 - ElapsedFrames / (PromptChoice.Frame - PromptChoice.AskedFrame + 1);
        }

        private void SetPromptResult(SceneButtonPrompt.Results Result)
        {
            PromptResult = Result;
            PromptResultFrames = 0;
        }

        private void GivePromptAnswer()
        {
            SceneChoice AnsweredChoice = PromptChoice;
            SceneButtonPrompt AnsweredPrompt = PromptChoice.Prompt;
            PromptChoice = null;
            PromptGuardSeconds = PromptGuardDuration;
            int MissCount;
            DicMissCountByGroup.TryGetValue(AnsweredPrompt.Group, out MissCount);
            if (PromptResult == SceneButtonPrompt.Results.Pending)
            {
                SetPromptResult(SceneButtonPrompt.Results.Failure);
                MissCount++;
            }

            if (AnsweredChoice.ListAnswer.Count == 0)
            {
                DicMissCountByGroup[AnsweredPrompt.Group] = MissCount;
                return;
            }

            DicMissCountByGroup.Remove(AnsweredPrompt.Group);
            GiveAnswer(AnsweredChoice, Frame, AnsweredPrompt.GetGivenAnswer(MissCount));
        }

        private void GiveAnswer(SceneChoice AnsweredChoice, int AnswerFrame, SceneAnswer GivenAnswer)
        {
            ListChosenAnswer.Add(new SceneGivenAnswer(GivenAnswer, AnswerFrame));
            ShowScene(SceneRoute.CreateAnsweredScene(Scene, AnsweredChoice, AnswerFrame, GivenAnswer, OpenAnswer));
            if (AnswerChosen != null)
            {
                AnswerChosen(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Skips to the next choice of the scene and of those it chains to. False when the player has nothing left to answer: the scene can end.
        /// </summary>
        public bool SkipToChoice()
        {
            bool HasChoice = false;
            foreach (CinematicStage LoadedStage in ListStage)
            {
                HasChoice |= LoadedStage.JoinedScene.GetNextChoice(0) != null;
            }

            if (!HasChoice)
            {
                return false;
            }

            if (PromptChoice != null)
            {
                // The player still has to press the button.
                return true;
            }

            int FirstFrame = Frame + 1;
            if (ActiveDialogue != null && ListOfferedAnswer.Count > 0 && ActiveDialogue.Frame == Frame)
            {
                if (AsksPlayer() && DialoguePageIndex == ActiveDialogue.ListPage.Count - 1)
                {
                    DialogueRevealFrames = FullDialogueRevealFrames;
                    return true;
                }

                FirstFrame = Frame;
            }

            Audio.StopAll();
            SceneChoice AskedChoice = SkipToQuestion(FirstFrame);
            for (int S = 0; S < ListStage.Count && AskedChoice == null && !string.IsNullOrEmpty(Scene.NextScene.ScenePath); S++)
            {
                PlaceWorldCharactersAtEnd();
                ClearStage();
                SetStage(GetLoadedStage(Scene.NextScene.ScenePath));
                Stage.StartFromWorld();
                AskedChoice = SkipToQuestion(0);
            }

            if (AskedChoice == null)
            {
                return false;
            }

            GoToChoice(AskedChoice);
            return true;
        }

        // A dialogue is shown on its last page, a button is asked for from the start of its time.
        private void GoToChoice(SceneChoice AskedChoice)
        {
            SetFrame(AskedChoice.AskedFrame);
            if (AskedChoice.Dialogue != null)
            {
                PlayPage(AskedChoice.Dialogue, AskedChoice.Dialogue.ListPage.Count - 1, 0);
            }
            else
            {
                StartAudioAt(Frame + StoryOffset);
                StartFramePlayback();
            }
        }

        /// <summary>
        /// The next dialogue of the scene that leaves a choice to the player, or the next button to press, once the answers the scene takes by itself before it are given; null when there is none.
        /// </summary>
        private SceneChoice SkipToQuestion(int FirstFrame)
        {
            SceneChoice NextChoice = Scene.GetNextChoice(FirstFrame);
            while (NextChoice != null)
            {
                if (NextChoice.AsksPlayer(ListChosenAnswer, PlayedStory))
                {
                    return NextChoice;
                }

                SceneAnswer AutomaticAnswer = NextChoice.GetAutomaticAnswer(ListChosenAnswer, PlayedStory);
                if (AutomaticAnswer != null)
                {
                    if (ActiveDialogue != null)
                    {
                        EndDialogue();
                    }

                    GiveAnswer(NextChoice, NextChoice.Frame, AutomaticAnswer);
                }

                NextChoice = Scene.GetChoiceAfter(NextChoice);
            }

            return null;
        }

        private void ShowNextPage()
        {
            if (DialoguePageIndex + 1 < ActiveDialogue.ListPage.Count)
            {
                ShowDialoguePage(DialoguePageIndex + 1, 0, true);
            }
            else if (ListOfferedAnswer.Count > 0)
            {
                GoOnWithAnswer();
            }
            else
            {
                EndDialogue();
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
                ShowDialoguePage(PageIndex, 0, PlayVoice);
            }
            else if (BoxSetsTextSpeed)
            {
                DialogueRevealFrames += GetRevealFrames(1);
            }

            long PageStartFrame = (Convert.ToInt64(PageIndex) * Duration + PageCount - 1) / PageCount;
            if (!PlayVoice)
            {
                DialoguePageFrames = ElapsedFrames - PageStartFrame;
            }

            if (!BoxSetsTextSpeed)
            {
                DialogueRevealFrames = ElapsedFrames - PageStartFrame;
            }
        }

        /// <summary>
        /// Sets the speed of the text from now on, until the box is replaced. Called by the timeline of the box being shown.
        /// </summary>
        public void SetBoxTextSpeed(float LettersPerFrame, bool ShowsSpacesAtOnce)
        {
            // Loading an animation also runs its first frame, before any box is shown.
            if (BoxAnimation == null)
            {
                return;
            }

            BoxSetsTextSpeed = true;
            BoxLettersPerFrame = LettersPerFrame;
            BoxShowsSpacesAtOnce = ShowsSpacesAtOnce;
        }

        // The frames of text shown in some frames of the scene, at the dialogue's own speed.
        private double GetRevealFrames(double ElapsedFrames)
        {
            if (!BoxSetsTextSpeed)
            {
                return ElapsedFrames;
            }

            return ElapsedFrames * BoxLettersPerFrame * ActiveDialogue.RevealFramesPerCharacter;
        }

        // The characters that take time to appear.
        private int GetTimedCharacterCount(string Text)
        {
            if (!BoxShowsSpacesAtOnce)
            {
                return Text.Length;
            }

            int TimedCharacterCount = 0;
            foreach (char ActiveCharacter in Text)
            {
                if (!char.IsWhiteSpace(ActiveCharacter))
                {
                    TimedCharacterCount++;
                }
            }

            return TimedCharacterCount;
        }

        private void EndDialogue()
        {
            StopVoice();
            FinishPageMotion();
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

        /// <summary>
        /// Draws the scene. A world that changes the finished stage does the same with a step of its own after each DrawShot.
        /// </summary>
        public void Draw(CustomSpriteBatch g, Rectangle Canvas)
        {
            g.End();
            float LeavingOpacity = GetLeavingOpacity();
            if (LeavingOpacity > 0 && !HasLeavingPicture())
            {
                BeginLeavingPicture();
                DrawShot(g, Canvas);
                KeepLeavingPicture();
            }

            DrawShot(g, Canvas);
            if (LeavingOpacity > 0)
            {
                LayLeavingPicture(g, LeavingOpacity);
            }

            DrawOverShot(g, Canvas);
        }

        /// <summary>
        /// Draws the stage through the camera of the frame, or through the world's own camera when the scene has none there. The sprite batch must be ended.
        /// </summary>
        public void DrawShot(CustomSpriteBatch g, Rectangle Canvas)
        {
            if (World == null)
            {
                Device.Clear(Color.Black);
            }

            float SampleFrame = GetSampleFrame();
            if (FreeCamera != null)
            {
                GetCameraMatrices(FreeCamera, SampleFrame, Canvas, out Matrix FreeView, out Matrix FreeProjection);
                DrawStage(g, FreeView, FreeProjection, SampleFrame);
                return;
            }

            SceneCameraCut CameraCut = Stage.Motion.GetCameraCut(GetStoryFrame(SampleFrame));
            if (CameraCut != null)
            {
                SceneCameraPose CameraPose = GetCameraPose(CameraCut.CameraName, SampleFrame);
                GetCameraMatrices(CameraPose, SampleFrame, Canvas, out Matrix View, out Matrix Projection);
                DrawStagePicture(g, View, Projection, GetFocus(CameraCut.CameraName, View, SampleFrame), SampleFrame);
            }
            else if (World != null)
            {
                DrawStagePicture(g, World.View, World.Projection, new SceneFocus(), SampleFrame);
            }
        }

        /// <summary>
        /// Draws what goes over the stage: videos, pictures, texts, fades and buttons. Leaves the sprite batch begun.
        /// </summary>
        public void DrawOverShot(CustomSpriteBatch g, Rectangle Canvas)
        {
            if (FreeCamera != null)
            {
                g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
                return;
            }

            if (PlayingVideo != null)
            {
                DrawVideo(g, Canvas);
            }

            if (Scene.ListOverlay.Count != 0)
            {
                DrawOverlays(g, Canvas, GetSampleFrame());
            }

            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            DrawCustomEvents(g);
            if (!AreTextsOverFades)
            {
                DrawDialogue(g, Canvas);
            }

            DrawScreenFade(g, Canvas, Frame + Convert.ToSingle(Math.Min(FrameRemainder, 1)));
            if (AreTextsOverFades)
            {
                DrawDialogue(g, Canvas);
            }

            if (ShownPrompt != null)
            {
                // An editor can add the first button of a scene that is already playing.
                if (PromptDisplay == null)
                {
                    PromptDisplay = new ScenePromptDisplay(Device, Content);
                }

                PromptDisplay.Draw(g, Canvas, this);
            }
        }

        // The stage stops while the screen closes.
        private float GetSampleFrame()
        {
            if (ClosingFade != null)
            {
                return Frame;
            }

            return Frame + Convert.ToSingle(Math.Min(FrameRemainder, 1));
        }

        /// <summary>
        /// How much of the previous camera's last picture is still over the stage, from 1 to 0. A change without a camera before it has nothing to fade out.
        /// </summary>
        public float GetLeavingOpacity()
        {
            if (Dissolve == null || FreeCamera != null)
            {
                return 0;
            }

            SceneCameraCut CameraCut = Stage.Motion.GetCameraCut(GetStoryFrame(Frame), out int CutStoryFrame);
            if (CameraCut == null || CameraCut.DissolveFrames <= 0 || CutStoryFrame <= 0)
            {
                return 0;
            }

            if (World == null && Stage.Motion.GetCameraCut(CutStoryFrame - 1) == null)
            {
                return 0;
            }

            float StoryFrame = GetStoryFrame(Frame + Convert.ToSingle(Math.Min(FrameRemainder, 1)));
            return Dissolve.GetOpacity(CameraCut, StoryFrame - CutStoryFrame);
        }

        public bool HasLeavingPicture()
        {
            return Dissolve.HasPicture(GetCurrentCameraCut());
        }

        /// <summary>
        /// Goes back to the last frame of the previous camera and has it drawn into its picture, until KeepLeavingPicture.
        /// </summary>
        public void BeginLeavingPicture()
        {
            Stage.Motion.GetCameraCut(GetStoryFrame(Frame), out int CutStoryFrame);
            Dissolve.Begin(GetCurrentCameraCut());
            PlayedFrame = Frame;
            PlayedFrameRemainder = FrameRemainder;
            PlayedPageMotionFrames = PageMotionFrames;
            // The page under way goes back first, then the scene. Pages already read can hold more frames than the scene has before them.
            double EarlierFrames = GetStoryFrame(Frame) - (CutStoryFrame - 1);
            double EarlierPageFrames = Math.Min(EarlierFrames, PageMotionFrames);
            int EarlierSceneFrames = Math.Min(Frame, Convert.ToInt32(EarlierFrames - EarlierPageFrames));
            Frame -= EarlierSceneFrames;
            PageMotionFrames -= EarlierFrames - EarlierSceneFrames;
            FrameRemainder = 0;
        }

        /// <summary>
        /// Comes back to the frame being played.
        /// </summary>
        public void KeepLeavingPicture()
        {
            Dissolve.Keep();
            Frame = PlayedFrame;
            FrameRemainder = PlayedFrameRemainder;
            PageMotionFrames = PlayedPageMotionFrames;
        }

        /// <summary>
        /// Lays the previous camera's last picture over the stage. The sprite batch must be ended.
        /// </summary>
        public void LayLeavingPicture(CustomSpriteBatch g, float Opacity)
        {
            Dissolve.Lay(g, Opacity);
        }

        private void GetCameraMatrices(SceneCameraPose CameraPose, float SampleFrame, Rectangle Canvas, out Matrix View, out Matrix Projection)
        {
            Vector3 Eye = CameraPose.Position;
            Vector3 LookAt = CameraPose.Target;
            if (FreeCamera == null)
            {
                ApplyCameraShake(SampleFrame, ref Eye, ref LookAt);
            }

            if (Vector3.DistanceSquared(Eye, LookAt) < 0.0001f)
            {
                Eye += Vector3.Backward;
            }

            Vector3 CameraUp = Vector3.Up;
            if (Math.Abs(Vector3.Dot(Vector3.Normalize(Eye - LookAt), CameraUp)) > 0.999f)
            {
                CameraUp = Vector3.Backward;
            }

            if (CameraPose.Roll != 0)
            {
                CameraUp = Vector3.Transform(CameraUp, Matrix.CreateFromAxisAngle(Vector3.Normalize(LookAt - Eye), MathHelper.ToRadians(CameraPose.Roll)));
            }

            float NearPlane = SceneNearPlane;
            float FarPlane = SceneFarPlane;
            if (World != null)
            {
                NearPlane = World.NearPlane;
                FarPlane = World.FarPlane;
            }

            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                NearPlane = ModelPainter.GetNearPlane(NearPlane);
                FarPlane = ModelPainter.GetFarPlane(FarPlane);
            }

            View = Matrix.CreateLookAt(Eye, LookAt, CameraUp);
            Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(Math.Clamp(CameraPose.FieldOfView, 1, 120)), Canvas.Width / (float)Canvas.Height, NearPlane, FarPlane);
        }

        /// <summary>
        /// The camera of the frame on screen. False when the scene shows no camera there.
        /// </summary>
        public bool GetCurrentCameraMatrices(Rectangle Canvas, out Matrix View, out Matrix Projection)
        {
            if (FreeCamera != null)
            {
                GetCameraMatrices(FreeCamera, Frame, Canvas, out View, out Projection);
                return true;
            }

            SceneCameraCut CameraCut = Stage.Motion.GetCameraCut(GetStoryFrame(Frame));
            if (CameraCut == null)
            {
                View = Matrix.Identity;
                Projection = Matrix.Identity;
                return false;
            }

            GetCameraMatrices(GetCameraPose(CameraCut.CameraName, Frame), Frame, Canvas, out View, out Projection);
            return true;
        }

        /// <summary>
        /// The scene's own camera on the frame on screen, even while a free camera is looked through. False when the scene shows no camera there.
        /// </summary>
        public bool GetSceneCamera(Rectangle Canvas, out SceneCameraPose CameraPose, out Matrix View)
        {
            CameraPose = null;
            View = Matrix.Identity;
            SceneCameraCut CameraCut = GetCurrentCameraCut();
            if (CameraCut == null)
            {
                return false;
            }

            CameraPose = GetCameraPose(CameraCut.CameraName, Frame);
            GetCameraMatrices(CameraPose, Frame, Canvas, out View, out Matrix Projection);
            return true;
        }

        /// <summary>
        /// The name of the model or animation seen at a point of the canvas; empty when there is none.
        /// Every object is drawn on that single pixel with a shared depth, so the last one to change it is the one in front. A character the world lent is drawn by the
        /// world and is never found.
        /// </summary>
        public string GetObjectAt(Rectangle Canvas, Vector2 CanvasPoint)
        {
            string ObjectName = string.Empty;
            bool HiddenByVideo = PlayingVideo != null && FreeCamera == null;
            if (HiddenByVideo || !Canvas.Contains(CanvasPoint) || !GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return ObjectName;
            }

            float PixelX = (CanvasPoint.X - Canvas.X + 0.5f) * 2 / Canvas.Width - 1;
            float PixelY = 1 - (CanvasPoint.Y - Canvas.Y + 0.5f) * 2 / Canvas.Height;
            Matrix PixelProjection = Projection * Matrix.CreateTranslation(-PixelX, -PixelY, 0) * Matrix.CreateScale(Canvas.Width, Canvas.Height, 1);
            using RenderTarget2D PixelTarget = new RenderTarget2D(Device, 1, 1, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            Device.SetRenderTarget(PixelTarget);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Transparent, 1, 0);
            ModelEffect.FogEnabled = false;
            // Effects come first: their transparent parts leave no depth, so a model behind a glow can still be reached.
            foreach (KeyValuePair<SceneAnimation, WorldAnimation> PlayingAnimation in DicPlayingAnimation)
            {
                DrawStageAnimation(PlayingAnimation.Key, PlayingAnimation.Value, View, PixelProjection, Frame, null, false);
                if (TakeDrawnPixel(PixelTarget))
                {
                    ObjectName = PlayingAnimation.Key.Name;
                }
            }

            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.WorldCharacter != null)
                {
                    continue;
                }

                DrawModel(StageObject, Frame, View, PixelProjection, false, false);
                if (TakeDrawnPixel(PixelTarget))
                {
                    ObjectName = StageObject.Placement.Name;
                }
            }

            Device.SetRenderTarget(null);
            return ObjectName;
        }

        /// <summary>
        /// Whether something was drawn on the pixel since the last call. Its depth stays for what is drawn next.
        /// </summary>
        private bool TakeDrawnPixel(RenderTarget2D PixelTarget)
        {
            Color[] ArrayPixel = new Color[1];
            Device.SetRenderTarget(null);
            PixelTarget.GetData(ArrayPixel);
            Device.SetRenderTarget(PixelTarget);
            Device.Clear(ClearOptions.Target, Color.Transparent, 1, 0);
            return ArrayPixel[0] != Color.Transparent;
        }

        /// <summary>
        /// Where an object is on the frame on screen, and the space its position keys are in: that of the model holding it, or the scene's.
        /// </summary>
        public bool GetObjectPlacement(string ObjectName, out Vector3 Position, out Matrix HolderWorld)
        {
            HolderWorld = Matrix.Identity;
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ObjectName)
                {
                    Position = GetModelWorld(StageObject, Frame, 0).Translation;
                    CinematicStageModel Holder = GetHolder(StageObject, GetStoryFrame(Frame), out int HolderNodeIndex);
                    if (Holder != null)
                    {
                        HolderWorld = GetNodeWorld(Holder, HolderNodeIndex, Frame, 1);
                    }

                    return true;
                }
            }

            foreach (SceneAnimation AnimationCue in DicPlayingAnimation.Keys)
            {
                if (AnimationCue.Name == ObjectName)
                {
                    Position = GetObjectTransform(ObjectName, CinematicScene.ReadVector(AnimationCue.PositionText, Vector3.Zero), Quaternion.Identity, Vector3.One, Frame).Translation;
                    return true;
                }
            }

            Position = Vector3.Zero;
            return false;
        }

        /// <summary>
        /// Where a node of a model is on the frame on screen, or the model itself without a node; the scene's own space when nothing has that name.
        /// </summary>
        public Matrix GetNodeWorld(string ModelName, int NodeIndex)
        {
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ModelName)
                {
                    return GetNodeWorld(StageObject, NodeIndex, Frame, 0);
                }
            }

            return Matrix.Identity;
        }

        /// <summary>
        /// The model that holds an object on the frame on screen, and the node it is held by; an empty name for an object nothing holds.
        /// </summary>
        public string GetHolderName(string ObjectName, out int NodeIndex)
        {
            NodeIndex = -1;
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ObjectName)
                {
                    CinematicStageModel Holder = GetHolder(StageObject, GetStoryFrame(Frame), out NodeIndex);
                    if (Holder != null)
                    {
                        return Holder.Placement.Name;
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Where the keys put an object on the frame on screen, in the space of the model holding it.
        /// </summary>
        public Matrix GetObjectPlace(string ObjectName)
        {
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ObjectName)
                {
                    return GetKeyedTransform(StageObject, Frame);
                }
            }

            return Matrix.Identity;
        }

        /// <summary>
        /// The rotation the keys give an object on the frame on screen, in the space of the model holding it.
        /// </summary>
        public Quaternion GetObjectRotation(string ObjectName)
        {
            Quaternion InitialRotation = Quaternion.Identity;
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ObjectName)
                {
                    InitialRotation = StageObject.Placement.GetPlacedRotation();
                    if (StageObject.WorldCharacter != null)
                    {
                        InitialRotation = StageObject.StartRotation;
                    }

                    break;
                }
            }

            return Stage.Motion.GetObjectRotation(ObjectName, InitialRotation, GetStoryFrame(Frame));
        }

        /// <summary>
        /// The camera change in effect on the frame on screen; null when the scene shows no camera there.
        /// </summary>
        public SceneCameraCut GetCurrentCameraCut()
        {
            return Stage.Motion.GetCameraCut(GetStoryFrame(Frame));
        }

        /// <summary>
        /// Where the keys of a camera put it on the frame on screen, before it follows any object.
        /// </summary>
        public SceneCameraPose GetKeyedCameraPose(string CameraName)
        {
            float StoryFrame = GetStoryFrame(Frame);
            Vector3 KeyedPosition = Stage.Motion.GetCameraPosition(CameraName, StoryFrame);
            Vector3 KeyedTarget = Stage.Motion.GetCameraTarget(CameraName, StoryFrame);
            return new SceneCameraPose(KeyedPosition, KeyedTarget, Stage.Motion.GetCameraFieldOfView(CameraName, StoryFrame), Stage.Motion.GetCameraRoll(CameraName, StoryFrame));
        }

        /// <summary>
        /// Takes the keys and placements an editor changed, without loading the scene again. Scrub to a frame afterwards to show them.
        /// </summary>
        public void ReloadPlacements()
        {
            ShownScene = SceneRoute.CreateShownScene(ListStage[0].JoinedScene, SetShownAnswer, OpenAnswer, int.MaxValue, ListShownAnswer, FirstStory);
            Stage.ReloadPlacements();
            PrepareDissolve();
        }

        /// <summary>
        /// What the free camera shows, or the scene's camera on the frame the playback is on, before any shake. A scene without a camera on screen gives the default one.
        /// </summary>
        public SceneCameraPose GetCurrentCameraPose()
        {
            if (FreeCamera != null)
            {
                return new SceneCameraPose(FreeCamera.Position, FreeCamera.Target, FreeCamera.FieldOfView, FreeCamera.Roll);
            }

            SceneCameraCut CameraCut = Stage.Motion.GetCameraCut(GetStoryFrame(Frame));
            if (CameraCut == null)
            {
                return new SceneCameraPose(CinematicScene.DefaultCameraPosition, CinematicScene.DefaultCameraTarget, CinematicScene.DefaultFieldOfView, 0);
            }

            return GetCameraPose(CameraCut.CameraName, Frame);
        }

        /// <summary>
        /// A camera that shows everyone on the stage from head to toe, or everything that stands there when nobody does. It is in front of them, or as close to it as it can be
        /// without a wall in the way. Null on an empty stage.
        /// </summary>
        public SceneCameraPose GetStagePose(Rectangle Canvas)
        {
            List<CinematicStageModel> ListShownModel = new List<CinematicStageModel>();
            bool HasCharacter = false;
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                HasCharacter |= StageObject.Model.AnimationNames.Count > 0;
            }

            const float StandingHeight = 2;
            Vector3 Lowest = new Vector3(float.MaxValue);
            Vector3 Highest = new Vector3(float.MinValue);
            Vector3 Front = Vector3.Zero;
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                // A model without any animation is a part of the place the others stand in.
                if (HasCharacter && StageObject.Model.AnimationNames.Count == 0)
                {
                    continue;
                }

                ListShownModel.Add(StageObject);
                Matrix World = GetModelWorld(StageObject, Frame, 0);
                Vector3 Top = Vector3.Up * StandingHeight;
                Vector3 Side = Vector3.Zero;
                if (StageObject.DrawnModel != null)
                {
                    Top = Vector3.Up * StageObject.DrawnModel.Top;
                    Side = new Vector3(StageObject.DrawnModel.UpperReach);
                }

                Vector3 Reach = Side * World.Right.Length();
                Lowest = Vector3.Min(Lowest, World.Translation - new Vector3(Reach.X, 0, Reach.Z));
                Highest = Vector3.Max(Highest, Vector3.Transform(Top, World) + new Vector3(Reach.X, 0, Reach.Z));
                Vector3 ModelFront = Vector3.TransformNormal(Vector3.Backward, World);
                Front += Vector3.Normalize(new Vector3(ModelFront.X, 0, ModelFront.Z));
            }

            if (ListShownModel.Count == 0)
            {
                return null;
            }

            Vector3 Middle = (Lowest + Highest) * 0.5f;
            Vector3 Size = Highest - Lowest;
            if (Front.Length() < 1)
            {
                // They face each other: they are seen from the side.
                Front = Vector3.Backward;
                if (Size.Z > Size.X)
                {
                    Front = Vector3.Right;
                }
            }

            Front.Normalize();
            SceneCameraPose PreviousCamera = FreeCamera;
            SceneCameraPose BestPose = null;
            int MostSeen = -1;
            foreach (float Pitch in new float[] { 0, 20, 40 })
            {
                foreach (float Yaw in new float[] { 0, 30, -30, 60, -60, 90, -90, 180 })
                {
                    if (MostSeen == ListShownModel.Count)
                    {
                        break;
                    }

                    FreeCamera = CreatePoseAround(Middle, Size, Vector3.Transform(Front, Matrix.CreateRotationY(MathHelper.ToRadians(Yaw))), MathHelper.ToRadians(Pitch), Canvas);
                    int SeenCount = CountSeenModels(ListShownModel, Canvas);
                    if (SeenCount > MostSeen)
                    {
                        MostSeen = SeenCount;
                        BestPose = FreeCamera;
                    }
                }
            }

            FreeCamera = PreviousCamera;
            return BestPose;
        }

        /// <summary>
        /// The camera that shows a whole block of space from one side.
        /// </summary>
        private static SceneCameraPose CreatePoseAround(Vector3 Middle, Vector3 Size, Vector3 Side, float Pitch, Rectangle Canvas)
        {
            const float Margin = 1.3f;
            float HalfAngle = MathF.Tan(MathHelper.ToRadians(CinematicScene.DefaultFieldOfView) * 0.5f);
            float HalfWidth = (Math.Abs(Side.Z) * Size.X + Math.Abs(Side.X) * Size.Z) * 0.5f;
            float HalfDepth = (Math.Abs(Side.X) * Size.X + Math.Abs(Side.Z) * Size.Z) * 0.5f;
            float Distance = Math.Max(Size.Y * 0.5f, HalfWidth * Canvas.Height / Canvas.Width) * Margin / HalfAngle + HalfDepth;
            Vector3 Direction = Side * MathF.Cos(Pitch) + Vector3.Up * MathF.Sin(Pitch);
            return new SceneCameraPose(Middle + Direction * Distance, Middle, CinematicScene.DefaultFieldOfView, 0);
        }

        /// <summary>
        /// Counts the models whose chest nothing hides from the free camera.
        /// </summary>
        private int CountSeenModels(List<CinematicStageModel> ListModel, Rectangle Canvas)
        {
            const float ChestHeight = 0.7f;
            Viewport CanvasView = new Viewport(Canvas);
            int SeenCount = 0;
            foreach (CinematicStageModel StageObject in ListModel)
            {
                if (StageObject.DrawnModel == null || !GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
                {
                    continue;
                }

                Vector3 Chest = Vector3.Transform(Vector3.Up * StageObject.DrawnModel.Top * ChestHeight, GetModelWorld(StageObject, Frame, 0));
                Vector3 CanvasPoint = CanvasView.Project(Chest, Projection, View, Matrix.Identity);
                if (GetObjectAt(Canvas, new Vector2(CanvasPoint.X, CanvasPoint.Y)) == StageObject.Placement.Name)
                {
                    SeenCount++;
                }
            }

            return SeenCount;
        }

        /// <summary>
        /// The animations a model of the scene can play.
        /// </summary>
        public List<string> GetModelClipNames(string ModelName)
        {
            List<string> ListClipName = new List<string>();
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ModelName)
                {
                    ListClipName.AddRange(StageObject.Model.AnimationNames);
                    break;
                }
            }

            return ListClipName;
        }

        /// <summary>
        /// The bones of a model of the scene, each one followed by those attached to it.
        /// </summary>
        public List<string> GetModelBoneNames(string ModelName)
        {
            List<string> ListBoneName = new List<string>();
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ModelName)
                {
                    ListBoneName.AddRange(StageObject.Model.GetNodeNames());
                    break;
                }
            }

            return ListBoneName;
        }

        /// <summary>
        /// The node of a model that has this name; -1 when it has none.
        /// </summary>
        public int GetModelNodeIndex(string ModelName, string NodeName)
        {
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ModelName)
                {
                    List<int> ListNodeIndex = StageObject.Model.GetAttachedNodes(new List<string>() { NodeName });
                    if (ListNodeIndex.Count > 0)
                    {
                        return ListNodeIndex[0];
                    }
                }
            }

            return -1;
        }

        /// <summary>
        /// The bones a gesture moves on the frame on screen, as the two ends of a line for each one: the bone holding it, then itself. The first of a part is held by none and gives twice its own place.
        /// </summary>
        public List<Vector3> GetBoneLines(string ModelName, List<string> ListBoneName)
        {
            List<Vector3> ListLineEnd = new List<Vector3>();
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name != ModelName)
                {
                    continue;
                }

                IPosedModel Model = StageObject.Model;
                DrawModelClip(StageObject, Frame);
                Matrix World = GetModelWorld(StageObject, Frame, 0);
                List<int> ListNodeIndex = Model.GetAttachedNodes(ListBoneName);
                foreach (int NodeIndex in ListNodeIndex)
                {
                    int HoldingIndex = Model.GetHoldingNode(NodeIndex);
                    if (!ListNodeIndex.Contains(HoldingIndex))
                    {
                        HoldingIndex = NodeIndex;
                    }

                    ListLineEnd.Add((Model.GetNodeModelTransform(HoldingIndex) * World).Translation);
                    ListLineEnd.Add((Model.GetNodeModelTransform(NodeIndex) * World).Translation);
                }

                break;
            }

            return ListLineEnd;
        }

        public List<string> GetModelMaterialNames(string ModelName)
        {
            List<string> ListMaterialName = new List<string>();
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ModelName)
                {
                    ListMaterialName.AddRange(StageObject.ListMaterialName);
                    break;
                }
            }

            return ListMaterialName;
        }

        private SceneCameraPose GetCameraPose(string CameraName, float SampleFrame)
        {
            float StoryFrame = GetStoryFrame(SampleFrame);
            Vector3 KeyedPosition = Stage.Motion.GetCameraPosition(CameraName, StoryFrame);
            Vector3 KeyedTarget = Stage.Motion.GetCameraTarget(CameraName, StoryFrame);
            SceneCameraPose CameraPose = new SceneCameraPose(KeyedPosition, KeyedTarget, Stage.Motion.GetCameraFieldOfView(CameraName, StoryFrame), Stage.Motion.GetCameraRoll(CameraName, StoryFrame));

            // Each cue takes over from the view the cues before it give, so going from one to the next never jumps while it blends.
            foreach (SceneCameraFollow FollowCue in Stage.ListCameraFollow)
            {
                if (FollowCue.CameraName == CameraName && FollowCue.IsPlaying(StoryFrame))
                {
                    ApplyCameraFollow(CameraPose, FollowCue, KeyedPosition, KeyedTarget, StoryFrame);
                }
            }

            return CameraPose;
        }

        private void ApplyCameraFollow(SceneCameraPose CameraPose, SceneCameraFollow FollowCue, Vector3 KeyedPosition, Vector3 KeyedTarget, float StoryFrame)
        {
            Vector3 FollowedPosition = KeyedPosition;
            Vector3 FollowedTarget = KeyedTarget;
            if (FollowCue.ObjectName.Length > 0)
            {
                Vector3 ObjectPosition = GetFollowedObjectPosition(FollowCue.ObjectName, StoryFrame);
                if (FollowCue.MoveWithObject)
                {
                    Vector3 Displacement = ObjectPosition - GetFollowedObjectPosition(FollowCue.ObjectName, FollowCue.Frame);
                    FollowedPosition += Displacement;
                    FollowedTarget += Displacement;
                }

                if (FollowCue.LookAtObject)
                {
                    FollowedTarget = ObjectPosition + CinematicScene.ReadVector(FollowCue.LookAtOffset, Vector3.Zero);
                }
            }

            float Progress = GetBlendProgress(StoryFrame - FollowCue.Frame, FollowCue.BlendFrames);
            if (Progress >= 1)
            {
                CameraPose.Position = FollowedPosition;
                CameraPose.Target = FollowedTarget;
                return;
            }

            CameraPose.Position = Vector3.Lerp(CameraPose.Position, FollowedPosition, Progress);
            CameraPose.Target = Vector3.Lerp(CameraPose.Target, FollowedTarget, Progress);
        }

        /// <summary>
        /// How far a cue has taken over from the ones before it: 1 once its transition is over.
        /// </summary>
        private static float GetBlendProgress(float ElapsedFrames, int BlendFrames)
        {
            if (ElapsedFrames >= BlendFrames)
            {
                return 1;
            }

            return SceneKeyEasing.GetProgress(SceneKeyEasing.Easings.EaseInOut, ElapsedFrames / BlendFrames);
        }

        /// <summary>
        /// How the colors of the stage are changed. Each cue takes over from the colors the cues before it give.
        /// </summary>
        private SceneColors GetColors(float SampleFrame)
        {
            float StoryFrame = GetStoryFrame(SampleFrame);
            SceneColors Colors = new SceneColors();
            foreach (SceneColorGrade ColorCue in Stage.ListColorGrade)
            {
                if (ColorCue.IsPlaying(StoryFrame))
                {
                    Colors.BlendTo(ColorCue, GetBlendProgress(StoryFrame - ColorCue.Frame, ColorCue.BlendFrames));
                }
            }

            return Colors;
        }

        /// <summary>
        /// How much the stage looks like a film, between the looks of the night and those of the day.
        /// </summary>
        private SceneFilm GetFilm(float SampleFrame)
        {
            SceneFilm Film = new SceneFilm();
            if (EditedLook != null)
            {
                Film.TakeLook(EditedLook);
            }
            else if (Stage.ListFilmLook.Count > 0)
            {
                float StoryFrame = GetStoryFrame(SampleFrame);
                Film = GetHourFilm(SceneLight.Hours.Night, StoryFrame);
                Film.BlendTo(GetHourFilm(SceneLight.Hours.Day, StoryFrame), GetDayShare());
            }

            return Film;
        }

        /// <summary>
        /// The film of one part of the day. Each cue takes over from the look the cues before it give.
        /// </summary>
        private SceneFilm GetHourFilm(SceneLight.Hours Hour, float StoryFrame)
        {
            SceneFilm Film = new SceneFilm();
            SceneFilm CueFilm = new SceneFilm();
            foreach (SceneFilmLook LookCue in Stage.ListFilmLook)
            {
                if (LookCue.IsPlaying(StoryFrame) && (LookCue.Hour == Hour || LookCue.Hour == SceneLight.Hours.Always))
                {
                    CueFilm.TakeLook(LookCue);
                    Film.BlendTo(CueFilm, GetBlendProgress(StoryFrame - LookCue.Frame, LookCue.BlendFrames));
                }
            }

            return Film;
        }

        /// <summary>
        /// The last film cue on the frame on screen, for the hour it is; null before the first one. For an editor.
        /// </summary>
        public SceneFilmLook GetShownLook()
        {
            SceneFilmLook ShownLook = null;
            SceneLight.Hours OtherHour = SceneLight.Hours.Day;
            if (GetDayShare() >= 0.5f)
            {
                OtherHour = SceneLight.Hours.Night;
            }

            foreach (SceneFilmLook LookCue in Stage.ListFilmLook)
            {
                if (LookCue.IsPlaying(GetStoryFrame(Frame)) && LookCue.Hour != OtherHour)
                {
                    ShownLook = LookCue;
                }
            }

            return ShownLook;
        }

        /// <summary>
        /// What a camera shows sharp. Each cue takes over from the focus the cues before it give.
        /// </summary>
        private SceneFocus GetFocus(string CameraName, Matrix View, float SampleFrame)
        {
            float StoryFrame = GetStoryFrame(SampleFrame);
            SceneFocus Focus = new SceneFocus();
            foreach (SceneCameraFocus FocusCue in Stage.ListCameraFocus)
            {
                if (FocusCue.CameraName == CameraName && FocusCue.IsPlaying(StoryFrame))
                {
                    ApplyCameraFocus(Focus, FocusCue, View, StoryFrame);
                }
            }

            return Focus;
        }

        private void ApplyCameraFocus(SceneFocus Focus, SceneCameraFocus FocusCue, Matrix View, float StoryFrame)
        {
            float Distance = FocusCue.FocusDistance;
            if (FocusCue.ObjectName.Length > 0)
            {
                Vector3 FocusedPoint = GetFollowedObjectPosition(FocusCue.ObjectName, StoryFrame) + CinematicScene.ReadVector(FocusCue.FocusOffset, Vector3.Zero);
                Distance = -Vector3.Transform(FocusedPoint, View).Z;
            }

            float Progress = GetBlendProgress(StoryFrame - FocusCue.Frame, FocusCue.BlendFrames);
            // A blur that appears or disappears stays around the same focus: a sharp picture has none to come from or to go to.
            float FocusProgress = Progress;
            if (Focus.Blur <= 0)
            {
                FocusProgress = 1;
            }
            else if (FocusCue.Blur <= 0 && Progress < 1)
            {
                FocusProgress = 0;
            }

            Focus.Distance = MathHelper.Lerp(Focus.Distance, Distance, FocusProgress);
            Focus.SharpDepth = MathHelper.Lerp(Focus.SharpDepth, FocusCue.SharpDepth, FocusProgress);
            Focus.Blur = MathHelper.Lerp(Focus.Blur, FocusCue.Blur, Progress);
        }

        /// <summary>
        /// Where an object a camera follows or focuses on is at any moment of the scene. An object held by another is found through its holder.
        /// </summary>
        private Vector3 GetFollowedObjectPosition(string ObjectName, float StoryFrame)
        {
            Vector3 InitialPosition = Vector3.Zero;
            foreach (SceneAnimation AnimationCue in Scene.ListAnimation)
            {
                if (AnimationCue.Name == ObjectName)
                {
                    InitialPosition = CinematicScene.ReadVector(AnimationCue.PositionText, Vector3.Zero);
                }
            }

            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == ObjectName)
                {
                    CinematicStageModel Holder = GetLastHolder(StageObject, StoryFrame);
                    ObjectName = Holder.Placement.Name;
                    InitialPosition = CinematicScene.ReadVector(Holder.Placement.PositionText, Vector3.Zero);
                    if (Holder.WorldCharacter != null)
                    {
                        InitialPosition = Holder.StartPosition;
                    }

                    break;
                }
            }

            return Stage.Motion.GetObjectPosition(ObjectName, InitialPosition, StoryFrame);
        }

        // The one that stands in the scene and holds, maybe through others, the object; the object itself when nothing holds it.
        private CinematicStageModel GetLastHolder(CinematicStageModel StageObject, float StoryFrame)
        {
            CinematicStageModel Holder = StageObject;
            for (int P = 0; P < Stage.ListStageModel.Count; P++)
            {
                CinematicStageModel ParentModel = GetHolder(Holder, StoryFrame, out int HolderNodeIndex);
                if (ParentModel == null)
                {
                    return Holder;
                }

                Holder = ParentModel;
            }

            return Holder;
        }

        /// <summary>
        /// Draws the stage as the scene's cues want it: straight to the screen unless one blurs it or changes its colors.
        /// </summary>
        private void DrawStagePicture(CustomSpriteBatch g, Matrix View, Matrix Projection, SceneFocus Focus, float SampleFrame)
        {
            SceneColors Colors = GetColors(SampleFrame);
            SceneFilm Film = GetFilm(SampleFrame);
            if (Focus.Blur <= 0 && Colors.ChangeNothing() && Film.ChangeNothing())
            {
                DrawStage(g, View, Projection, SampleFrame);
                return;
            }

            StagePicture.Begin();
            DrawStage(g, View, Projection, SampleFrame);
            StagePicture.End(g, Focus, Colors, Film, Projection, IdleSeconds);
        }

        private void DrawStage(CustomSpriteBatch g, Matrix View, Matrix Projection, float SampleFrame)
        {
            if (World != null)
            {
                foreach (CinematicStageModel StageObject in Stage.ListStageModel)
                {
                    if (StageObject.WorldCharacter != null)
                    {
                        ApplyModelMaterials(StageObject, SampleFrame);
                        DrawModelClip(StageObject, SampleFrame);
                        PlaceWorldCharacter(StageObject, SampleFrame);
                    }
                }

                ICinematicWorldLight LitWorld = World as ICinematicWorldLight;
                if (LitWorld != null)
                {
                    LitWorld.SetLighting(GetGroupLighting(SceneLight.WorldGroup, SampleFrame));
                }

                World.Draw(g, View, Projection, ListLentCharacter);
            }

            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                ModelPainter.DrawBackground(ModelEffect, View, Projection, GetStoryFrame(SampleFrame));
            }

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

            AddPaintedShadows(SampleFrame);
            bool HasShadows = Scene.ListShadow.Count > 0 || SetPaintedShadow.Count > 0;
            if (HasShadows)
            {
                AddShadows(SampleFrame);
            }

            foreach (CinematicStageModel VisibleModel in Stage.ListStageModel)
            {
                // The world draws the characters it lent, with its own lighting and shadows.
                if (VisibleModel.WorldCharacter == null)
                {
                    bool OverShadows = HasShadows && IsDrawnOverShadows(VisibleModel, SampleFrame);
                    if (ActiveTransparency != null || !OverShadows)
                    {
                        ModelEffect.FogEnabled = SceneFogEnabled && ModelReceivesFog(VisibleModel.Placement.Name, SampleFrame);
                        DrawModel(VisibleModel, SampleFrame, View, Projection, ActiveTransparency != null, OverShadows);
                    }
                }
            }

            if (HasShadows && ActiveTransparency == null)
            {
                ShadowVolumes.Draw(View, Projection);
                DrawPaintedShadows(View, Projection, SampleFrame);
                foreach (CinematicStageModel VisibleModel in Stage.ListStageModel)
                {
                    if (VisibleModel.WorldCharacter == null && IsDrawnOverShadows(VisibleModel, SampleFrame))
                    {
                        ModelEffect.FogEnabled = SceneFogEnabled && ModelReceivesFog(VisibleModel.Placement.Name, SampleFrame);
                        DrawModel(VisibleModel, SampleFrame, View, Projection, false, true);
                    }
                }
            }

            if (ActiveTransparency != null)
            {
                DrawStageAnimations(View, Projection, SampleFrame, ModelDrawBatch, false);
                if (HasShadows)
                {
                    ModelDrawBatch.DrawGround();
                    ShadowVolumes.Draw(View, Projection);
                    DrawPaintedShadows(View, Projection, SampleFrame);
                }

                ModelDrawBatch.Draw();
                foreach (CinematicStageModel VisibleModel in Stage.ListStageModel)
                {
                    float Opacity = GetModelOpacity(VisibleModel, SampleFrame, 0);
                    if (VisibleModel.WorldCharacter == null && Opacity != 0)
                    {
                        ModelEffect.FogEnabled = SceneFogEnabled && ModelReceivesFog(VisibleModel.Placement.Name, SampleFrame);
                        DrawOverModel(VisibleModel, SampleFrame, View, Projection, GetModelWorld(VisibleModel, SampleFrame, 0), Opacity);
                    }
                }
            }

            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                ModelPainter.DrawForeground(ModelEffect, View, Projection, GetStoryFrame(SampleFrame));
            }

            DrawStageAnimations(View, Projection, SampleFrame, null, ActiveTransparency != null);
        }

        /// <summary>
        /// Has the painters ready the shadows they cast.
        /// </summary>
        private void AddPaintedShadows(float SampleFrame)
        {
            SetPaintedShadow.Clear();
            if (ListModelPainter.Count == 0)
            {
                return;
            }

            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.WorldCharacter != null || GetModelOpacity(StageObject, SampleFrame, 0) == 0)
                {
                    continue;
                }

                DrawModelClip(StageObject, SampleFrame);
                Matrix World = GetModelWorld(StageObject, SampleFrame, 0);
                foreach (SceneModelPainter ModelPainter in ListModelPainter)
                {
                    if (ModelPainter.AddShadow(StageObject.Placement.Name, StageObject.DrawnModel, World, GetStoryFrame(SampleFrame)))
                    {
                        SetPaintedShadow.Add(StageObject);
                    }
                }
            }
        }

        private void DrawPaintedShadows(Matrix View, Matrix Projection, float SampleFrame)
        {
            if (SetPaintedShadow.Count == 0)
            {
                return;
            }

            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                ModelPainter.DrawShadows(View, Projection, GetStoryFrame(SampleFrame));
            }
        }

        private void PlaceWorldCharacter(CinematicStageModel StageObject, float SampleFrame)
        {
            CinematicWorldCharacter LentCharacter = StageObject.WorldCharacter;
            string ObjectName = StageObject.Placement.Name;
            float StoryFrame = GetStoryFrame(SampleFrame);
            LentCharacter.LetGo();
            LentCharacter.Position = Stage.Motion.GetObjectPosition(ObjectName, StageObject.StartPosition, StoryFrame);
            LentCharacter.Rotation = Stage.Motion.GetObjectRotation(ObjectName, StageObject.StartRotation, StoryFrame);
            LentCharacter.Scale = Stage.Motion.GetObjectScale(ObjectName, StageObject.StartScale, StoryFrame);
            CinematicStageModel Holder = GetHolder(StageObject, StoryFrame, out int HolderNodeIndex);
            if (Holder != null)
            {
                LentCharacter.Hold(Holder.WorldCharacter, GetModelWorld(StageObject, SampleFrame, 0));
            }

            LentCharacter.Opacity = GetModelOpacity(StageObject, SampleFrame, 0);
            LentCharacter.Lighting = GetGroupLighting(GetWorldLightingGroup(ObjectName), SampleFrame);
            LentCharacter.MouthShape = GetMouthShape(StageObject, SampleFrame);
            List<SceneSaidPage> ListSaidPage = GetLastSaidPages(StageObject, SampleFrame);
            LentCharacter.Expression = GetExpression(ListSaidPage);
            LentCharacter.Face.Rest();
            PoseExpression(LentCharacter.Face, ObjectName, ListSaidPage, SampleFrame);
            PoseMouth(LentCharacter.Face, StageObject, SampleFrame);
            if (HasFaceCue(ObjectName, StoryFrame))
            {
                LentCharacter.Expression = LentCharacter.Face.GetMainExpression();
            }
        }

        /// <summary>
        /// Whether a cue of a sorted list hasn't started yet, nor any after it: the cues of the scene come first, then those of each of its layers.
        /// </summary>
        private bool StartsLast(SceneEvent SortedCue, float PlayedFrame)
        {
            return SortedCue.Frame > PlayedFrame && SortedCue.LayerIndex == Scene.ListLayer.Count;
        }

        private bool HasFaceCue(string ModelName, float StoryFrame)
        {
            foreach (SceneFace FaceCue in Stage.ListFace)
            {
                if (FaceCue.ModelName == ModelName && FaceCue.IsPlaying(StoryFrame))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Gives a face the expression and the look of its cues, with the expressions of the lines the character said since.
        /// </summary>
        private void PoseExpression(SceneFacePose Face, string ModelName, List<SceneSaidPage> ListSaidPage, float SampleFrame)
        {
            float StoryFrame = GetStoryFrame(SampleFrame);
            float MotionFrame = StoryFrame + Convert.ToSingle(DialogueHoldFrames);
            List<SceneFace> ListShownCue = GetShownFaceCues(ModelName, StoryFrame, MotionFrame);
            int SaidPageIndex = 0;
            foreach (SceneFace FaceCue in ListShownCue)
            {
                while (SaidPageIndex < ListSaidPage.Count && GetPageStart(ListSaidPage[SaidPageIndex]) <= FaceCue.Frame)
                {
                    Face.MoveToLine(ListSaidPage[SaidPageIndex].Expression, GetLinePart(ListSaidPage[SaidPageIndex]));
                    SaidPageIndex++;
                }

                float CuePart = FaceCue.GetPart(MotionFrame - GetMotionCueFrame(FaceCue.Frame));
                Face.MoveToCue(FaceCue, CuePart);
                if (FaceCue.LooksAtSomething())
                {
                    Face.LookAt(GetLookPoint(FaceCue, SampleFrame), CuePart);
                }
                else
                {
                    Face.LookAhead(CuePart);
                }
            }

            for (int P = SaidPageIndex; P < ListSaidPage.Count; P++)
            {
                Face.MoveToLine(ListSaidPage[P].Expression, GetLinePart(ListSaidPage[P]));
            }

            Face.ShowLines();
            Face.Blink(ModelName, MotionFrame);
        }

        /// <summary>
        /// The cues that show on a face: the last one that had the time to change it, and those that started since.
        /// </summary>
        private List<SceneFace> GetShownFaceCues(string ModelName, float StoryFrame, float MotionFrame)
        {
            List<SceneFace> ListShownCue = new List<SceneFace>();
            foreach (SceneFace FaceCue in Stage.ListFace)
            {
                if (StartsLast(FaceCue, StoryFrame))
                {
                    break;
                }

                if (FaceCue.ModelName == ModelName && FaceCue.IsPlaying(StoryFrame))
                {
                    if (FaceCue.GetPart(MotionFrame - GetMotionCueFrame(FaceCue.Frame)) == 1)
                    {
                        ListShownCue.Clear();
                    }

                    ListShownCue.Add(FaceCue);
                }
            }

            return ListShownCue;
        }

        /// <summary>
        /// The story frame a page starts on. The first page of a dialogue starts on the frame the dialogue holds, so a cue on that frame shows over it.
        /// </summary>
        private int GetPageStart(SceneSaidPage SaidPage)
        {
            if (SaidPage.PageIndex == 0)
            {
                return SaidPage.Dialogue.Frame + Stage.Motion.GetStoryOffset(SaidPage.Dialogue.Frame);
            }

            return Stage.Motion.GetPageStoryFrame(SaidPage.Dialogue, SaidPage.PageIndex, 0);
        }

        /// <summary>
        /// How far a face is on its way to the expression of a page: all the way once another page came after it.
        /// </summary>
        private float GetLinePart(SceneSaidPage SaidPage)
        {
            if (SaidPage.Dialogue != ActiveDialogue || SaidPage.PageIndex != DialoguePageIndex || LineExpressionTime >= LineExpressionFrames)
            {
                return 1;
            }

            return SceneKeyEasing.GetProgress(SceneKeyEasing.Easings.EaseInOut, Convert.ToSingle(LineExpressionTime / LineExpressionFrames));
        }

        /// <summary>
        /// A copy of the cue that gives a model its face on the frame on screen; null before its first one.
        /// </summary>
        public SceneFace GetShownFace(string ModelName)
        {
            float StoryFrame = GetStoryFrame(Frame);
            List<SceneFace> ListShownCue = GetShownFaceCues(ModelName, StoryFrame, StoryFrame + Convert.ToSingle(DialogueHoldFrames));
            if (ListShownCue.Count == 0)
            {
                return null;
            }

            SceneFace LastCue = ListShownCue[ListShownCue.Count - 1];
            return LastCue.CopyTo(LastCue.Frame);
        }

        /// <summary>
        /// The way a face looks on the frame on screen: from the head of its model to what the cue names; empty when it names nothing, or for a model that isn't on the stage.
        /// </summary>
        public List<Vector3> GetLookLine(SceneFace FaceCue)
        {
            List<Vector3> ListLineEnd = new List<Vector3>();
            if (!FaceCue.LooksAtSomething())
            {
                return ListLineEnd;
            }

            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == FaceCue.ModelName)
                {
                    ListLineEnd.Add(GetNodeWorld(StageObject, StageObject.GetHeadNodeIndex(), Frame, 0).Translation);
                    ListLineEnd.Add(GetLookPoint(FaceCue, Frame));
                    break;
                }
            }

            return ListLineEnd;
        }

        /// <summary>
        /// Where the eyes of a face look: a node of a model, its head when the cue names none, or a camera; then the point the cue says, counted from there.
        /// </summary>
        private Vector3 GetLookPoint(SceneFace FaceCue, float SampleFrame)
        {
            Vector3 Offset = CinematicScene.ReadVector(FaceCue.LookAtPosition, Vector3.Zero);
            if (FaceCue.LookAtName.Length == 0)
            {
                return Offset;
            }

            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.Placement.Name == FaceCue.LookAtName)
                {
                    int NodeIndex = FaceCue.LookAtNodeIndex;
                    if (NodeIndex < 0)
                    {
                        NodeIndex = StageObject.GetHeadNodeIndex();
                    }

                    return GetNodeWorld(StageObject, NodeIndex, SampleFrame, 0).Translation + Offset;
                }
            }

            return Stage.Motion.GetCameraPosition(FaceCue.LookAtName, GetStoryFrame(SampleFrame)) + Offset;
        }

        /// <summary>
        /// Gives a face the sound its character says.
        /// </summary>
        private void PoseMouth(SceneFacePose Face, CinematicStageModel StageObject, float SampleFrame)
        {
            string ModelName = StageObject.Placement.Name;
            SceneSpeech ActiveSpeech = GetActiveSpeech(ModelName, SampleFrame);
            if (ActiveSpeech != null)
            {
                Face.Say(ActiveSpeech.GetSounds(), GetSpeechFrames(ActiveSpeech, SampleFrame));
                return;
            }

            if (HasMouthKeys(ModelName))
            {
                if (IsMouthOpen(StageObject, SampleFrame))
                {
                    Face.MoveToSound(SceneFacePose.MouthSounds.A, 1);
                }

                return;
            }

            if (!SaysLine(StageObject))
            {
                return;
            }

            if (LineSpeech == null || LineSpeech.Text != DialoguePage.Text || LineSpeech.VoicePath != DialoguePage.VoicePath)
            {
                LineSpeech = new SceneLineSpeech(DialoguePage, Audio.GetMouthMovement(DialoguePage.VoicePath));
            }

            if (LineSpeech.GetVoiceSounds().Count > 0)
            {
                Face.Say(LineSpeech.GetVoiceSounds(), Convert.ToSingle(DialoguePageFrames) - DialoguePage.VoiceDelay);
            }
            else
            {
                SayText(Face);
            }
        }

        private bool HasMouthKeys(string ModelName)
        {
            bool PageHasKeys = PageMotion != null && (PageMotion.Timeline.GetMouthKey(ModelName, 0) != null || PageMotion.Timeline.HasMouthKeyAfter(ModelName, 0));
            return PageHasKeys || Scene.GetMouthKey(ModelName, 0) != null || Scene.HasMouthKeyAfter(ModelName, 0);
        }

        /// <summary>
        /// The speech a model says on that frame; null when it has none. One of a layer that is over leaves the mouth to what is under it.
        /// </summary>
        private SceneSpeech GetActiveSpeech(string ModelName, float SampleFrame)
        {
            SceneSpeech ActiveSpeech = null;
            float StoryFrame = GetStoryFrame(SampleFrame);
            foreach (SceneSpeech StorySpeech in Stage.ListSpeech)
            {
                if (StartsLast(StorySpeech, StoryFrame))
                {
                    break;
                }

                if (StorySpeech.ModelName != ModelName || !StorySpeech.IsPlaying(StoryFrame))
                {
                    continue;
                }

                if (StorySpeech.LayerIndex == 0 || GetSpeechFrames(StorySpeech, SampleFrame) < StorySpeech.GetLength() + ClosingMouthFrames)
                {
                    ActiveSpeech = StorySpeech;
                }
            }

            if (ActiveSpeech != null && GetSpeechFrames(ActiveSpeech, SampleFrame) >= ActiveSpeech.GetLength() + ClosingMouthFrames)
            {
                return null;
            }

            return ActiveSpeech;
        }

        private float GetSpeechFrames(SceneSpeech Speech, float SampleFrame)
        {
            return GetStoryFrame(SampleFrame) + Convert.ToSingle(DialogueHoldFrames) - GetMotionCueFrame(Speech.Frame);
        }

        /// <summary>
        /// Moves the mouth of a line without a voice with the letters that appear, a syllable at a time.
        /// </summary>
        private void SayText(SceneFacePose Face)
        {
            double RemainingFrames = FullDialogueRevealFrames - DialogueRevealFrames;
            if (RemainingFrames <= 0)
            {
                return;
            }

            int MoveIndex = Convert.ToInt32(Math.Floor(DialogueRevealFrames / TextMouthFrames));
            float MoveFrames = Convert.ToSingle(DialogueRevealFrames - MoveIndex * TextMouthFrames);
            Face.MoveToSound(GetTextSound(MoveIndex - 1), 1);
            Face.MoveToSound(GetTextSound(MoveIndex), SceneFacePose.GetSoundPart(MoveFrames, ClosingMouthFrames));
            // The mouth is closed when the last letter appears.
            Face.MoveToSound(SceneFacePose.MouthSounds.Silence, 1 - SceneFacePose.GetSoundPart(Convert.ToSingle(RemainingFrames), ClosingMouthFrames));
        }

        /// <summary>
        /// The sound of one move of the mouth: a consonant, then its vowel. Nothing is said on punctuation.
        /// </summary>
        private SceneFacePose.MouthSounds GetTextSound(int MoveIndex)
        {
            int SaidCharacterCount = GetVisibleCharacterCount(MoveIndex * TextMouthFrames);
            if (MoveIndex < 0 || SaidCharacterCount == 0 || char.IsPunctuation(DialoguePage.Text[SaidCharacterCount - 1]))
            {
                return SceneFacePose.MouthSounds.Silence;
            }

            if (MoveIndex % 2 == 0)
            {
                return LineSpeech.GetConsonant(SaidCharacterCount);
            }

            return LineSpeech.GetVowel(SaidCharacterCount);
        }

        /// <summary>
        /// Ends the scene, played through or skipped, and gives the lent characters back where the last scene of the chain leaves them.
        /// </summary>
        public List<CinematicWorldCharacter> ReturnCharactersToWorld()
        {
            Audio.StopAll();
            PlaceWorldCharactersAtEnd();
            for (int S = 1; S < ListStage.Count && !string.IsNullOrEmpty(Scene.NextScene.ScenePath); S++)
            {
                ClearStage();
                SetStage(GetLoadedStage(Scene.NextScene.ScenePath));
                Stage.StartFromWorld();
                PlaceWorldCharactersAtEnd();
            }

            ClearStage();
            Stage.ReleaseToWorld();
            WaitingForConfirm = false;
            PendingSignal = string.Empty;
            ActiveDialogue = null;
            Finished = true;
            return ListLentCharacter;
        }

        private void PlaceWorldCharactersAtEnd()
        {
            Frame = Math.Max(0, Scene.FrameCount - 1);
            FinishPageMotion();
            // A dialogue on the last frame is over too.
            StoryOffset = Stage.Motion.StoryLength - Math.Max(0, Scene.FrameCount);
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                if (StageObject.WorldCharacter != null)
                {
                    PlaceWorldCharacter(StageObject, Frame);
                }
            }
        }

        private void DrawOverlays(CustomSpriteBatch g, Rectangle Canvas, float SampleFrame)
        {
            DicVisibleOverlay.Clear();
            foreach (SceneOverlay OverlayCue in Scene.ListOverlay)
            {
                if (OverlayCue.IsPlaying(SampleFrame) && (!DicVisibleOverlay.TryGetValue(OverlayCue.Name, out SceneOverlay PreviousPlacement) || OverlayCue.TakesOver(PreviousPlacement)))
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
                DrawStageAnimation(PlayingAnimation.Key, PlayingAnimation.Value, View, Projection, SampleFrame, DrawBatch, SkipQueuedModels);
            }
        }

        private void DrawStageAnimation(SceneAnimation AnimationCue, WorldAnimation EffectAnimation, Matrix View, Matrix Projection, float SampleFrame, AnimatedModelDrawBatch DrawBatch, bool SkipQueuedModels)
        {
            double AnimationSeconds = (Frame - AnimationCue.Frame) / Timeline.FramesPerSeconds;
            if (AnimationSeconds >= EffectAnimation.Duration)
            {
                return;
            }

            Scene.SampleOpacity(AnimationCue.Name, SampleFrame, out float Opacity);
            if (Opacity == 0)
            {
                return;
            }

            Vector3 InitialPosition = CinematicScene.ReadVector(AnimationCue.PositionText, Vector3.Zero);
            Matrix World = GetObjectTransform(AnimationCue.Name, InitialPosition, Quaternion.Identity, Vector3.One, SampleFrame);
            SceneLighting AnimationLighting = GetGroupLighting(AnimationCue.LightingGroup, SampleFrame);
            if (DrawBatch != null)
            {
                EffectAnimation.QueueModels(Device, World, View, Projection, AnimationLighting, DrawBatch, Opacity);
            }
            else
            {
                EffectAnimation.Draw(Device, World, View, Projection, AnimationLighting, SkipQueuedModels, Opacity);
            }
        }

        private SceneFade GetScreenFade(float SampleFrame)
        {
            SceneFade ActiveFade = null;
            foreach (SceneFade FadeCue in Scene.ListFade)
            {
                if (FadeCue.IsPlaying(SampleFrame) && FadeCue.TakesOver(ActiveFade))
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
                if (ShakeCue.IsPlaying(SampleFrame) && ShakeCue.TakesOver(ActiveShake))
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
                if (TransparencyCue.IsPlaying(Frame) && TransparencyCue.TakesOver(ActiveTransparency))
                {
                    ActiveTransparency = TransparencyCue;
                }
            }

            return ActiveTransparency;
        }

        private bool ModelReceivesFog(string ModelName, float Frame)
        {
            SceneObjectFog ActiveFog = null;
            foreach (SceneObjectFog ObjectFogCue in Scene.ListObjectFog)
            {
                if (ObjectFogCue.ModelName == ModelName && ObjectFogCue.IsPlaying(Frame) && ObjectFogCue.TakesOver(ActiveFog))
                {
                    ActiveFog = ObjectFogCue;
                }
            }

            return ActiveFog == null || ActiveFog.Enabled;
        }

        /// <summary>
        /// The shadow a model casts on a frame; null when it casts none.
        /// </summary>
        private SceneShadow GetShadowCue(string ModelName, float Frame)
        {
            SceneShadow ActiveShadow = null;
            foreach (SceneShadow ShadowCue in Scene.ListShadow)
            {
                if (ShadowCue.ModelName == ModelName && ShadowCue.IsPlaying(Frame) && ShadowCue.TakesOver(ActiveShadow))
                {
                    ActiveShadow = ShadowCue;
                }
            }

            if (ActiveShadow != null && !ActiveShadow.Enabled)
            {
                return null;
            }

            return ActiveShadow;
        }

        /// <summary>
        /// True for a model that casts a shadow and for those it carries: shadows fall on the others, drawn before them.
        /// </summary>
        private bool IsDrawnOverShadows(CinematicStageModel StageObject, float Frame)
        {
            CinematicStageModel Holder = StageObject;
            for (int P = 0; P <= Stage.ListStageModel.Count && Holder != null; P++)
            {
                if (SetPaintedShadow.Contains(Holder) || GetShadowCue(Holder.Placement.Name, Frame) != null)
                {
                    return true;
                }

                Holder = GetHolder(Holder, GetStoryFrame(Frame), out int HolderNodeIndex);
            }

            return false;
        }

        private void AddShadows(float SampleFrame)
        {
            ShadowVolumes.Begin();
            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                SceneShadow ShadowCue = GetShadowCue(StageObject.Placement.Name, SampleFrame);
                float Opacity = GetModelOpacity(StageObject, SampleFrame, 0);
                // The world gives the characters it lent their shadows, and the painters those they cast.
                if (ShadowCue == null || Opacity == 0 || StageObject.WorldCharacter != null || SetPaintedShadow.Contains(StageObject))
                {
                    continue;
                }

                CinematicStageModel ShadowObject;
                if (!StageObject.DicShadowModelByPath.TryGetValue(ShadowCue.ShadowModelPath, out ShadowObject))
                {
                    ShadowObject = StageObject;
                }

                DrawModelClip(ShadowObject, SampleFrame);
                Matrix World = GetModelWorld(StageObject, SampleFrame, 0);
                ShadowVolumes.Add(ShadowObject.DrawnModel, World, GetShadowDirection(ShadowCue, StageObject.Placement.LightingGroup, SampleFrame), World.Translation.Y - ShadowCue.Reach, ShadowCue.Darkness * Opacity);
            }
        }

        private Vector3 GetShadowDirection(SceneShadow ShadowCue, string LightingGroup, float SampleFrame)
        {
            Vector3 LightDirection = Vector3.Up;
            SceneLighting Lighting = GetGroupLighting(LightingGroup, SampleFrame);
            if (Lighting.LightDirections.Length > 0)
            {
                Vector4 GroupDirection = Lighting.LightDirections[0];
                LightDirection = new Vector3(GroupDirection.X, GroupDirection.Y, GroupDirection.Z);
            }

            return CinematicScene.ReadVector(ShadowCue.Direction, LightDirection);
        }

        private void DrawModel(CinematicStageModel StageObject, float SampleFrame, Matrix View, Matrix Projection, bool UseModelDrawBatch, bool OverShadows)
        {
            SceneModel Placement = StageObject.Placement;
            float Opacity = GetModelOpacity(StageObject, SampleFrame, 0);
            if (Opacity == 0)
            {
                return;
            }

            ApplyModelMaterials(StageObject, SampleFrame);
            DrawModelClip(StageObject, SampleFrame);
            StageObject.DrawnModel.SetTextureSeconds(IdleSeconds);
            Matrix World = GetModelWorld(StageObject, SampleFrame, 0);
            SceneLighting Lighting = GetGroupLighting(Placement.LightingGroup, SampleFrame);
            if (StageObject.IsWorldStandIn)
            {
                Lighting = GetStandInLighting(Placement.Name, Lighting, World, SampleFrame);
            }

            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                Lighting = ModelPainter.GetLighting(Placement.Name, Lighting, World, GetStoryFrame(SampleFrame));
            }

            if (StageObject.DrawnModel.Lighting != Lighting)
            {
                StageObject.DrawnModel.Lighting = Lighting;
            }

            if (UseModelDrawBatch)
            {
                ModelDrawBatch.Add(StageObject.DrawnModel, ModelEffect, World, Opacity, OverShadows);
            }
            else
            {
                StageObject.DrawnModel.Draw(Device, new GameTime(), ModelEffect, View, Projection, World, Opacity);
                DrawOverModel(StageObject, SampleFrame, View, Projection, World, Opacity);
            }
        }

        private void DrawOverModel(CinematicStageModel StageObject, float SampleFrame, Matrix View, Matrix Projection, Matrix World, float Opacity)
        {
            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                ModelPainter.DrawOverModel(StageObject.Placement.Name, StageObject.DrawnModel, StageObject.DicMaterialSample, ModelEffect, View, Projection, World, Opacity,
                    GetStoryFrame(SampleFrame));
            }
        }

        /// <summary>
        /// The model that holds another one at that moment, and the node it is held by: the one its last attachment gives it to, or that of its placement before any.
        /// Null for a model that stands in the scene.
        /// </summary>
        private CinematicStageModel GetHolder(CinematicStageModel HeldModel, float StoryFrame, out int NodeIndex)
        {
            string HolderName = HeldModel.Placement.ParentModelName;
            NodeIndex = HeldModel.Placement.ParentNodeIndex;
            foreach (SceneAttachment AttachmentCue in Stage.ListAttachment)
            {
                if (StartsLast(AttachmentCue, StoryFrame))
                {
                    break;
                }

                if (AttachmentCue.ObjectName == HeldModel.Placement.Name && AttachmentCue.IsPlaying(StoryFrame))
                {
                    HolderName = AttachmentCue.HolderName;
                    NodeIndex = AttachmentCue.HolderNodeIndex;
                }
            }

            if (HolderName.Length == 0)
            {
                return null;
            }

            foreach (CinematicStageModel ParentModel in Stage.ListStageModel)
            {
                if (ParentModel != HeldModel && ParentModel.Placement.Name == HolderName)
                {
                    return ParentModel;
                }
            }

            return null;
        }

        private Matrix GetNodeWorld(CinematicStageModel StageObject, int NodeIndex, float Frame, int ParentDepth)
        {
            DrawModelClip(StageObject, Frame);
            Matrix World = GetModelWorld(StageObject, Frame, ParentDepth);
            return StageObject.Model.GetNodeModelTransform(NodeIndex) * World;
        }

        // Where the keys of an object put it, on its holder or in the scene.
        private Matrix GetKeyedTransform(CinematicStageModel StageObject, float Frame)
        {
            SceneModel Placement = StageObject.Placement;
            if (StageObject.WorldCharacter != null)
            {
                return GetObjectTransform(Placement.Name, StageObject.StartPosition, StageObject.StartRotation, StageObject.StartScale, Frame);
            }

            Vector3 InitialPosition = CinematicScene.ReadVector(Placement.PositionText, Vector3.Zero);
            return GetObjectTransform(Placement.Name, InitialPosition, Placement.GetPlacedRotation(), new Vector3(Placement.Scale), Frame);
        }

        private Matrix GetModelWorld(CinematicStageModel StageObject, float Frame, int ParentDepth)
        {
            Matrix World = StageObject.ModelUnitScale * GetKeyedTransform(StageObject, Frame);
            CinematicStageModel Holder = GetHolder(StageObject, GetStoryFrame(Frame), out int HolderNodeIndex);
            if (Holder != null && ParentDepth < Stage.ListStageModel.Count)
            {
                World *= GetNodeWorld(Holder, HolderNodeIndex, Frame, ParentDepth + 1);
            }

            return World;
        }

        private float GetModelOpacity(CinematicStageModel StageObject, float Frame, int ParentDepth)
        {
            Scene.SampleOpacity(StageObject.Placement.Name, Frame, out float Opacity);
            CinematicStageModel Holder = GetHolder(StageObject, GetStoryFrame(Frame), out int HolderNodeIndex);
            if (Holder != null && ParentDepth < Stage.ListStageModel.Count)
            {
                Opacity *= GetModelOpacity(Holder, Frame, ParentDepth + 1);
            }

            return Opacity;
        }

        private Matrix GetObjectTransform(string ObjectName, Vector3 InitialPosition, Quaternion InitialRotation, Vector3 InitialScale, float Frame)
        {
            float StoryFrame = GetStoryFrame(Frame);
            Vector3 Position = Stage.Motion.GetObjectPosition(ObjectName, InitialPosition, StoryFrame);
            Quaternion Rotation = Stage.Motion.GetObjectRotation(ObjectName, InitialRotation, StoryFrame);
            Vector3 Scale = Stage.Motion.GetObjectScale(ObjectName, InitialScale, StoryFrame);
            return Matrix.CreateScale(Scale) * Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Position);
        }

        private void DrawModelClip(CinematicStageModel StageObject, float Frame)
        {
            SetModelClip(StageObject, Frame);
            if (StageObject.ListGesture.Count > 0)
            {
                SetGestures(StageObject, GetStoryFrame(Frame));
            }
        }

        /// <summary>
        /// Places each gesture of a model on its frame. The time spent waiting in dialogues counts, as it does for the clip under them.
        /// </summary>
        private void SetGestures(CinematicStageModel StageObject, float StoryFrame)
        {
            IPosedModel Model = StageObject.Model;
            float MotionFrame = StoryFrame + Convert.ToSingle(DialogueHoldFrames);
            bool LayerChanged = false;
            for (int G = 0; G < StageObject.ListGesture.Count; G++)
            {
                SceneGesture Gesture = StageObject.ListGesture[G];
                ModelAnimationLayer Layer = StageObject.ListGestureLayer[G];
                float Weight = 0;
                double Seconds = 0;
                if (Gesture.IsPlaying(StoryFrame))
                {
                    float ElapsedFrames = MotionFrame - GetMotionCueFrame(Gesture.Frame);
                    Weight = Gesture.GetWeight(ElapsedFrames, Convert.ToSingle(Model.AnimationDuration(Gesture.Clip) * Timeline.FramesPerSeconds));
                    Seconds = GetClipTime(Model, Gesture.Clip, Gesture.GetClipFrame(ElapsedFrames) / Timeline.FramesPerSeconds, Gesture.Loop);
                }

                LayerChanged |= Layer.Weight != Weight || (Weight > 0 && Layer.Seconds != Seconds);
                Layer.Weight = Weight;
                Layer.Seconds = Seconds;
            }

            // A pose is only built again when something moved: several objects can hang from the same model.
            if (LayerChanged)
            {
                Model.SetAnimationLayers(StageObject.ListGestureLayer);
            }
        }

        private void SetModelClip(CinematicStageModel StageObject, float Frame)
        {
            IPosedModel Model = StageObject.Model;
            List<SceneModelClip> ListClip = StageObject.ListClip;
            // The clips of a stage model start and end on story frames.
            float StoryFrame = GetStoryFrame(Frame);
            int ActiveClipIndex = GetShownClipIndex(StageObject, ListClip.Count, StoryFrame);
            if (ActiveClipIndex < 0)
            {
                string IdleClip = StageObject.IdleClip;
                if (HasClip(Model, IdleClip))
                {
                    Model.PlayAnimation(IdleClip);
                    Model.SetAnimationSeconds(GetClipTime(Model, IdleClip, StageObject.IdleStartSeconds + IdleSeconds, true));
                }
                else
                {
                    Model.StopAnimation();
                    Model.SetAnimationSeconds(0);
                }

                return;
            }

            SceneModelClip ActiveClip = ListClip[ActiveClipIndex];
            float MotionFrame = StoryFrame + Convert.ToSingle(DialogueHoldFrames);
            float ClipFrame = MotionFrame - GetMotionCueFrame(ActiveClip.Frame);
            if (ClipFrame >= ActiveClip.BlendFrames - 1 && GetLayerWeight(ActiveClip, Frame) == 1)
            {
                Model.PlayAnimation(ActiveClip.Clip);
                Model.SetAnimationSeconds(GetSceneClipTime(Model, ActiveClip, ClipFrame));
                return;
            }

            StageObject.ListPoseSample.Clear();
            AddClipPose(StageObject, ActiveClipIndex, Frame);
            Model.SetAnimationPoseSequence(StageObject.ListPoseSample);
        }

        /// <summary>
        /// The clip a model plays among the first ones of its list: the last one started in the highest layer that still plays one; -1 for the idle clip.
        /// </summary>
        private static int GetShownClipIndex(CinematicStageModel StageObject, int ClipCount, float StoryFrame)
        {
            List<SceneModelClip> ListClip = StageObject.ListClip;
            // In a layer, a clip that ended leaves the model to what is under the layer, not to the clips it replaced.
            int EndedLayerIndex = int.MaxValue;
            for (int C = ClipCount - 1; C >= 0; C--)
            {
                if (!ListClip[C].IsPlaying(StoryFrame) || ListClip[C].LayerIndex >= EndedLayerIndex)
                {
                    continue;
                }

                if (ClipIsActive(StageObject, ListClip[C], StoryFrame))
                {
                    return C;
                }

                EndedLayerIndex = ListClip[C].LayerIndex;
                if (EndedLayerIndex == 0)
                {
                    break;
                }
            }

            return -1;
        }

        // How much of the layer of a clip shows; the scene itself always shows whole.
        private float GetLayerWeight(SceneModelClip Clip, float Frame)
        {
            if (Clip.LayerIndex == 0)
            {
                return 1;
            }

            return Scene.ListLayer[Clip.LayerIndex - 1].GetWeight(Frame);
        }

        /// <summary>
        /// Adds the pose of a clip that isn't alone: over what is under its layer, or over the clips it takes over from.
        /// </summary>
        private void AddClipPose(CinematicStageModel StageObject, int ClipIndex, float Frame)
        {
            float StoryFrame = GetStoryFrame(Frame);
            float MotionFrame = StoryFrame + Convert.ToSingle(DialogueHoldFrames);
            if (ClipIndex < 0)
            {
                AddIdlePose(StageObject, IdleSeconds);
                return;
            }

            SceneModelClip ShownClip = StageObject.ListClip[ClipIndex];
            float ClipFrame = MotionFrame - GetMotionCueFrame(ShownClip.Frame);
            float Weight = GetLayerWeight(ShownClip, Frame);
            if (ClipFrame < ShownClip.BlendFrames - 1)
            {
                if (ShownClip.LayerIndex == 0)
                {
                    AddBlendedClipPose(StageObject, ClipIndex, MotionFrame);
                    return;
                }

                Weight *= (ClipFrame + 1) / ShownClip.BlendFrames;
            }

            if (Weight < 1)
            {
                AddClipPose(StageObject, GetShownClipIndex(StageObject, ClipIndex, StoryFrame), Frame);
            }

            StageObject.ListPoseSample.Add(new Animated3DModel.AnimationPoseSample(ShownClip.Clip, GetSceneClipTime(StageObject.Model, ShownClip, ClipFrame), Weight));
        }

        private static void AddIdlePose(CinematicStageModel StageObject, double IdleSeconds)
        {
            string IdleClip = StageObject.IdleClip;
            double IdleTime = 0;
            if (HasClip(StageObject.Model, IdleClip))
            {
                IdleTime = GetClipTime(StageObject.Model, IdleClip, StageObject.IdleStartSeconds + IdleSeconds, true);
            }
            else
            {
                IdleClip = string.Empty;
            }

            StageObject.ListPoseSample.Add(new Animated3DModel.AnimationPoseSample(IdleClip, IdleTime, 1));
        }

        private int GetMotionCueFrame(int CueFrame)
        {
            if (CueFrame < 0 || CueFrame >= ArrayDialogueHoldFramesAtCue.Length)
            {
                return CueFrame;
            }

            return CueFrame + ArrayDialogueHoldFramesAtCue[CueFrame];
        }

        /// <summary>
        /// Adds the pose of a clip of the scene, with those it takes over from.
        /// </summary>
        private void AddBlendedClipPose(CinematicStageModel StageObject, int ActiveClipIndex, float MotionFrame)
        {
            List<SceneModelClip> ListClip = StageObject.ListClip;
            IPosedModel Model = StageObject.Model;
            int FirstBlendIndex = ActiveClipIndex;
            while (FirstBlendIndex > 0)
            {
                SceneModelClip PreviousClip = ListClip[FirstBlendIndex - 1];
                SceneModelClip FirstBlendClip = ListClip[FirstBlendIndex];
                int PreviousMotionFrame = GetMotionCueFrame(FirstBlendClip.Frame) - 1;
                if (!ClipIsActive(StageObject, PreviousClip, FirstBlendClip.Frame - 1) || PreviousMotionFrame - GetMotionCueFrame(PreviousClip.Frame) >= PreviousClip.BlendFrames - 1)
                {
                    break;
                }

                FirstBlendIndex--;
            }

            SceneModelClip FirstClip = ListClip[FirstBlendIndex];
            int InitialPoseMotionFrame = GetMotionCueFrame(FirstClip.Frame) - 1;
            List<Animated3DModel.AnimationPoseSample> ListPoseSample = StageObject.ListPoseSample;
            if (FirstBlendIndex > 0 && ClipIsActive(StageObject, ListClip[FirstBlendIndex - 1], FirstClip.Frame - 1))
            {
                SceneModelClip InitialClip = ListClip[FirstBlendIndex - 1];
                ListPoseSample.Add(new Animated3DModel.AnimationPoseSample(InitialClip.Clip, GetSceneClipTime(Model, InitialClip, InitialPoseMotionFrame - GetMotionCueFrame(InitialClip.Frame)), 1));
            }
            else
            {
                AddIdlePose(StageObject, Math.Max(0, InitialPoseMotionFrame) / Timeline.FramesPerSeconds);
            }

            // Each step blends into the pose left by the preceding step. A replacement clip resets the
            // remaining duration while keeping that pose. Re-evaluate the same steps when scrubbing.
            int LastWholeMotionFrame = Convert.ToInt32(Math.Floor(MotionFrame));
            for (int C = FirstBlendIndex; C <= ActiveClipIndex; C++)
            {
                SceneModelClip BlendingClip = ListClip[C];
                int MotionCueFrame = GetMotionCueFrame(BlendingClip.Frame);
                int LastBlendFrame = LastWholeMotionFrame;
                if (C < ActiveClipIndex)
                {
                    LastBlendFrame = GetMotionCueFrame(ListClip[C + 1].Frame) - 1;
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
                int MotionCueFrame = GetMotionCueFrame(ActiveClip.Frame);
                float Weight = FractionalFrame / (ActiveClip.BlendFrames - (LastWholeMotionFrame - MotionCueFrame) - 1);
                ListPoseSample.Add(new Animated3DModel.AnimationPoseSample(ActiveClip.Clip, GetSceneClipTime(Model, ActiveClip, MotionFrame - MotionCueFrame), Weight));
            }
        }

        private static bool ClipIsActive(CinematicStageModel StageObject, SceneModelClip Clip, float Frame)
        {
            return Frame >= Clip.Frame && (Clip.EndFrame < 0 || Frame < Clip.EndFrame) && HasClip(StageObject.Model, Clip.Clip);
        }

        private static double GetSceneClipTime(IPosedModel Model, SceneModelClip Clip, float ClipFrame)
        {
            return GetClipTime(Model, Clip.Clip, Clip.GetClipFrame(ClipFrame) / Timeline.FramesPerSeconds, Clip.Loop);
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

        private static double GetClipTime(IPosedModel Model, string Clip, double Seconds, bool Loop)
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
            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                ModelPainter.Paint(StageObject.Placement.Name, StageObject.ListMaterialName, GetStoryFrame(Frame), DialoguePageFrames, StageObject.DicTextureByMaterial);
            }

            bool HasTexture = Stage.ListTexture.Count > 0 || StageObject.ListMouthTexture.Count > 0;
            if (!HasTexture && Scene.ListOpacity.Count == 0 && Scene.ListMaterialUv.Count == 0 && StageObject.DicMaterialSample.Count == 0)
            {
                return;
            }

            float StoryFrame = GetStoryFrame(Frame);
            bool MouthOpen = StageObject.ListMouthTexture.Count > 0 && IsMouthOpen(StageObject, Frame);
            bool MaterialSamplesChanged = false;
            for (int M = 0; M < StageObject.ListMaterialName.Count; M++)
            {
                string MaterialName = StageObject.ListMaterialName[M];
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
                foreach (SceneTexture TextureCue in Stage.ListTexture)
                {
                    if (TextureCue.ModelName == StageObject.Placement.Name && (TextureCue.Material == MaterialName || TextureCue.Material == MaterialSlot)
                        && TextureCue.IsPlaying(StoryFrame) && TextureCue.TakesOver(ActiveTexture))
                    {
                        ActiveTexture = TextureCue;
                    }
                }

                string TexturePath = string.Empty;
                if (ActiveTexture != null)
                {
                    TexturePath = ActiveTexture.TexturePath;
                }

                if (MouthOpen)
                {
                    TexturePath = StageObject.GetOpenMouthTexture(MaterialName, MaterialSlot, TexturePath);
                }

                if (!string.IsNullOrWhiteSpace(TexturePath))
                {
                    Texture2D ReplacementTexture = Stage.GetTexture(TexturePath);

                    if (ReplacementTexture != null)
                    {
                        StageObject.DicTextureByMaterial[M] = ReplacementTexture;
                    }
                }
            }

            if (MaterialSamplesChanged)
            {
                StageObject.Model.SetMaterialSamples(StageObject.DicMaterialSample);
            }
        }

        /// <summary>
        /// Whether the mouth of a model is open: as its keys say where the timeline has some, otherwise with the line it is saying.
        /// </summary>
        private bool IsMouthOpen(CinematicStageModel StageObject, float Frame)
        {
            string ModelName = StageObject.Placement.Name;
            SceneSpeech ActiveSpeech = GetActiveSpeech(ModelName, Frame);
            if (ActiveSpeech != null)
            {
                VoiceMouthMovement.MouthShapes SpeechShape = SceneSpokenSound.GetMouthShape(ActiveSpeech.GetSound(GetSpeechFrames(ActiveSpeech, Frame)));
                return SpeechShape != VoiceMouthMovement.MouthShapes.AtRest && SpeechShape != VoiceMouthMovement.MouthShapes.Closed;
            }

            if (PageMotion != null)
            {
                SceneMouthKey PageKey = PageMotion.Timeline.GetMouthKey(ModelName, PageMotionFrames);
                if (PageKey != null)
                {
                    return PageKey.Open;
                }

                if (PageMotion.Timeline.HasMouthKeyAfter(ModelName, PageMotionFrames))
                {
                    return false;
                }
            }

            // The scene's own keys don't open the mouth while the scene waits on a dialogue.
            if (ActiveDialogue == null || !ActiveDialogue.WaitForConfirm || ActiveDialogue.Frame < Frame)
            {
                SceneMouthKey SceneKey = Scene.GetMouthKey(ModelName, Frame);
                if (SceneKey != null && Scene.HasMouthKeyAfter(ModelName, Frame))
                {
                    return SceneKey.Open;
                }
            }

            return SaysLine(StageObject) && IsLineMouthOpen();
        }

        /// <summary>
        /// Whether a model says the line on screen.
        /// </summary>
        private bool SaysLine(CinematicStageModel StageObject)
        {
            return ActiveDialogue != null && SaysPage(StageObject, DialoguePage);
        }

        /// <summary>
        /// Whether a model is the speaker of a page. A character of the game world is known by the names the game gives it too.
        /// </summary>
        private bool SaysPage(CinematicStageModel StageObject, SceneDialoguePage Page)
        {
            CinematicWorldCharacter LentCharacter = StageObject.WorldCharacter;
            string LineSpeakerName = Page.GetSpeakerName(StoryPlayerName);
            bool IsNamed = LentCharacter != null && (LentCharacter.Name == LineSpeakerName || LentCharacter.SpeakerName == LineSpeakerName);
            // A line without a name is told by no one.
            if (IsNamed && !string.IsNullOrEmpty(LineSpeakerName))
            {
                return true;
            }

            return Scene.ModelSaysPage(StageObject.Placement.Name, Page);
        }

        /// <summary>
        /// The face of a model: that of the last page it said, kept until it says another one.
        /// </summary>
        private static SceneDialoguePage.Expressions GetExpression(List<SceneSaidPage> ListSaidPage)
        {
            if (ListSaidPage.Count == 0)
            {
                return SceneDialoguePage.Expressions.Neutral;
            }

            return ListSaidPage[ListSaidPage.Count - 1].Expression;
        }

        /// <summary>
        /// The last page a model said, after the one it said before.
        /// </summary>
        private List<SceneSaidPage> GetLastSaidPages(CinematicStageModel StageObject, float Frame)
        {
            List<SceneSaidPage> ListSaidPage = new List<SceneSaidPage>();
            int LastDialogueFrame = 0;
            foreach (SceneDialogue SpokenDialogue in Scene.ListDialogue)
            {
                if (SpokenDialogue.Frame > Frame || SpokenDialogue.Frame < LastDialogueFrame)
                {
                    continue;
                }

                int ShownPageCount = SpokenDialogue.ListPage.Count;
                if (SpokenDialogue == ActiveDialogue)
                {
                    ShownPageCount = DialoguePageIndex + 1;
                }

                for (int P = 0; P < ShownPageCount; P++)
                {
                    if (SaysPage(StageObject, SpokenDialogue.ListPage[P]))
                    {
                        if (ListSaidPage.Count == 2)
                        {
                            ListSaidPage.RemoveAt(0);
                        }

                        ListSaidPage.Add(new SceneSaidPage(SpokenDialogue, P));
                        LastDialogueFrame = SpokenDialogue.Frame;
                    }
                }
            }

            return ListSaidPage;
        }

        /// <summary>
        /// The shape of the mouth of a model, for a face that has one for each vowel: a line without a voice shows the vowels of its text.
        /// </summary>
        private VoiceMouthMovement.MouthShapes GetMouthShape(CinematicStageModel StageObject, float Frame)
        {
            SceneSpeech ActiveSpeech = GetActiveSpeech(StageObject.Placement.Name, Frame);
            if (ActiveSpeech != null)
            {
                return SceneSpokenSound.GetMouthShape(ActiveSpeech.GetSound(GetSpeechFrames(ActiveSpeech, Frame)));
            }

            if (!IsMouthOpen(StageObject, Frame))
            {
                return VoiceMouthMovement.MouthShapes.AtRest;
            }

            if (SaysLine(StageObject) && Audio.GetMouthMovement(DialoguePage.VoicePath) == null)
            {
                return TextMouthMovement.GetWordShape(DialoguePage.Text, GetSaidCharacterCount());
            }

            return VoiceMouthMovement.MouthShapes.Open;
        }

        /// <summary>
        /// The characters of the line on screen that had appeared when its mouth last opened or closed.
        /// </summary>
        private int GetSaidCharacterCount()
        {
            return GetVisibleCharacterCount(Math.Floor(DialogueRevealFrames / TextMouthFrames) * TextMouthFrames);
        }

        /// <summary>
        /// Whether the line on screen opens the mouth of its speaker: with its voice, or while its text appears when it has none.
        /// </summary>
        private bool IsLineMouthOpen()
        {
            VoiceMouthMovement MouthMovement = Audio.GetMouthMovement(DialoguePage.VoicePath);
            if (MouthMovement != null)
            {
                int VoiceFrame = GetVoiceFrame();
                return VoiceFrame >= 0 && VoiceFrame < MouthMovement.ArrayOpenFrame.Length && MouthMovement.ArrayOpenFrame[VoiceFrame];
            }

            double MouthMove = Math.Floor(DialogueRevealFrames / TextMouthFrames);
            if (DialogueRevealFrames >= FullDialogueRevealFrames || MouthMove % 2 == 0)
            {
                return false;
            }

            // The mouth doesn't open on punctuation, so a line of dots stays silent.
            int SaidCharacterCount = GetSaidCharacterCount();
            return SaidCharacterCount > 0 && !char.IsPunctuation(DialoguePage.Text[SaidCharacterCount - 1]);
        }

        private int GetVoiceFrame()
        {
            return Convert.ToInt32(Math.Floor(DialoguePageFrames)) - DialoguePage.VoiceDelay;
        }

        /// <summary>
        /// The shape the voice of the line on screen gives to the mouth of its speaker; at rest when nothing is heard.
        /// </summary>
        public VoiceMouthMovement.MouthShapes GetVoiceMouthShape()
        {
            if (ActiveDialogue == null)
            {
                return VoiceMouthMovement.MouthShapes.AtRest;
            }

            VoiceMouthMovement MouthMovement = Audio.GetMouthMovement(DialoguePage.VoicePath);
            if (MouthMovement == null)
            {
                return VoiceMouthMovement.MouthShapes.AtRest;
            }

            return MouthMovement.GetMouthShape(GetVoiceFrame());
        }

        /// <summary>
        /// The mouth movement of a voice, for an editor that writes it as keys; null when the voice has none.
        /// </summary>
        public VoiceMouthMovement GetMouthMovement(string VoicePath)
        {
            return Audio.GetMouthMovement(VoicePath);
        }

        /// <summary>
        /// The light cue a group has on the frame on screen; null before its first one. For an editor.
        /// </summary>
        public SceneLight GetShownLight(string LightingGroup, SceneLight.Hours Hour)
        {
            return GetActiveLight(LightingGroup, Hour, Frame);
        }

        /// <summary>
        /// The cue of a point light slot of a group on the frame on screen; null before its first one. For an editor.
        /// </summary>
        public ScenePointLight GetShownPointLight(string LightingGroup, int Slot)
        {
            SamplePointLights(LightingGroup, Frame);
            return ArraySampledPointLight[Slot - 1];
        }

        /// <summary>
        /// Where a point light is on the frame on screen, with what holds it. For an editor.
        /// </summary>
        public Vector3 GetShownPosition(ScenePointLight PointLightCue)
        {
            return GetPointLightPosition(PointLightCue, Frame);
        }

        /// <summary>
        /// Shows a light as an editor just changed it, without loading the scene again. RouteFrame: its frame along the shown path.
        /// </summary>
        public void ReloadLight(SceneLight WrittenLight, int RouteFrame)
        {
            foreach (SceneLight LightCue in Scene.ListLight)
            {
                if (LightCue.Frame == RouteFrame && LightCue.LightingGroup == WrittenLight.LightingGroup && LightCue.Hour == WrittenLight.Hour)
                {
                    LightCue.TakeLight(WrittenLight);
                }
            }

            DicLightingGroup.Clear();
        }

        public void ReloadPointLight(ScenePointLight WrittenLight, int RouteFrame)
        {
            foreach (ScenePointLight PointLightCue in Scene.ListPointLight)
            {
                if (PointLightCue.Frame == RouteFrame && PointLightCue.LightingGroup == WrittenLight.LightingGroup && PointLightCue.Slot == WrittenLight.Slot)
                {
                    PointLightCue.TakeLight(WrittenLight);
                }
            }

            DicLightingGroup.Clear();
        }

        /// <summary>
        /// The last light of a group for that part of the day. Those that are for every hour always count.
        /// </summary>
        private SceneLight GetActiveLight(string LightingGroup, SceneLight.Hours Hour, float Frame)
        {
            SceneLight ActiveLight = null;
            foreach (SceneLight LightCue in Scene.ListLight)
            {
                bool IsForHour = LightCue.Hour == SceneLight.Hours.Always || Hour == SceneLight.Hours.Always || LightCue.Hour == Hour;
                if (IsForHour && LightCue.LightingGroup == LightingGroup && LightCue.IsPlaying(Frame) && LightCue.TakesOver(ActiveLight))
                {
                    ActiveLight = LightCue;
                }
            }

            return ActiveLight;
        }

        /// <summary>
        /// Whether a group has a light that changes little by little, or that is only for some hours.
        /// </summary>
        private bool HasTimedLight(string LightingGroup)
        {
            foreach (SceneLight LightCue in Scene.ListLight)
            {
                if (LightCue.LightingGroup == LightingGroup && (LightCue.BlendFrames > 0 || LightCue.Hour != SceneLight.Hours.Always))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The light of a group on a frame, between those of the day and of the night as the hour is.
        /// </summary>
        private SceneLightState GetTimedLight(string LightingGroup, float Frame)
        {
            SceneLightState DayLight = GetBlendedLight(LightingGroup, SceneLight.Hours.Day, Frame);
            SceneLightState NightLight = GetBlendedLight(LightingGroup, SceneLight.Hours.Night, Frame);
            return SceneLightState.Mix(NightLight, DayLight, GetDayShare());
        }

        private SceneLightState GetBlendedLight(string LightingGroup, SceneLight.Hours Hour, float Frame)
        {
            SceneLightState BlendedLight = default;
            foreach (SceneLight LightCue in GetOrderedLights(LightingGroup, Hour))
            {
                if (StartsLast(LightCue, Frame))
                {
                    break;
                }

                if (!LightCue.IsPlaying(Frame))
                {
                    continue;
                }

                float BlendShare = 1;
                if (LightCue.BlendFrames > 0)
                {
                    BlendShare = SceneKeyEasing.GetProgress(SceneKeyEasing.Easings.EaseInOut, Math.Clamp((Frame - LightCue.Frame) / LightCue.BlendFrames, 0, 1));
                }

                BlendedLight = SceneLightState.Mix(BlendedLight, new SceneLightState(LightCue), BlendShare);
            }

            return BlendedLight;
        }

        private List<SceneLight> GetOrderedLights(string LightingGroup, SceneLight.Hours Hour)
        {
            List<SceneLight> ListOrderedLight = new List<SceneLight>();
            foreach (SceneLight LightCue in Scene.ListLight)
            {
                if (LightCue.LightingGroup != LightingGroup || (LightCue.Hour != SceneLight.Hours.Always && LightCue.Hour != Hour))
                {
                    continue;
                }

                int LightIndex = ListOrderedLight.Count;
                while (LightIndex > 0 && SceneEvent.CompareLayers(ListOrderedLight[LightIndex - 1], LightCue) > 0)
                {
                    LightIndex--;
                }

                ListOrderedLight.Insert(LightIndex, LightCue);
            }

            return ListOrderedLight;
        }

        /// <summary>
        /// How much a light for these hours counts now.
        /// </summary>
        private float GetHourShare(SceneLight.Hours Hour)
        {
            switch (Hour)
            {
                case SceneLight.Hours.Day:
                    return GetDayShare();

                case SceneLight.Hours.Night:
                    return 1 - GetDayShare();

                default:
                    return 1;
            }
        }

        /// <summary>
        /// How much of the day the lights show: that of the hour an editor asks for, or else that of the game world. A scene without a world plays by day.
        /// </summary>
        private float GetDayShare()
        {
            if (ShownHour == SceneLight.Hours.Night)
            {
                return 0;
            }

            ICinematicWorldLight LitWorld = World as ICinematicWorldLight;
            if (ShownHour == SceneLight.Hours.Always && LitWorld != null)
            {
                return LitWorld.DayShare;
            }

            return 1;
        }

        private SceneLighting GetGroupLighting(string LightingGroup, float Frame)
        {
            if (!DicLightingGroup.TryGetValue(LightingGroup, out LightingGroupSample GroupSample))
            {
                GroupSample = new LightingGroupSample();
                DicLightingGroup.Add(LightingGroup, GroupSample);
            }

            SceneLight ActiveLight = GetActiveLight(LightingGroup, SceneLight.Hours.Always, Frame);
            float LightWeight = GetLightingTransitionWeight(LightingGroup, ActiveLight, Frame);
            SamplePointLights(LightingGroup, Frame);
            bool IsTimed = HasTimedLight(LightingGroup);
            bool LightingChanged = IsTimed || ActiveLight != GroupSample.DirectionalLightCue || LightWeight != GroupSample.LightWeight;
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
                LightingChanged |= PointLightCue != null && PointLightCue.Hour != SceneLight.Hours.Always;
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
            SceneLightState ShownLight = default;
            if (IsTimed)
            {
                ShownLight = GetTimedLight(LightingGroup, Frame);
            }
            else if (ActiveLight != null)
            {
                ShownLight = new SceneLightState(ActiveLight);
            }

            bool HasDirectionalLighting = ShownLight.IsOn;
            if (!HasDirectionalLighting && !HasPointLightCues)
            {
                GroupSample.Lighting = SceneLighting.Unlit;
                return GroupSample.Lighting;
            }

            SceneLighting Lighting = new SceneLighting();
            float LightIntensity = 0.3f + 0.7f * LightWeight;
            if (HasDirectionalLighting)
            {
                Lighting.Ambient = Vector3.Lerp(new Vector3(0.25f), ShownLight.Ambient, LightWeight);
                Lighting.LightDirections = new Vector4[] { new Vector4(ShownLight.Direction, 1), new Vector4(ShownLight.FillDirection, 1) };
                Lighting.LightColors = new Vector3[] { ShownLight.Color * LightIntensity, ShownLight.FillColor * LightIntensity };
            }

            for (int P = 0; P < GroupSample.ArrayPointLightCue.Length; P++)
            {
                ScenePointLight PointLightCue = GroupSample.ArrayPointLightCue[P];
                if (PointLightCue != null && PointLightCue.Radius > 0)
                {
                    // Point lights use three times the authored RGB at full intensity.
                    Vector3 Color = CinematicScene.ReadVector(PointLightCue.Color, Vector3.One) * 3 * GetHourShare(PointLightCue.Hour);
                    Lighting.ListPointLight.Add(new PointLight(GroupSample.ArrayPointLightPosition[P], Color, PointLightCue.Radius));
                }
            }

            GroupSample.Lighting = Lighting;
            return Lighting;
        }

        /// <summary>
        /// The group whose lights a character of the world takes: the one with its own name when the scene has lights for it, or that of all of them.
        /// </summary>
        private string GetWorldLightingGroup(string CharacterName)
        {
            foreach (SceneLight LightCue in Scene.ListLight)
            {
                if (LightCue.LightingGroup == CharacterName)
                {
                    return CharacterName;
                }
            }

            foreach (ScenePointLight PointLightCue in Scene.ListPointLight)
            {
                if (PointLightCue.LightingGroup == CharacterName)
                {
                    return CharacterName;
                }
            }

            return SceneLight.WorldCharactersGroup;
        }

        /// <summary>
        /// The light of a model that stands for a character of the world while no game shows it. Lights for the characters of the world keep the axes of the scene, when those of the
        /// models of a stage turn with each model.
        /// </summary>
        private SceneLighting GetStandInLighting(string CharacterName, SceneLighting StageLighting, Matrix World, float Frame)
        {
            string LightingGroup = GetWorldLightingGroup(CharacterName);
            SceneLight WorldLight = GetActiveLight(LightingGroup, SceneLight.Hours.Always, Frame);
            SceneLighting WorldLighting = GetGroupLighting(LightingGroup, Frame);
            // A light without a direction only dims its character, over lights that only the game knows.
            bool OnlyDims = WorldLight != null && WorldLight.Direction.Length == 0;
            if (!WorldLighting.Enabled || OnlyDims)
            {
                return StageLighting;
            }

            SceneLighting StandInLighting = new SceneLighting();
            StandInLighting.ListPointLight.AddRange(WorldLighting.ListPointLight);
            if (WorldLighting.LightDirections.Length == 0)
            {
                StandInLighting.Ambient = Vector3.One;
                if (StageLighting.Enabled)
                {
                    StandInLighting.Ambient = StageLighting.Ambient;
                    StandInLighting.LightDirections = StageLighting.LightDirections;
                    StandInLighting.LightColors = StageLighting.LightColors;
                }

                return StandInLighting;
            }

            StandInLighting.Ambient = WorldLighting.Ambient;
            StandInLighting.LightColors = WorldLighting.LightColors;
            StandInLighting.LightDirections = new Vector4[WorldLighting.LightDirections.Length];
            Matrix ModelSpace = Matrix.Invert(World);
            for (int L = 0; L < StandInLighting.LightDirections.Length; L++)
            {
                Vector4 WorldDirection = WorldLighting.LightDirections[L];
                Vector3 ModelDirection = Vector3.TransformNormal(new Vector3(WorldDirection.X, WorldDirection.Y, WorldDirection.Z), ModelSpace);
                if (ModelDirection.LengthSquared() > 0)
                {
                    StandInLighting.LightDirections[L] = new Vector4(Vector3.Normalize(ModelDirection), 1);
                }
            }

            return StandInLighting;
        }

        private Vector3 GetPointLightPosition(ScenePointLight PointLightCue, float Frame)
        {
            Vector3 Position = CinematicScene.ReadVector(PointLightCue.Position, Vector3.Zero);
            if (string.IsNullOrEmpty(PointLightCue.PositionNode))
            {
                return Position;
            }

            foreach (CinematicStageModel StageObject in Stage.ListStageModel)
            {
                // The world places the characters it lent, and a holder what it holds.
                bool IsPlacedElsewhere = StageObject.WorldCharacter != null || GetHolder(StageObject, GetStoryFrame(Frame), out int HolderNodeIndex) != null;
                if (IsPlacedElsewhere && StageObject.Placement.Name == PointLightCue.PositionNode)
                {
                    return Vector3.Transform(Position, GetModelWorld(StageObject, Frame, 0));
                }
            }

            foreach (SceneModel StagePlacement in Scene.ListModel)
            {
                if (StagePlacement.Name == PointLightCue.PositionNode)
                {
                    Vector3 InitialPosition = CinematicScene.ReadVector(StagePlacement.PositionText, Vector3.Zero);
                    Quaternion InitialRotation = StagePlacement.GetPlacedRotation();
                    Matrix World = GetObjectTransform(StagePlacement.Name, InitialPosition, InitialRotation, new Vector3(StagePlacement.Scale), Frame);
                    return Vector3.Transform(Position, World);
                }
            }

            return Stage.Motion.GetObjectPosition(PointLightCue.PositionNode, Position, GetStoryFrame(Frame));
        }

        private void SamplePointLights(string LightingGroup, float Frame)
        {
            Array.Clear(ArraySampledPointLight, 0, ArraySampledPointLight.Length);
            foreach (ScenePointLight PointLightCue in Scene.ListPointLight)
            {
                if (PointLightCue.LightingGroup != LightingGroup || !PointLightCue.IsPlaying(Frame) || PointLightCue.Slot < 1 || PointLightCue.Slot > ArraySampledPointLight.Length)
                {
                    continue;
                }

                int SlotIndex = PointLightCue.Slot - 1;
                ScenePointLight PreviousCue = ArraySampledPointLight[SlotIndex];
                if (PointLightCue.TakesOver(PreviousCue))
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
                    if (TransitionCue.TakesOver(ActiveLight) && TransitionCue.IsPlaying(Frame)
                        && (string.IsNullOrEmpty(TransitionCue.LightingGroup) || TransitionCue.LightingGroup == LightingGroup)
                        && TransitionCue.TakesOver(ActiveTransition))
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
            BoxSetsTextSpeed = false;
            BoxShowsSpacesAtOnce = false;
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
            return GetVisibleCharacterCount(DialogueRevealFrames);
        }

        private int GetVisibleCharacterCount(double RevealFrames)
        {
            int TimedCharacterCount = Convert.ToInt32(Math.Min(DialoguePage.Text.Length, Math.Floor(RevealFrames / ActiveDialogue.RevealFramesPerCharacter)));
            if (!BoxShowsSpacesAtOnce)
            {
                return TimedCharacterCount;
            }

            int VisibleCharacterCount = 0;
            foreach (char ActiveCharacter in DialoguePage.Text)
            {
                if (!char.IsWhiteSpace(ActiveCharacter))
                {
                    if (TimedCharacterCount == 0)
                    {
                        break;
                    }

                    TimedCharacterCount--;
                }

                VisibleCharacterCount++;
            }

            return VisibleCharacterCount;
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
            if (ChoosingAnswer)
            {
                GetAnswerMenu().Draw(g, Canvas, ListOfferedAnswer, SelectedAnswerIndex);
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
            Stage.ReleaseToWorld();
            foreach (CinematicStage LoadedStage in ListStage)
            {
                LoadedStage.Dispose();
            }

            foreach (SceneModelPainter ModelPainter in ListModelPainter)
            {
                ModelPainter.Dispose();
            }

            Audio.ReleaseSounds();

            if (ScenePlayer != null)
            {
                ScenePlayer.Dispose();
            }
            ModelDrawBatch.Dispose();
            ShadowVolumes.Dispose();
            StagePicture.Dispose();
            if (Dissolve != null)
            {
                Dissolve.Dispose();
            }

            if (PromptDisplay != null)
            {
                PromptDisplay.Dispose();
            }
            ModelEffect.Dispose();
        }
    }
}
