using System;
using System.Collections.Generic;
using System.IO;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens;

namespace ProjectEternity.Editors.SceneEditor
{
    public sealed class CinematicPreview : GraphicsDeviceControl
    {
        private ContentManager PreviewContent;
        private SpriteBatch PreviewBatch;
        private CustomSpriteBatch g;
        // While a game shows the scene, it only finds, marks and moves things over the game's picture.
        private CinematicPlayback Playback;
        private CinematicScene Scene;
        private string ScenePath;
        private string StoryPlayerName;
        private string StoryPlayerModelPath;
        private string StoryPlayerPortraitPath;
        // The frame on screen: that of a page of a dialogue, or of the scene when there is no dialogue.
        private SceneDialogue ShownDialogue;
        private int ShownPageIndex;
        private int ShownFrame;
        private readonly SceneGameView GameView;
        // What the game's world gives the scene, as it came; empty without a game.
        private byte[] ArrayCastByte;
        // Null without a game.
        private SceneGameWorld GameWorld;
        private Texture2D GamePicture;
        private Texture2D MarkerTexture;
        private string _MarkedObjectName;
        // The model files of the scene shown, kept from one loading to the next.
        private readonly ModelLibrary Library;
        // The gesture whose bones are shown over its model, or null, and the bone the mouse is on in a menu.
        private SceneGesture MarkedGesture;
        private string PointedBoneName;
        // The face whose look is shown, or null.
        private SceneFace MarkedFace;
        private ScenePointLight MarkedPointLight;
        private SceneLight.Hours ShownHour;
        private bool _FreeView;
        // Whether the scene plays here instead of in a game.
        private bool PlaysAlone;
        // The answers the scene is shown through and the one whose timeline is open, kept for the next loading.
        private HashSet<SceneAnswer> SetShownAnswer;
        // The answers of other scenes the player is supposed to have given before.
        private List<string> ListStoryAnswer;
        private List<string> ListTrueFact;
        private SceneAnswer OpenAnswer;
        // The scene played through them in its whole length.
        private CinematicScene ShownRoute;
        // Where the free view was left, to come back to it; null until it is opened.
        private SceneCameraPose FreePose;

        // The object the mouse can move, shown with a cross; empty for none.
        public string MarkedObjectName
        {
            get
            {
                return _MarkedObjectName;
            }
            set
            {
                if (_MarkedObjectName != value)
                {
                    _MarkedObjectName = value;
                    Invalidate();
                }
            }
        }

        // Whether the preview looks through its own camera instead of the scene's.
        public bool FreeView
        {
            get
            {
                return _FreeView;
            }
        }

        // The frame the preview is on, counted along the route it shows. The scene that plays skips the time left to press a button that goes on at once.
        public int Frame
        {
            get
            {
                if (GameView.IsPlaying)
                {
                    return Playback.Frame;
                }

                SceneRoutePart PlayedPart = Playback.PlayingRoute.GetRoutePart(Playback.Frame);
                int RouteFrame = ShownRoute.GetRouteFrame(PlayedPart.Timeline, PlayedPart.GetTimelineFrame(Playback.Frame));
                if (RouteFrame < 0)
                {
                    // It plays another scene, or an answer the route doesn't go through yet.
                    return Playback.Frame;
                }

                return RouteFrame;
            }
        }

        public string PlayingScenePath
        {
            get
            {
                return Playback.PlayingScenePath;
            }
        }

        public CinematicScene PlayingScene
        {
            get
            {
                return Playback.PlayingScene;
            }
        }

        // The dialogue page whose timeline is playing, and the frame it is on; null while the scene's own timeline plays.
        public SceneDialoguePage MovingPage
        {
            get
            {
                return Playback.MovingPage;
            }
        }

        public int PageFrame
        {
            get
            {
                return Playback.PageFrame;
            }
        }

        public SceneCameraPose CameraPose
        {
            get
            {
                return Playback.GetCurrentCameraPose();
            }
        }

        public bool WaitingForConfirm
        {
            get
            {
                if (GameView.FollowsPlay)
                {
                    return GameView.GameAnswer.WaitingForConfirm;
                }

                return Playback.WaitingForConfirm;
            }
        }

        // Whether the answers of the dialogue are shown.
        public bool ChoosingAnswer
        {
            get
            {
                if (GameView.FollowsPlay)
                {
                    return GameView.GameAnswer.ChoosingAnswer;
                }

                return Playback.ChoosingAnswer;
            }
        }

        // The button the player has to press while the scene plays; null when there is none.
        public SceneButtonPrompt AskedPrompt
        {
            get
            {
                if (GameView.FollowsPlay)
                {
                    return GameView.GetAskedPrompt();
                }

                if (GameView.IsPlaying)
                {
                    return null;
                }

                return Playback.AskedPrompt;
            }
        }

        // The share of the asked QTE that is done, from 0 to 1.
        public float PromptShare
        {
            get
            {
                if (GameView.FollowsPlay)
                {
                    return GameView.GameAnswer.PromptShare;
                }

                return Playback.PromptProgress.GetShare();
            }
        }

