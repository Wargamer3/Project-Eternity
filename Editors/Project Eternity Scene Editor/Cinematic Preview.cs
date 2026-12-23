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
        private CinematicPlayback Playback;
        private Texture2D MarkerTexture;
        private string _MarkedObjectName;
        // The model files of the scene shown, kept from one loading to the next.
        private readonly ModelLibrary Library;
        // The gesture whose bones are shown over its model, or null, and the bone the mouse is on in a menu.
        private SceneGesture MarkedGesture;
        private string PointedBoneName;
        private bool _FreeView;
        // The answers the scene is shown through and the one whose timeline is open, kept for the next loading.
        private HashSet<SceneAnswer> SetShownAnswer;
        // The answers of other scenes the player is supposed to have given before.
        private List<string> ListStoryAnswer;
        private SceneAnswer OpenAnswer;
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

        public int Frame
        {
            get
            {
                return Playback.Frame;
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
                return Playback.WaitingForConfirm;
            }
        }

        // Whether the answers of the dialogue are shown.
        public bool ChoosingAnswer
        {
            get
            {
                return Playback.ChoosingAnswer;
            }
        }

        // The last answer chosen while the scene plays; null before the first one.
        public SceneAnswer ChosenAnswer
        {
            get
            {
                return Playback.ChosenAnswer;
            }
        }

        public bool Finished
        {
            get
            {
                return Playback.Finished;
            }
        }

        public string PendingSignal
        {
            get
            {
                return Playback.PendingSignal;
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
            SetShownAnswer = new HashSet<SceneAnswer>();
            ListStoryAnswer = new List<string>();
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
            PreviewContent = new ContentManager(Services, Path.GetFullPath("Content"));
            PreviewBatch = new SpriteBatch(GraphicsDevice);
            g = new CustomSpriteBatch(PreviewBatch);
            MarkerTexture = new Texture2D(GraphicsDevice, 1, 1);
            MarkerTexture.SetData(new Color[] { Color.White });
        }

        public void LoadScene(CinematicScene Scene, int Frame, string StoryPlayerName, string StoryPlayerModelPath, string StoryPlayerPortraitPath)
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

            Playback = new CinematicPlayback(Scene, GraphicsDevice, PreviewContent, StoryPlayerName, StoryPlayerModelFilePath, StoryPlayerPortraitPath, null, Library);
            ShowPlaybackAnswers();
            Library.ForgetUnusedFiles();
            ShowView();
            ScrubTo(Frame);
        }

        /// <summary>
        /// Shows the scene through these answers from the next scrub on, the open one in its whole length, as if those of other scenes had been given before.
        /// </summary>
        public void ShowAnswers(HashSet<SceneAnswer> SetShownAnswer, List<string> ListStoryAnswer, SceneAnswer OpenAnswer)
        {
            this.SetShownAnswer = SetShownAnswer;
            this.ListStoryAnswer = ListStoryAnswer;
            this.OpenAnswer = OpenAnswer;
            if (Playback != null)
            {
                ShowPlaybackAnswers();
            }
        }

        private void ShowPlaybackAnswers()
        {
            Playback.ListStoryAnswer.Clear();
            Playback.ListStoryAnswer.AddRange(ListStoryAnswer);
            Playback.ShowAnswers(SetShownAnswer, OpenAnswer);
        }

        /// <summary>
        /// The number of the answer shown at that point; -1 when there is none.
        /// </summary>
        public int GetAnswerAt(int X, int Y)
        {
            Rectangle Canvas = GetCanvas(ClientSize.Width, ClientSize.Height);
            return Playback.GetAnswerAt(Canvas, new Vector2(X, Y));
        }

        public SceneAnswer GetOfferedAnswer(int AnswerIndex)
        {
            return Playback.GetOfferedAnswer(AnswerIndex);
        }

        public void ChooseAnswer(int AnswerIndex)
        {
            Playback.ChooseAnswer(AnswerIndex);
            Invalidate();
        }

        /// <summary>
        /// Shows the keys and placements changed since the scene was loaded, once a frame is scrubbed to.
        /// </summary>
        public void ReloadPlacements()
        {
            Playback.ReloadPlacements();
        }

        /// <summary>
        /// The 16:9 part of the control the scene is drawn in.
        /// </summary>
        private Rectangle GetCanvas(int WindowWidth, int WindowHeight)
        {
            int Width = System.Math.Max(1, System.Math.Min(WindowWidth, WindowHeight * 16 / 9));
            int Height = System.Math.Max(1, System.Math.Min(WindowHeight, WindowWidth * 9 / 16));
            return new Rectangle((WindowWidth - Width) / 2, (WindowHeight - Height) / 2, Width, Height);
        }

        public string GetObjectAt(int X, int Y)
        {
            return Playback.GetObjectAt(GetCanvas(ClientSize.Width, ClientSize.Height), new Vector2(X, Y));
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

            Invalidate();
        }

        public Quaternion GetObjectRotation(string ObjectName)
        {
            return Playback.GetObjectRotation(ObjectName);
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
            Playback.ScrubTo(Frame);
            Invalidate();
        }

        public void ScrubToPage(SceneDialogue Dialogue, int PageIndex, int PageFrame)
        {
            Playback.ScrubToPage(Dialogue, PageIndex, PageFrame);
            Invalidate();
        }

        public void PlayFrom(int Frame)
        {
            StartSoundSystem();
            Playback.PlayFrom(Frame);
            Invalidate();
        }

        public void PlayFromPage(SceneDialogue Dialogue, int PageIndex, int PageFrame)
        {
            StartSoundSystem();
            Playback.PlayFromPage(Dialogue, PageIndex, PageFrame);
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
            Playback.CompleteSignal(Playback.PendingSignal);
        }

        public void Advance(double ElapsedSeconds, bool ConfirmPressed)
        {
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
            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            Playback.Draw(g, new Rectangle(0, 0, Canvas.Width, Canvas.Height));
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
        /// Draws bones over the marked gesture's model: a line for each one and a square where it starts.
        /// </summary>
        private void DrawBones(List<string> ListBoneName, Color BoneColor, float LayerDepth)
        {
            const int JointSize = 7;
            Rectangle Canvas = new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
            if (!Playback.GetCurrentCameraMatrices(Canvas, out Matrix View, out Matrix Projection))
            {
                return;
            }

            SceneLineView BoneView = new SceneLineView(Canvas, View, Projection);
            List<Vector3> ListLineEnd = Playback.GetBoneLines(MarkedGesture.ModelName, ListBoneName);
            for (int L = 0; L < ListLineEnd.Count; L += 2)
            {
                BoneView.AddLine(ListLineEnd[L], ListLineEnd[L + 1]);
            }

            DrawLines(BoneView, BoneColor, LayerDepth);
            for (int P = 1; P < BoneView.ListLinePoint.Count; P += 2)
            {
                Vector2 Joint = BoneView.ListLinePoint[P];
                DrawLine(Joint - new Vector2(JointSize / 2f, 0), Joint + new Vector2(JointSize / 2f, 0), JointSize, BoneColor, LayerDepth);
            }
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
            float Angle = System.Convert.ToSingle(System.Math.Atan2(Path.Y, Path.X));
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

            int X = System.Convert.ToInt32(Center.X);
            int Y = System.Convert.ToInt32(Center.Y);
            g.Draw(MarkerTexture, new Rectangle(X - 10, Y - 2, 21, 5), null, Color.Black, 0, Vector2.Zero, SpriteEffects.None, 0.001f);
            g.Draw(MarkerTexture, new Rectangle(X - 2, Y - 10, 5, 21), null, Color.Black, 0, Vector2.Zero, SpriteEffects.None, 0.001f);
            g.Draw(MarkerTexture, new Rectangle(X - 9, Y - 1, 19, 3), null, Color.Gold, 0, Vector2.Zero, SpriteEffects.None, 0);
            g.Draw(MarkerTexture, new Rectangle(X - 1, Y - 9, 3, 19), null, Color.Gold, 0, Vector2.Zero, SpriteEffects.None, 0);
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing && PreviewBatch != null)
            {
                Playback.Dispose();
                PreviewBatch.Dispose();
                MarkerTexture.Dispose();
                PreviewContent.Dispose();
            }

            base.Dispose(Disposing);
        }
    }
}
