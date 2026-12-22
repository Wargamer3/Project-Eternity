using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The movie the title shows when it is left alone (RushInit and RushLoop, title/rushmovi.cpp): nine scenes of the game and the title picture,
    /// played by rmdat/rmdat.scr one tick a frame on the opening's own engine. Start leaves it, and any of the four buttons hides or shows PUSH START.
    /// </summary>
    public class AttractPlayer
    {
        private const float TickSeconds = 1f / 60f;
        private const int MaximumTicksPerUpdate = 4;
        private const float FullFade = 128f;
        private const float FirstFadeSpeed = 128f;
        private const float LeaveFadeSpeed = 8f;
        private const int LeaveTicks = 17;
        private const int LeaveMusicTicks = 32;
        private const int EndMusicTicks = 64;
        private const float ProjectionScale = 800f;
        private const float TrailAlpha = 35f;
        private const float TitleNearFocus = 1000f;
        private const float TitleFarFocus = 2000f;
        private const int BlurLevel = 2;
        private const float BlurAlpha = 32f;
        private const float FrameHeight = 448f;

        private const string StartPictureName = "start2";
        private const int StartAlphaStep = 2;
        private const int StartAlphaMask = 0x7F;
        private const int FullAlpha = 128;
        private static readonly Rectangle StartSource = new Rectangle(0, 0, 256, 32);
        private static readonly Rectangle StartTarget = new Rectangle(192, 360, 256, 32);

        private readonly OpeningStage Stage;
        private readonly OpeningScript Script;
        private readonly AttractSounds Sounds;
        private readonly AttractTitle TitlePicture;
        private readonly Texture2D StartSheet;

        private AttractScene ActiveScene;
        private AttractScene NextScene;
        private int NextSceneNumber;
        private float TickTimeLeft;
        private bool IsStartWaiting;
        private bool IsToggleWaiting;
        private bool IsLeaving;
        private int LeftTicks;
        private bool _IsDone;
        private bool IsStartShown;
        private int StartAlpha;
        private int DrawnStartAlpha;

        private OpeningScript.Fades Fade;
        private float FadeLevel;
        private float FadeSpeed;
        private bool IsFadeWhite;

        public AttractPlayer(GraphicsDevice g, ContentManager Content, BrightSkyInterface Interface, DungeonDefinition Definition, FMOD.SoundSystem SoundSystem,
            Random Randomizer, List<string> ListLoadError)
        {
            Script = new OpeningScript(File.ReadAllBytes(BrightSkyContent.DataPath + OpeningContent.AttractScriptPath));
            Stage = new OpeningStage(g, Content, Interface, Definition, Script, new OpeningSounds(SoundSystem), Randomizer, ListLoadError);
            Stage.Camera.ProjectionScale = ProjectionScale;
            Sounds = new AttractSounds(Stage, SoundSystem);
            TitlePicture = new AttractTitle(Stage);
            StartSheet = Stage.GetSheet(OpeningContent.AttractPicturePrefix, StartPictureName);
            ActiveScene = null;
            NextScene = null;
            NextSceneNumber = OpeningScript.NoScene;
            TickTimeLeft = 0f;
            IsStartWaiting = false;
            IsToggleWaiting = false;
            IsLeaving = false;
            LeftTicks = 0;
            _IsDone = false;
            IsStartShown = true;
            StartAlpha = 0;
            DrawnStartAlpha = 0;
            Fade = OpeningScript.Fades.OutToBlack;
            FadeLevel = FullFade;
            FadeSpeed = FirstFadeSpeed;
            IsFadeWhite = false;

            TitlePicture.LoadContent();
            StartScene(AttractScenery.CastleScene);
            Sounds.Start();
        }

        /// <summary>
        /// Whether the movie is over, played or left.
        /// </summary>
        public bool IsDone
        {
            get
            {
                return _IsDone;
            }
        }

        public OpeningStage SharedStage
        {
            get
            {
                return Stage;
            }
        }

        public AttractSounds SharedSounds
        {
            get
            {
                return Sounds;
            }
        }

        private bool IsTitle
        {
            get
            {
                return Script.SceneNumber == AttractScenery.TitleScene;
            }
        }

        /// <summary>
        /// The ticks the time that passed holds. The keys are those pressed since the last call.
        /// </summary>
        public void Update(GameTime gameTime, bool IsStart, bool IsToggle)
        {
            // A press between two ticks waits for the next one.
            IsStartWaiting |= IsStart;
            IsToggleWaiting |= IsToggle;
            Stage.LastGameTime = gameTime;
            TickTimeLeft += (float)gameTime.ElapsedGameTime.TotalSeconds;
            int Ticks = 0;
            while (TickTimeLeft >= TickSeconds && !_IsDone)
            {
                TickTimeLeft -= TickSeconds;
                if (Ticks < MaximumTicksPerUpdate)
                {
                    Step(IsStartWaiting, IsToggleWaiting);
                    IsStartWaiting = false;
                    IsToggleWaiting = false;
                }

                ++Ticks;
            }
        }

        /// <summary>
        /// RushLoop.
        /// </summary>
        public void Step(bool IsStart, bool IsToggle)
        {
            Script.Step();
            StepScenes();
            if (Script.Fade != OpeningScript.Fades.None)
            {
                StartFade(Script.Fade, Script.FadeSpeed);
                Script.Fade = OpeningScript.Fades.None;
            }

            // Nothing moves under a full cover.
            if (FadeLevel != FullFade)
            {
                StepPicture(IsToggle);
            }

            StepFade();
            if (Script.SoundFade != 0)
            {
                Sounds.FadeMusic(EndMusicTicks);
                Script.SoundFade = 0;
            }

            Sounds.Step(GetShownScene());
            StepEnd(IsStart);
            Stage.Sounds.Step();
        }

        /// <summary>
        /// The frame of the last tick. Batch is not begun, and is not when it returns.
        /// </summary>
        public void Draw(CustomSpriteBatch Batch)
        {
            GraphicsDevice g = Stage.Device;
            AttractScene ShownScene = GetShownScene();
            if (FadeLevel == FullFade || (ShownScene != null && !ShownScene.HasCamera))
            {
                Stage.Frame.Begin(g, Color.Black);
                Stage.Frame.End(g);
                return;
            }

            Matrix FrameToScreen = Matrix.CreateScale(1f, BrightSkyInterface.ScreenHeight / FrameHeight, 1f);
            if (ShownScene == null)
            {
                Stage.Frame.Begin(g, Color.Black);
                Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, FrameToScreen);
                TitlePicture.Draw(Batch);
                Batch.End();
                Stage.Frame.DrawDepthOfField(g, Stage.Projection, TitleNearFocus, TitleFarFocus, BlurLevel, BlurAlpha);
            }
            else
            {
                Stage.FireEffect.CreateFlame(g);
                Stage.View = Stage.Camera.View;
                Stage.Projection = Stage.Camera.GetProjection(g.Viewport.AspectRatio);
                Stage.Frame.Begin(g, ShownScene.BackgroundColor);
                Stage.PrepareDevice();
                ShownScene.Draw(Batch);
                if (DrawnStartAlpha > 0 && StartSheet != null)
                {
                    Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null,
                        FrameToScreen);
                    Batch.Draw(StartSheet, StartTarget, StartSource, BrightSkyInterface.GetColor(FullAlpha, FullAlpha, FullAlpha, DrawnStartAlpha));
                    Batch.End();
                }
            }

            Stage.Frame.DrawTrail(TrailAlpha);
            if (Fade != OpeningScript.Fades.None && FadeLevel > 0f)
            {
                Color CoverColor = Color.Black;
                if (IsFadeWhite)
                {
                    CoverColor = Color.White;
                }

                Stage.Frame.DrawFade(CoverColor, FadeLevel);
            }

            Stage.Frame.End(g);
        }

        public void Release()
        {
            Sounds.StopAll();
            Sounds.Release();
            if (ActiveScene != null)
            {
                ActiveScene.Release();
            }

            Stage.Release();
        }

        private AttractScene GetShownScene()
        {
            if (IsTitle)
            {
                return null;
            }

            return ActiveScene;
        }

        private void StepScenes()
        {
            if (Script.LoadedScene != OpeningScript.NoScene)
            {
                PrepareScene(Script.LoadedScene);
                RequestModels();
                Script.LoadedScene = OpeningScript.NoScene;
            }

            if (Script.StartedScene != OpeningScript.NoScene)
            {
                StartScene(Script.StartedScene);
                Script.StartedScene = OpeningScript.NoScene;
            }
        }

        private void PrepareScene(int SceneNumber)
        {
            if (SceneNumber == AttractScenery.TitleScene)
            {
                return;
            }

            if (NextScene != null && NextSceneNumber == SceneNumber)
            {
                return;
            }

            NextScene = AttractScene.Create(Stage, SceneNumber);
            NextSceneNumber = SceneNumber;
        }

        /// <summary>
        /// The next scene's models load in the background from then on. The first scene has none before it, and loads as it starts.
        /// </summary>
        private void RequestModels()
        {
            if (NextScene == null)
            {
                return;
            }

            List<string> ListPath = new List<string>();
            NextScene.AddModelPaths(NextSceneNumber, ListPath);
            foreach (string ModelPath in ListPath)
            {
                Stage.RequestModel(ModelPath);
            }
        }

        private void StartScene(int SceneNumber)
        {
            PrepareScene(SceneNumber);
            if (ActiveScene != null)
            {
                ActiveScene.Release();
                ActiveScene = null;
            }

            HashSet<string> SetKeptPath = new HashSet<string>();
            if (SceneNumber != AttractScenery.TitleScene)
            {
                List<string> ListPath = new List<string>();
                NextScene.AddModelPaths(SceneNumber, ListPath);
                SetKeptPath.UnionWith(ListPath);
                ActiveScene = NextScene;
                NextScene = null;
                NextSceneNumber = OpeningScript.NoScene;
            }

            Stage.ReleaseModels(SetKeptPath);
            if (ActiveScene != null)
            {
                ActiveScene.Enter(SceneNumber);
            }
        }

        /// <summary>
        /// MotionProcess, then what DrawProcess moves as it draws.
        /// </summary>
        private void StepPicture(bool IsToggle)
        {
            if (IsTitle)
            {
                TitlePicture.Step();
                return;
            }

            if (ActiveScene == null)
            {
                return;
            }

            ActiveScene.StepMotion();
            ActiveScene.StepPicture();
            AttractCastleScene Castle = ActiveScene as AttractCastleScene;
            if (Castle != null && Castle.Thunder != 0)
            {
                Sounds.Play(Castle.Thunder);
            }

            DrawnStartAlpha = 0;
            if (IsStartShown)
            {
                DrawnStartAlpha = StartAlpha;
                StartAlpha = (StartAlpha + StartAlphaStep) & StartAlphaMask;
            }

            if (IsToggle)
            {
                IsStartShown = !IsStartShown;
            }

            if (!IsStartShown)
            {
                StartAlpha = 0;
            }
        }

        /// <summary>
        /// Start covers the picture over 16 ticks and leaves on the one after; the end of the script leaves at once.
        /// </summary>
        private void StepEnd(bool IsStart)
        {
            if (IsStart && !IsLeaving)
            {
                IsLeaving = true;
                StartFade(OpeningScript.Fades.OutToBlack, LeaveFadeSpeed);
                Sounds.FadeMusic(LeaveMusicTicks);
            }

            if (IsLeaving)
            {
                ++LeftTicks;
            }

            if (Script.IsEnded || LeftTicks >= LeaveTicks)
            {
                _IsDone = true;
                Sounds.StopAll();
            }
        }

        private void StartFade(OpeningScript.Fades NewFade, float NewSpeed)
        {
            Fade = NewFade;
            FadeSpeed = NewSpeed;
            IsFadeWhite = NewFade == OpeningScript.Fades.InFromWhite || NewFade == OpeningScript.Fades.OutToWhite;
        }

        /// <summary>
        /// CDispFade: a cover that comes on or goes away from the level it has; on, it stays until another fade.
        /// </summary>
        private void StepFade()
        {
            switch (Fade)
            {
                case OpeningScript.Fades.OutToBlack:
                case OpeningScript.Fades.OutToWhite:
                    FadeLevel = Math.Min(FadeLevel + FadeSpeed, FullFade);
                    break;

                case OpeningScript.Fades.InFromBlack:
                case OpeningScript.Fades.InFromWhite:
                    FadeLevel = Math.Max(FadeLevel - FadeSpeed, 0f);
                    if (FadeLevel <= 0f)
                    {
                        Fade = OpeningScript.Fades.None;
                    }
                    break;
            }
        }
    }
}