        // The last answer chosen while the scene plays; null before the first one.
        public SceneAnswer ChosenAnswer
        {
            get
            {
                if (GameView.FollowsPlay)
                {
                    return GameView.GetChosenAnswer();
                }

                return Playback.ChosenAnswer;
            }
        }

        public bool Finished
        {
            get
            {
                if (GameView.IsPlaying)
                {
                    return GameView.PlayEnded;
                }

                return Playback.Finished;
            }
        }

        public string PendingSignal
        {
            get
            {
                if (GameView.FollowsPlay)
                {
                    return GameView.GameAnswer.PendingSignal;
                }

                return Playback.PendingSignal;
            }
        }

        // Whether the workbench asks an open game to show the scene.
        public bool AsksGame
        {
            get
            {
                return GameView.IsOn;
            }
        }

        // The last answer of the game; null while none answers.
        public SceneViewAnswer GameAnswer
        {
            get
            {
                return GameView.GameAnswer;
            }
        }

        // Whether the game is the one that plays the scene.
        public bool PlaysInGame
        {
            get
            {
                return GameView.IsPlaying;
            }
        }

        // What the game's world gives the scene; null while no game shows it.
        public SceneViewCast GameCast
        {
            get
            {
                if (GameWorld == null)
                {
                    return null;
                }

                return GameWorld.Cast;
            }
        }

        public bool WaitingForVideoFrame
        {
            get
            {
                return Playback.WaitingForVideoFrame;
            }
        }

        public CinematicPreview()
        {
            Library = new ModelLibrary();
            GameView = new SceneGameView();
            ArrayCastByte = Array.Empty<byte>();
            SetShownAnswer = new HashSet<SceneAnswer>();
            ListStoryAnswer = new List<string>();
            ListTrueFact = new List<string>();
            _MarkedObjectName = string.Empty;
            PointedBoneName = string.Empty;
        }

        /// <summary>
        /// Shows the bones a gesture moves over its model; null shows none.
        /// </summary>
        public void MarkGesture(SceneGesture Gesture)
        {
            MarkedGesture = Gesture;
            PointedBoneName = string.Empty;
            Invalidate();
        }

        /// <summary>
        /// Shows, in another color, the bones another choice would add to the marked gesture; an empty name shows none.
        /// </summary>
        public void PointAtBone(string BoneName)
        {
            PointedBoneName = BoneName;
            Invalidate();
        }

        /// <summary>
        /// Shows what the eyes of a face look at: a line from its head; null shows none.
        /// </summary>
        public void MarkFace(SceneFace Face)
        {
            MarkedFace = Face;
            Invalidate();
        }

        /// <summary>
        /// A copy of the cue that gives a model its face on the frame on screen; null before its first one.
        /// </summary>
        public SceneLight GetShownLight(string LightingGroup, SceneLight.Hours Hour)
        {
            return Playback.GetShownLight(LightingGroup, Hour);
        }

        /// <summary>
        /// Shows the lights of a part of the day, here and in the open game, whatever its hour; always for those of its hour.
        /// </summary>
        public void ShowHour(SceneLight.Hours Hour)
        {
            if (ShownHour == Hour)
            {
                return;
            }

            ShownHour = Hour;
            Playback.ShownHour = Hour;
            if (GameView.IsOn)
            {
                GiveSceneToGame();
                GameView.Show(ShownDialogue, ShownPageIndex, ShownFrame);
            }

            Invalidate();
        }

        public ScenePointLight GetShownPointLight(string LightingGroup, int Slot)
        {
            return Playback.GetShownPointLight(LightingGroup, Slot);
        }

        /// <summary>
        /// From the axes the lights of a group are written in to those of the camera. The characters of a game world are lit along the axes of the scene, and the models of a stage along
        /// their own: the first one of the group then stands for the others.
        /// </summary>
        public Matrix GetLightView(string LightingGroup)
        {
            Matrix SceneView = Matrix.Identity;
            if (Playback.GetCurrentCameraMatrices(GetCanvas(ClientSize.Width, ClientSize.Height), out Matrix View, out Matrix Projection))
            {
                SceneView = View;
                SceneView.Translation = Vector3.Zero;
            }

            foreach (SceneModel StageModel in Scene.ListModel)
            {
                if (StageModel.LightingGroup == LightingGroup)
                {
                    return Matrix.CreateFromQuaternion(GetObjectRotation(StageModel.Name)) * SceneView;
                }
            }

            return SceneView;
        }

        /// <summary>
        /// Shows a light as the mouse just changed it. RouteFrame: its frame along the shown path.
        /// </summary>
        public void ReloadLight(SceneLight Light, int RouteFrame)
        {
            Playback.ReloadLight(Light, RouteFrame);
            GiveSceneToGame();
            Invalidate();
        }

        public void ReloadPointLight(ScenePointLight PointLight, int RouteFrame)
        {
            Playback.ReloadPointLight(PointLight, RouteFrame);
            GiveSceneToGame();
            Invalidate();
        }

        public SceneFilmLook GetShownLook()
        {
            return Playback.GetShownLook();
        }

        /// <summary>
        /// Shows a film look as the mouse just changed it, until the scene is loaded again.
        /// </summary>
        public void ShowEditedLook(SceneFilmLook Look)
        {
            Playback.EditedLook = Look;
            GiveSceneToGame();
            Invalidate();
        }

        /// <summary>
        /// Shows where a point light is, for the mouse to move it; null for none.
        /// </summary>
        public void MarkPointLight(ScenePointLight PointLight)
        {
            MarkedPointLight = PointLight;
            Invalidate();
        }

        /// <summary>
        /// Starts moving the marked point light when the mouse is on its square; null when it isn't.
        /// </summary>
        public SceneObjectDrag StartPointLightDrag(int X, int Y)
        {
            const float SquareReach = 12;
            Rectangle Canvas = GetCanvas(ClientSize.Width, ClientSize.Height);
            if (MarkedPointLight == null || !Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return null;
            }

            Vector3 Position = Playback.GetShownPosition(MarkedPointLight);
            Vector3 ScreenPosition = new Viewport(Canvas).Project(Position, Projection, View, Matrix.Identity);
            Vector2 Mouse = new Vector2(X, Y);
            if (ScreenPosition.Z > 1 || Vector2.Distance(new Vector2(ScreenPosition.X, ScreenPosition.Y), Mouse) > SquareReach)
            {
                return null;
            }

            Matrix HolderWorld = Matrix.Identity;
            if (MarkedPointLight.PositionNode.Length > 0)
            {
                HolderWorld = GetObjectPlace(MarkedPointLight.PositionNode);
            }

            return new SceneObjectDrag(Canvas, View, Projection, Position, HolderWorld, Mouse);
        }

        public SceneFace GetShownFace(string ModelName)
        {
            return Playback.GetShownFace(ModelName);
        }

        public List<string> GetModelBoneNames(string ModelName)
        {
            return Playback.GetModelBoneNames(ModelName);
        }

        public List<string> GetModelClipNames(string ModelName)
        {
            return Playback.GetModelClipNames(ModelName);
        }

        public List<string> GetModelMaterialNames(string ModelName)
        {
            return Playback.GetModelMaterialNames(ModelName);
        }

        /// <summary>
        /// The mouth movement of a page's voice; null when it can't be read.
        /// </summary>
        public VoiceMouthMovement GetMouthMovement(string VoicePath)
        {
            StartSoundSystem();
            return Playback.GetMouthMovement(VoicePath);
        }

        public void Preload()
        {
            OnCreateControl();
        }

        protected override void Initialize()
        {
            // The stage drawn apart to be blurred or colored would come back over an erased window, and its edges around the picture would stay purple.
            GraphicsDevice.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
            PreviewContent = new ContentManager(Services, Path.GetFullPath("Content"));
            PreviewBatch = new SpriteBatch(GraphicsDevice);
            g = new CustomSpriteBatch(PreviewBatch);
            MarkerTexture = new Texture2D(GraphicsDevice, 1, 1);
            MarkerTexture.SetData(new Color[] { Color.White });
        }

        // ScenePath: from the content folder.
        public void LoadScene(string ScenePath, CinematicScene Scene, int Frame, string StoryPlayerName, string StoryPlayerModelPath, string StoryPlayerPortraitPath)
        {
            this.ScenePath = ScenePath;
            this.Scene = Scene;
            this.StoryPlayerName = StoryPlayerName;
            this.StoryPlayerModelPath = StoryPlayerModelPath;
            this.StoryPlayerPortraitPath = StoryPlayerPortraitPath;
            LoadPlayback();
            GiveSceneToGame();
            ScrubTo(Frame);
        }

        private void LoadPlayback()
        {
            if (Playback != null)
            {
                Playback.Dispose();
            }

            // Mouths follow the voices even on a still frame.
            if (Scene.ListMouthTexture.Count > 0)
            {
                StartSoundSystem();
            }

            string StoryPlayerModelFilePath = string.Empty;
            if (StoryPlayerModelPath.Length > 0)
            {
                StoryPlayerModelFilePath = Path.Combine(PreviewContent.RootDirectory, StoryPlayerModelPath);
            }

            Playback = new CinematicPlayback(Scene, GraphicsDevice, PreviewContent, StoryPlayerName, StoryPlayerModelFilePath, StoryPlayerPortraitPath, GameWorld, Library);
            Playback.ShownHour = ShownHour;
            ShowPlaybackAnswers();
            Library.ForgetUnusedFiles();
            ShowView();
        }

        private void GiveSceneToGame()
        {
            if (GameView.IsOn)
            {
                // The game lights by its own hour: it gets the lights of the shown one as if they were for every hour.
                List<SceneEvent> ListTimedLight = SceneLightEdit.HoldHour(Scene, ShownHour, out List<SceneLight.Hours> ListOwnHour, out List<string> ListOwnGroup);
                GameView.ReadScene(ScenePath, Scene);
                SceneLightEdit.ReleaseHour(ListTimedLight, ListOwnHour, ListOwnGroup);
                GameView.ShowAnswers(SetShownAnswer, ListStoryAnswer, ListTrueFact, OpenAnswer);
                GameView.ShowCamera(Playback.FreeCamera);
            }
        }

        /// <summary>
        /// Shows the scene in the world of the open game, or only here again.
        /// </summary>
        public void ToggleGame()
        {
            if (GameView.IsOn)
            {
                GameView.TurnOff();
                FollowGameWorld();
            }
            else
            {
                GameView.TurnOn();
                GiveSceneToGame();
                GameView.Show(ShownDialogue, ShownPageIndex, ShownFrame);
            }
        }

        /// <summary>
        /// Takes the last picture of the game and asks it for the next one.
        /// </summary>
        public void FollowGame()
        {
            // A game that opens meanwhile doesn't stop what plays here.
            if (PlaysAlone && !Playback.Finished)
            {
                return;
            }

            if (GameView.ReceiveAnswer())
            {
                FollowGameWorld();
                if (GameView.GameAnswer != null && GameView.GameAnswer.State == SceneViewAnswer.States.Shown)
                {
                    TakeGamePicture();
                    GameWorld.SetPoses(GameView.GameAnswer.ListBodyPose);
                    FollowGameFrame();
                }

                Invalidate();
            }

            GameView.Ask();
        }

        /// <summary>
        /// Loads the scene again when other people of a game play in it, or when the game that showed it is gone.
        /// </summary>
        private void FollowGameWorld()
        {
            byte[] ArrayGivenCastByte = Array.Empty<byte>();
            if (GameView.HasPicture)
            {
                ArrayGivenCastByte = ArrayCastByte;
                if (GameView.GameAnswer.State == SceneViewAnswer.States.Shown)
                {
                    ArrayGivenCastByte = GameView.GameAnswer.ArrayCastByte;
                }
            }

            if (ArrayGivenCastByte.AsSpan().SequenceEqual(ArrayCastByte))
            {
                return;
            }

            ArrayCastByte = ArrayGivenCastByte;
            GameWorld = null;
            if (ArrayCastByte.Length > 0)
            {
                GameWorld = new SceneGameWorld(new SceneViewCast(ArrayCastByte));
            }

            LoadPlayback();
            ScrubPlayback();
        }

        private void TakeGamePicture()
        {
            SceneViewPicture Picture = GameView.Picture;
            if (GamePicture == null || GamePicture.Width != Picture.Width || GamePicture.Height != Picture.Height)
            {
                if (GamePicture != null)
                {
                    GamePicture.Dispose();
                }

                GamePicture = new Texture2D(GraphicsDevice, Picture.Width, Picture.Height);
            }

            GamePicture.SetData(Picture.ArrayPixel, 0, Picture.Width * Picture.Height);
        }

        /// <summary>
        /// Goes to the frame the game plays. Where it went on to another scene, this one stays on its last frame.
        /// </summary>
        private void FollowGameFrame()
        {
            SceneViewAnswer PlayAnswer = GameView.GameAnswer;
            if (!GameView.FollowsPlay || PlayAnswer.NextScenePath.Length > 0)
            {
                return;
            }

            SceneDialogue WaitingDialogue = GameView.GetWaitingDialogue();
            if (WaitingDialogue == null)
            {
                int RouteFrame = GameView.GetRouteFrame(ShownRoute);
                if (RouteFrame < 0)
                {
                    // The route doesn't go yet through the answer the game was given.
                    RouteFrame = PlayAnswer.Frame;
                }

                SetShownFrame(null, 0, RouteFrame);
            }
            else
            {
                SetShownFrame(WaitingDialogue, PlayAnswer.PageIndex, PlayAnswer.PageFrame);
            }

            ScrubPlayback();
        }

        /// <summary>
        /// Shows the scene through these answers from the next scrub on, the open one in its whole length, as if those of other scenes had been given before.
        /// Route: the scene played through them.
        /// </summary>
        public void ShowAnswers(HashSet<SceneAnswer> SetShownAnswer, List<string> ListStoryAnswer, List<string> ListTrueFact, SceneAnswer OpenAnswer, CinematicScene Route)
        {
            ShownRoute = Route;
            this.SetShownAnswer = SetShownAnswer;
            this.ListStoryAnswer = ListStoryAnswer;
            this.ListTrueFact = ListTrueFact;
            this.OpenAnswer = OpenAnswer;
            if (Playback != null)
            {
                ShowPlaybackAnswers();
                GameView.ShowAnswers(SetShownAnswer, ListStoryAnswer, ListTrueFact, OpenAnswer);
                if (GameView.FollowsPlay)
                {
                    // The frame the game plays is counted along the answer it was just given.
                    FollowGameFrame();
                    ScrubPlayback();
                }
            }
        }

        private void ShowPlaybackAnswers()
        {
            Playback.ListStoryAnswer.Clear();
            Playback.ListStoryAnswer.AddRange(ListStoryAnswer);
            Playback.Facts = new SceneListedFacts(ListTrueFact);
            Playback.ShowAnswers(SetShownAnswer, OpenAnswer);
        }

        /// <summary>
        /// The number of the answer shown at that point; -1 when there is none.
        /// </summary>
        public int GetAnswerAt(int X, int Y)
        {
            if (!ChoosingAnswer)
            {
                return -1;
            }

            Rectangle Canvas = GetCanvas(ClientSize.Width, ClientSize.Height);
            return Playback.GetAnswerAt(Canvas, new Vector2(X, Y));
        }

        public SceneAnswer GetOfferedAnswer(int AnswerIndex)
        {
            return Playback.GetOfferedAnswer(AnswerIndex);
        }

        public void ChooseAnswer(int AnswerIndex)
        {
            if (GameView.IsPlaying)
            {
                GameView.ChooseAnswer(AnswerIndex);
                return;
            }

            Playback.ChooseAnswer(AnswerIndex);
            Invalidate();
        }

        /// <summary>
        /// Presses the button the scene asks for, whichever it is in the game.
        /// </summary>
        public void PressAskedButton()
        {
            if (GameView.IsPlaying)
            {
                GameView.PressButton();
                return;
            }

            Playback.PressAskedButton();
            Invalidate();
        }

        /// <summary>
        /// Shows the keys and placements changed since the scene was loaded, once a frame is scrubbed to.
        /// </summary>
        public void ReloadPlacements()
        {
            Playback.ReloadPlacements();
            GiveSceneToGame();
        }

        /// <summary>
        /// What the open game says of the scene it is asked to show; empty when none is asked.
        /// </summary>
        public string GetGameStatus()
        {
            if (!AsksGame)
            {
                return string.Empty;
            }

            if (GameAnswer == null)
            {
                return "No game answers. Load its world and start its Remote Control.";
            }

            switch (GameAnswer.State)
            {
                case SceneViewAnswer.States.Refused:
                    return "The game can't show it: " + GameAnswer.Message.ReplaceLineEndings(" ");

                case SceneViewAnswer.States.GettingReady:
                    return "The game gets ready: " + GameAnswer.Message;

                case SceneViewAnswer.States.Shown:
                    return "In the game: " + GameAnswer.Message;

                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// The part of the control the scene is drawn in: 16:9, or the shape of the game's picture.
        /// </summary>
        private Rectangle GetCanvas(int WindowWidth, int WindowHeight)
        {
            int ShapeWidth = 16;
            int ShapeHeight = 9;
            if (GameView.HasPicture)
            {
                ShapeWidth = GamePicture.Width;
                ShapeHeight = GamePicture.Height;
            }

            int Width = Math.Max(1, Math.Min(WindowWidth, WindowHeight * ShapeWidth / ShapeHeight));
            int Height = Math.Max(1, Math.Min(WindowHeight, WindowWidth * ShapeHeight / ShapeWidth));
            return new Rectangle((WindowWidth - Width) / 2, (WindowHeight - Height) / 2, Width, Height);
        }

        public string GetObjectAt(int X, int Y)
        {
            Rectangle Canvas = GetCanvas(ClientSize.Width, ClientSize.Height);
            Vector2 CanvasPoint = new Vector2(X, Y);
            string ObjectName = Playback.GetObjectAt(Canvas, CanvasPoint);
            if (ObjectName.Length == 0 && GameWorld != null)
            {
                return GetGameCharacterAt(Canvas, CanvasPoint);
            }

            return ObjectName;
        }

        /// <summary>
        /// The game's character whose bones pass the closest to a point; empty when none is close enough. Its body is only drawn by the game.
        /// </summary>
        private string GetGameCharacterAt(Rectangle Canvas, Vector2 CanvasPoint)
        {
            string CharacterName = string.Empty;
            float ClosestDistance = 1;
            if (!Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return CharacterName;
            }

            foreach (SceneWorldModel CastModel in Scene.ListWorldModel)
            {
                if (!IsGameCharacter(CastModel.Name))
                {
                    continue;
                }

                SceneLineView BodyView = CreateBoneView(Canvas, View, Projection, CastModel.Name, new List<string>());
                float BodyDistance = BodyView.GetBodyDistance(CanvasPoint);
                if (BodyDistance < ClosestDistance)
                {
                    ClosestDistance = BodyDistance;
                    CharacterName = CastModel.Name;
                }
            }

            return CharacterName;
        }

        /// <summary>
        /// Whether an object of the scene is a character of the game on screen.
        /// </summary>
        public bool IsGameCharacter(string ObjectName)
        {
            if (GameWorld == null)
            {
                return false;
            }

            foreach (SceneWorldModel CastModel in Scene.ListWorldModel)
            {
                if (CastModel.Name == ObjectName)
                {
                    return CastModel.WorldName.Length > 0;
                }
            }

            return false;
        }

        /// <summary>
        /// A camera that shows everyone on the stage; null while nothing stands there.
        /// </summary>
        public SceneCameraPose GetStagePose()
        {
            return Playback.GetStagePose(GetCanvas(ClientSize.Width, ClientSize.Height));
        }

        /// <summary>
        /// Starts moving an object with the mouse; null when it isn't on the stage at this moment.
        /// </summary>
        public SceneObjectDrag StartDrag(string ObjectName, int X, int Y)
        {
            Rectangle Canvas = GetCanvas(ClientSize.Width, ClientSize.Height);
            if (!Playback.GetObjectPlacement(ObjectName, out Vector3 Position, out Matrix HolderWorld) || !Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return null;
            }

            return new SceneObjectDrag(Canvas, View, Projection, Position, HolderWorld, new Vector2(X, Y));
        }

        /// <summary>
        /// Opens the free view where it was left, or first where the scene's camera is, or goes back to the scene's camera.
        /// </summary>
        public void ToggleFreeView()
        {
            _FreeView = !_FreeView;
            if (_FreeView && FreePose == null)
            {
                FreePose = Playback.GetCurrentCameraPose();
                FreePose.Roll = 0;
            }

            ShowView();
        }

        /// <summary>
        /// Goes back to the scene's camera for good: the next free view starts from it.
        /// </summary>
        public void ForgetFreeView()
        {
            _FreeView = false;
            FreePose = null;
            ShowView();
        }

        public void MoveFreeView(Vector3 Position, Vector3 Target)
        {
            FreePose = new SceneCameraPose(Position, Target, FreePose.FieldOfView, 0);
            ShowView();
        }

        /// <summary>
        /// Brings the free view in front of an object, from the side and distance it is already at.
        /// </summary>
        public bool CenterFreeView(string ObjectName)
        {
            if (!Playback.GetObjectPlacement(ObjectName, out Vector3 Position, out Matrix HolderWorld))
            {
                return false;
            }

            MoveFreeView(FreePose.Position + Position - FreePose.Target, Position);
            return true;
        }

        private void ShowView()
        {
            if (Playback == null)
            {
                return;
            }

            Playback.FreeCamera = null;
            if (_FreeView)
            {
                Playback.FreeCamera = FreePose;
            }

            GameView.ShowCamera(Playback.FreeCamera);
            Invalidate();
        }

        public Quaternion GetObjectRotation(string ObjectName)
        {
            return Playback.GetObjectRotation(ObjectName);
        }

        /// <summary>
        /// Where the keys put an object at this moment, in the space of the model holding it.
        /// </summary>
        public Matrix GetObjectPlace(string ObjectName)
        {
            return Playback.GetObjectPlace(ObjectName);
        }

        /// <summary>
        /// The model holding an object at this moment, and the node it is held by; an empty name for an object nothing holds.
        /// </summary>
        public string GetHolderName(string ObjectName, out int NodeIndex)
        {
            return Playback.GetHolderName(ObjectName, out NodeIndex);
        }

        public Matrix GetNodeWorld(string ModelName, int NodeIndex)
        {
            return Playback.GetNodeWorld(ModelName, NodeIndex);
        }

        public int GetModelNodeIndex(string ModelName, string NodeName)
        {
            return Playback.GetModelNodeIndex(ModelName, NodeName);
        }

        /// <summary>
        /// Starts moving the free view or the camera on screen with the mouse; null when the scene shows none at this moment.
        /// </summary>
        public SceneCameraDrag StartCameraDrag(int X, int Y)
        {
            if (_FreeView)
            {
                return new SceneCameraDrag(string.Empty, GetCanvas(ClientSize.Width, ClientSize.Height).Height, FreePose, FreePose, new Vector2(X, Y));
            }

            SceneCameraCut CameraCut = Playback.GetCurrentCameraCut();
            if (CameraCut == null || Playback.IsPlayingVideo)
            {
                return null;
            }

            int CanvasHeight = GetCanvas(ClientSize.Width, ClientSize.Height).Height;
            return new SceneCameraDrag(CameraCut.CameraName, CanvasHeight, Playback.GetCurrentCameraPose(), Playback.GetKeyedCameraPose(CameraCut.CameraName), new Vector2(X, Y));
        }

        public void ScrubTo(int Frame)
        {
            ScrubToPage(null, 0, Frame);
        }

        /// <summary>
        /// Shows a frame of a page of a dialogue, or one of the scene when Dialogue is null.
        /// </summary>
        public void ScrubToPage(SceneDialogue Dialogue, int PageIndex, int PageFrame)
        {
            PlaysAlone = false;
            SetShownFrame(Dialogue, PageIndex, PageFrame);
            ScrubPlayback();
            GameView.Show(Dialogue, PageIndex, PageFrame);
        }

        private void SetShownFrame(SceneDialogue Dialogue, int PageIndex, int PageFrame)
        {
            ShownDialogue = Dialogue;
            ShownPageIndex = PageIndex;
            ShownFrame = PageFrame;
        }

        private void ScrubPlayback()
        {
            if (ShownDialogue == null)
            {
                Playback.ScrubTo(ShownFrame);
            }
            else
            {
                Playback.ScrubToPage(ShownDialogue, ShownPageIndex, ShownFrame);
            }

            Invalidate();
        }

        public void PlayFrom(int Frame)
        {
            PlayFromPage(null, 0, Frame);
        }

        /// <summary>
        /// Plays from a frame of a page of a dialogue, or from one of the scene when Dialogue is null. A game that shows the scene plays it, with its sounds.
        /// </summary>
        public void PlayFromPage(SceneDialogue Dialogue, int PageIndex, int PageFrame)
        {
            SetShownFrame(Dialogue, PageIndex, PageFrame);
            if (GameView.HasPicture)
            {
                ScrubPlayback();
                GameView.Play(Dialogue, PageIndex, PageFrame);
                return;
            }

            GameView.Show(Dialogue, PageIndex, PageFrame);
            PlaysAlone = true;
            StartSoundSystem();
            if (Dialogue == null)
            {
                Playback.PlayFrom(PageFrame);
            }
            else
            {
                Playback.PlayFromPage(Dialogue, PageIndex, PageFrame);
            }

            Invalidate();
        }

        private static void StartSoundSystem()
        {
            if (GameScreen.FMODSystem == null)
            {
                GameScreen.FMODSystem = new SoundSystem();
            }
        }

        public void CompleteSignal()
        {
            if (GameView.IsPlaying)
            {
                GameView.Confirm();
                return;
            }

            Playback.CompleteSignal(Playback.PendingSignal);
        }

        public void Advance(double ElapsedSeconds, bool ConfirmPressed)
        {
            if (GameView.IsPlaying)
            {
                if (ConfirmPressed)
                {
                    GameView.Confirm();
                }

                return;
            }

            if (GameScreen.FMODSystem != null && SoundSystem.AudioFound)
            {
                GameScreen.FMODSystem.System.update();
            }

            Playback.Update(ElapsedSeconds, ConfirmPressed, false);
            Invalidate();
        }

        protected override void Draw()
        {
            GraphicsDevice.Clear(Color.Black);
            Viewport WindowViewport = GraphicsDevice.Viewport;
            Rectangle Canvas = GetCanvas(WindowViewport.Width, WindowViewport.Height);
            GraphicsDevice.Viewport = new Viewport(Canvas);
            if (GameView.HasPicture)
            {
                g.Begin(SpriteSortMode.Deferred, BlendState.Opaque);
                g.Draw(GamePicture, new Rectangle(0, 0, Canvas.Width, Canvas.Height), Color.White);
                g.End();
                g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            }
            else
            {
                g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
                Playback.Draw(g, new Rectangle(0, 0, Canvas.Width, Canvas.Height));
            }

            if (_FreeView)
            {
                DrawFreeViewFrame(Canvas.Width, Canvas.Height);
                DrawSceneCamera();
            }

            DrawMarker();
            if (MarkedGesture != null && (!Playback.IsPlayingVideo || _FreeView))
            {
                DrawBones(MarkedGesture.GetBoneNames(), Color.Gold, 0.005f);
                if (PointedBoneName.Length > 0)
                {
                    DrawBones(new List<string> { PointedBoneName }, Color.Cyan, 0.003f);
                }
            }

            if (MarkedFace != null && (!Playback.IsPlayingVideo || _FreeView))
            {
                DrawLook();
            }

            if (MarkedPointLight != null && (!Playback.IsPlayingVideo || _FreeView))
            {
                DrawPointLight();
            }

            g.End();
            GraphicsDevice.Viewport = WindowViewport;
        }

        private void DrawFreeViewFrame(int Width, int Height)
        {
            const int Thickness = 3;
            g.Draw(MarkerTexture, new Rectangle(0, 0, Width, Thickness), Color.DeepSkyBlue);
            g.Draw(MarkerTexture, new Rectangle(0, Height - Thickness, Width, Thickness), Color.DeepSkyBlue);
            g.Draw(MarkerTexture, new Rectangle(0, 0, Thickness, Height), Color.DeepSkyBlue);
            g.Draw(MarkerTexture, new Rectangle(Width - Thickness, 0, Thickness, Height), Color.DeepSkyBlue);
        }

        private void DrawSceneCamera()
        {
            Rectangle Canvas = new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
            if (!Playback.GetSceneCamera(Canvas, out SceneCameraPose CameraPose, out Matrix CameraView) || !Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return;
            }

            SceneCameraOutline CameraOutline = new SceneCameraOutline(Canvas, View, Projection, CameraPose, CameraView);
            DrawLines(CameraOutline.Lines, Color.Orange, 0.002f);
        }

        /// <summary>
        /// Draws the way the marked face looks: a line from its head and a square on what it looks at.
        /// </summary>
        private void DrawLook()
        {
            // The line starts beside the face: over it, it would hide the mouth being set.
            const float HiddenShare = 0.25f;
            Rectangle Canvas = new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
            List<Vector3> ListLineEnd = Playback.GetLookLine(MarkedFace);
            if (ListLineEnd.Count == 0 || !Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return;
            }

            SceneLineView LookView = new SceneLineView(Canvas, View, Projection);
            LookView.AddLine(Vector3.Lerp(ListLineEnd[0], ListLineEnd[1], HiddenShare), ListLineEnd[1]);
            DrawLines(LookView, Color.Tomato, 0.003f);
            DrawJoints(LookView, Color.Tomato, 0.003f);
        }

        /// <summary>
        /// Draws where the marked point light is: a square in its color, a line down to the height the scene counts from, and a circle at its radius.
        /// </summary>
        private void DrawPointLight()
        {
            const int CircleSides = 40;
            Rectangle Canvas = new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
            if (!Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return;
            }

            Vector3 Position = Playback.GetShownPosition(MarkedPointLight);
            SceneLineView CircleView = new SceneLineView(Canvas, View, Projection);
            for (int S = 0; S < CircleSides; S++)
            {
                CircleView.AddLine(Position + GetCirclePoint(S, CircleSides), Position + GetCirclePoint(S + 1, CircleSides));
            }

            DrawLines(CircleView, Color.Orange, 0.003f);
            SceneLineView FootView = new SceneLineView(Canvas, View, Projection);
            FootView.AddLine(new Vector3(Position.X, 0, Position.Z), Position);
            DrawLines(FootView, Color.Orange, 0.003f);
            DrawJoints(FootView, Color.Orange, 0.002f);
        }

        private Vector3 GetCirclePoint(int SideIndex, int SideCount)
        {
            float Angle = MathHelper.TwoPi * SideIndex / SideCount;
            return new Vector3(MathF.Cos(Angle), 0, MathF.Sin(Angle)) * MarkedPointLight.Radius;
        }

        /// <summary>
        /// Draws bones over the marked gesture's model: a line for each one and a square where it starts.
        /// </summary>
        private void DrawBones(List<string> ListBoneName, Color BoneColor, float LayerDepth)
        {
            Rectangle Canvas = new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
            if (!Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return;
            }

            SceneLineView BoneView = CreateBoneView(Canvas, View, Projection, MarkedGesture.ModelName, ListBoneName);
            DrawLines(BoneView, BoneColor, LayerDepth);
            DrawJoints(BoneView, BoneColor, LayerDepth);
        }

        /// <summary>
        /// Draws a square at the second end of each line.
        /// </summary>
        private void DrawJoints(SceneLineView DrawnView, Color JointColor, float LayerDepth)
        {
            const int JointSize = 7;
            for (int P = 1; P < DrawnView.ListLinePoint.Count; P += 2)
            {
                Vector2 Joint = DrawnView.ListLinePoint[P];
                DrawLine(Joint - new Vector2(JointSize / 2f, 0), Joint + new Vector2(JointSize / 2f, 0), JointSize, JointColor, LayerDepth);
            }
        }

        /// <summary>
        /// The bones of a model with those names and everything attached to them, or all of them without a name.
        /// </summary>
        private SceneLineView CreateBoneView(Rectangle Canvas, Matrix View, Matrix Projection, string ModelName, List<string> ListBoneName)
        {
            SceneLineView BoneView = new SceneLineView(Canvas, View, Projection);
            List<Vector3> ListLineEnd = Playback.GetBoneLines(ModelName, ListBoneName);
            for (int L = 0; L < ListLineEnd.Count; L += 2)
            {
                BoneView.AddLine(ListLineEnd[L], ListLineEnd[L + 1]);
            }

            return BoneView;
        }

        private void DrawLines(SceneLineView DrawnView, Color LineColor, float LayerDepth)
        {
            List<Vector2> ListLinePoint = DrawnView.ListLinePoint;
            for (int P = 0; P < ListLinePoint.Count; P += 2)
            {
                DrawLine(ListLinePoint[P], ListLinePoint[P + 1], 4, Color.Black, LayerDepth + 0.001f);
                DrawLine(ListLinePoint[P], ListLinePoint[P + 1], 2, LineColor, LayerDepth);
            }
        }

        private void DrawLine(Vector2 Start, Vector2 End, float Thickness, Color LineColor, float LayerDepth)
        {
            Vector2 Path = End - Start;
            float Angle = Convert.ToSingle(Math.Atan2(Path.Y, Path.X));
            g.Draw(MarkerTexture, Start, null, LineColor, Angle, new Vector2(0, 0.5f), new Vector2(Path.Length(), Thickness), SpriteEffects.None, LayerDepth);
        }

        private void DrawMarker()
        {
            Rectangle Canvas = new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
            if (_MarkedObjectName.Length == 0 || (Playback.IsPlayingVideo && !_FreeView) || !Playback.GetObjectPlacement(_MarkedObjectName, out Vector3 Position, out Matrix HolderWorld)
                || !Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection) || Vector3.Transform(Position, View).Z > -0.01f)
            {
                return;
            }

            Vector3 Center = new Viewport(Canvas).Project(Position, Projection, View, Matrix.Identity);
            if (!Canvas.Contains(Center.X, Center.Y))
            {
                return;
            }

            int X = Convert.ToInt32(Center.X);
            int Y = Convert.ToInt32(Center.Y);
            g.Draw(MarkerTexture, new Rectangle(X - 10, Y - 2, 21, 5), null, Color.Black, 0, Vector2.Zero, SpriteEffects.None, 0.001f);
            g.Draw(MarkerTexture, new Rectangle(X - 2, Y - 10, 5, 21), null, Color.Black, 0, Vector2.Zero, SpriteEffects.None, 0.001f);
            g.Draw(MarkerTexture, new Rectangle(X - 9, Y - 1, 19, 3), null, Color.Gold, 0, Vector2.Zero, SpriteEffects.None, 0);
            g.Draw(MarkerTexture, new Rectangle(X - 1, Y - 9, 3, 19), null, Color.Gold, 0, Vector2.Zero, SpriteEffects.None, 0);
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                GameView.Dispose();
            }

            if (Disposing && PreviewBatch != null)
            {
                if (GamePicture != null)
                {
                    GamePicture.Dispose();
                }

                Playback.Dispose();
                PreviewBatch.Dispose();
                MarkerTexture.Dispose();
                PreviewContent.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
