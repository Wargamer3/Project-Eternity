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
    /// The game's opening, its map 400 (game/title/opening.cpp): a small engine of its own that plays opdat/opening.scr one tick a frame, with
    /// the camera's packs, the balloons, the fades and the settings' own code. Start pauses it, and Cross skips the rest from there.
    /// </summary>
    public class OpeningPlayer
    {
        private const float TickSeconds = 1f / 60f;
        private const int MaximumTicksPerUpdate = 4;
        private const int SkipTicks = 128;
        private const float FullFade = 128f;
        private const float SkipFadeSpeed = 1f;
        private const float FirstFadeSpeed = 128f;
        private const int PauseShade = 64;
        private const int PauseLeft = 256;
        private const int PauseTop = 160;
        private const int PauseSize = 128;
        private const string PausePictureName = "pause_e";

        /// <summary>
        /// The script's scenes, by the setting that plays them.
        /// </summary>
        private const int LastSquareScene = 0;
        private const int LastVillageScene = 2;
        private const int LastNightScene = 7;
        private const int DemonScene = 5;

        private readonly OpeningStage Stage;
        private readonly OpeningScript Script;
        private readonly OpeningMessage Message;

        /// <summary>
        /// Made at the start, under the cover: its pictures would hold the scene before it.
        /// </summary>
        private readonly OpeningFairyScene FairyScene;

        private OpeningScene ActiveScene;
        private OpeningScene NextScene;
        private int NextSetting;
        private int ActiveSetting;
        private float TickTimeLeft;
        private bool IsConfirmWaiting;
        private bool IsCancelWaiting;
        private bool IsStartWaiting;
        private bool _IsPaused;
        private bool IsResuming;
        private bool IsSkipping;
        private int SkippedTicks;
        private bool _IsDone;
        private bool IsKeyWaitStarted;

        private OpeningScript.Fades Fade;
        private float FadeLevel;
        private float FadeSpeed;
        private bool IsFadeWhite;

        public OpeningPlayer(GraphicsDevice g, ContentManager Content, BrightSkyInterface Interface, DungeonDefinition Definition, FMOD.SoundSystem SoundSystem,
            string[] ArrayCharacterName, Random Randomizer, List<string> ListLoadError)
        {
            Script = new OpeningScript(File.ReadAllBytes(BrightSkyContent.DataPath + OpeningContent.ScriptPath));
            Stage = new OpeningStage(g, Content, Interface, Definition, Script, new OpeningSounds(SoundSystem), Randomizer, ListLoadError);
            Message = new OpeningMessage(File.ReadAllBytes(BrightSkyContent.DataPath + OpeningContent.MessagePath), ArrayCharacterName, Randomizer);
            Message.LoadContent(g);
            ActiveScene = null;
            NextScene = null;
            ActiveSetting = OpeningScript.NoScene;
            NextSetting = OpeningScript.NoScene;
            TickTimeLeft = 0f;
            IsConfirmWaiting = false;
            IsCancelWaiting = false;
            IsStartWaiting = false;
            _IsPaused = false;
            IsResuming = false;
            IsSkipping = false;
            SkippedTicks = 0;
            _IsDone = false;
            IsKeyWaitStarted = false;
            Fade = OpeningScript.Fades.OutToBlack;
            FadeLevel = FullFade;
            FadeSpeed = FirstFadeSpeed;
            IsFadeWhite = false;

            FairyScene = new OpeningFairyScene(Stage);
            PrepareScene(0);
            StartScene(0);
            // What the first scene only shows later.
            RequestModels(0);
            for (int P = 0; P < OpeningCamera.PackCount; ++P)
            {
                Stage.RequestCameraPack(OpeningCamera.GetPackPath(P));
            }
        }

        /// <summary>
        /// Whether the opening is over, played or skipped.
        /// </summary>
        public bool IsDone
        {
            get
            {
                return _IsDone;
            }
        }

        public bool IsPaused
        {
            get
            {
                return _IsPaused;
            }
        }

        public OpeningStage SharedStage
        {
            get
            {
                return Stage;
            }
        }

        /// <summary>
        /// The ticks the time that passed holds. The keys are those pressed since the last call.
        /// </summary>
        public void Update(GameTime gameTime, bool IsConfirm, bool IsCancel, bool IsStart)
        {
            // A press between two ticks waits for the next one.
            IsConfirmWaiting |= IsConfirm;
            IsCancelWaiting |= IsCancel;
            IsStartWaiting |= IsStart;
            Stage.LastGameTime = gameTime;
            TickTimeLeft += (float)gameTime.ElapsedGameTime.TotalSeconds;
            int Ticks = 0;
            while (TickTimeLeft >= TickSeconds && !_IsDone)
            {
                TickTimeLeft -= TickSeconds;
                if (Ticks < MaximumTicksPerUpdate)
                {
                    Step(IsConfirmWaiting, IsCancelWaiting, IsStartWaiting);
                    IsConfirmWaiting = false;
                    IsCancelWaiting = false;
                    IsStartWaiting = false;
                }

                ++Ticks;
            }
        }

        /// <summary>
        /// OpeningLoop.
        /// </summary>
        public void Step(bool IsConfirm, bool IsCancel, bool IsStart)
        {
            StepPause(IsConfirm, IsCancel, IsStart);
            if (!_IsPaused)
            {
                Script.Step();
                StepKeyWait(IsConfirm || IsCancel);
                StepScenes();
            }

            StepMotion();
            StepSounds();
            if (!_IsPaused && ActiveScene != null)
            {
                ActiveScene.StepPicture();
            }

            Message.Step(Script, _IsPaused);
            StepFade();
            if (IsSkipping)
            {
                ++SkippedTicks;
                if (SkippedTicks >= SkipTicks)
                {
                    _IsDone = true;
                }
            }

            if (Script.IsEnded)
            {
                _IsDone = true;
            }

            Stage.Sounds.Step();
        }

        /// <summary>
        /// The frame of the last tick. Batch is not begun, and is not when it returns.
        /// </summary>
        public void Draw(CustomSpriteBatch Batch)
        {
            GraphicsDevice g = Stage.Device;
            if (ActiveScene == null || Stage.Camera.PackIndex < 0)
            {
                g.Clear(Color.Black);
                return;
            }

            Message.Render(g, Stage.Interface);
            Stage.FireEffect.CreateFlame(g);
            Stage.View = Stage.Camera.View;
            Stage.Projection = Stage.Camera.GetProjection(g.Viewport.AspectRatio);
            Stage.Frame.Begin(g, ActiveScene.BackgroundColor);
            Stage.PrepareDevice();
            ActiveScene.Draw(Batch);

            Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            Message.Draw(Batch, Stage.Interface);
            if (_IsPaused)
            {
                DrawPause(Batch);
            }

            Batch.End();
            Stage.Frame.DrawTrail(ActiveScene.TrailAlpha);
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
            Stage.Release();
        }

        private static int GetSetting(int SceneNumber)
        {
            if (SceneNumber <= LastSquareScene)
            {
                return 0;
            }

            if (SceneNumber <= LastVillageScene)
            {
                return 1;
            }

            if (SceneNumber <= LastNightScene)
            {
                return 2;
            }

            return 3;
        }

        private OpeningScene CreateScene(int Setting)
        {
            switch (Setting)
            {
                case 0:
                    return new OpeningSquareScene(Stage);

                case 1:
                    return new OpeningVillageScene(Stage);

                case 2:
                    return new OpeningNightScene(Stage);
            }

            return FairyScene;
        }

        private void PrepareScene(int SceneNumber)
        {
            int Setting = GetSetting(SceneNumber);
            if (Setting != ActiveSetting && (NextScene == null || NextSetting != Setting))
            {
                NextScene = CreateScene(Setting);
                NextSetting = Setting;
            }
        }

        /// <summary>
        /// A prepared scene's models load in the background from then on. The first scene has none before it: what it starts with loads as it starts,
        /// which also loads the shaders.
        /// </summary>
        private void RequestModels(int SceneNumber)
        {
            OpeningScene PreparedScene = ActiveScene;
            if (GetSetting(SceneNumber) != ActiveSetting)
            {
                PreparedScene = NextScene;
            }

            if (PreparedScene == null)
            {
                return;
            }

            List<string> ListPath = new List<string>();
            PreparedScene.AddModelPaths(SceneNumber, ListPath);
            foreach (string ModelPath in ListPath)
            {
                Stage.RequestModel(ModelPath);
            }
        }

        private void StartScene(int SceneNumber)
        {
            int Setting = GetSetting(SceneNumber);
            if (Setting != ActiveSetting)
            {
                if (NextScene == null || NextSetting != Setting)
                {
                    PrepareScene(SceneNumber);
                }

                Stage.ReleasePlates();
                ActiveScene = NextScene;
                ActiveSetting = Setting;
                NextScene = null;
                NextSetting = OpeningScript.NoScene;
            }

            if (ActiveScene == null)
            {
                return;
            }

            if (SceneNumber == LastSquareScene + 1 || SceneNumber == LastVillageScene + 1 || SceneNumber == DemonScene || SceneNumber > LastNightScene)
            {
                Stage.Sounds.StopSounds();
                Stage.Sounds.StopMusic();
            }

            List<string> ListPath = new List<string>();
            ActiveScene.AddModelPaths(SceneNumber, ListPath);
            HashSet<string> SetKeptPath = new HashSet<string>(ListPath);
            Stage.ReleaseModels(SetKeptPath);
            ActiveScene.Enter(SceneNumber);
        }

        /// <summary>
        /// PauseProcess: not while a fade covers anything. Circle goes on at the next tick, and Cross leaves the opening.
        /// </summary>
        private void StepPause(bool IsConfirm, bool IsCancel, bool IsStart)
        {
            if (FadeLevel != 0f)
            {
                return;
            }

            if (IsResuming)
            {
                IsResuming = false;
                _IsPaused = false;
                return;
            }

            if (IsSkipping)
            {
                return;
            }

            if (!_IsPaused)
            {
                if (IsStart)
                {
                    Stage.Sounds.Pause(Script.SceneNumber != 0);
                    _IsPaused = true;
                }
            }
            else if (IsCancel)
            {
                IsResuming = true;
                Stage.Sounds.Resume();
            }
            else if (IsConfirm)
            {
                IsSkipping = true;
                StartFade(OpeningScript.Fades.OutToBlack, SkipFadeSpeed);
            }
        }

        private void StepKeyWait(bool IsKeyPressed)
        {
            bool IsWaiting = Script.KeyWait != OpeningScript.NoKeyWait;
            if (IsWaiting && IsKeyWaitStarted && IsKeyPressed)
            {
                Message.Confirm(Script);
            }

            IsKeyWaitStarted = IsWaiting;
        }

        private void StepScenes()
        {
            if (Script.LoadedScene != OpeningScript.NoScene)
            {
                PrepareScene(Script.LoadedScene);
                RequestModels(Script.LoadedScene);
                Script.LoadedScene = OpeningScript.NoScene;
            }

            if (Script.StartedScene != OpeningScript.NoScene)
            {
                StartScene(Script.StartedScene);
                Script.StartedScene = OpeningScript.NoScene;
            }
        }

        private void StepMotion()
        {
            if (Script.Fade != OpeningScript.Fades.None)
            {
                StartFade(Script.Fade, Script.FadeSpeed);
                Script.Fade = OpeningScript.Fades.None;
            }

            if (Script.IsCameraRequested)
            {
                Script.IsCameraRequested = false;
                int PackIndex = Stage.Camera.PackIndex + 1;
                Stage.Camera.Play(PackIndex, Stage.GetCameraPack(OpeningCamera.GetPackPath(PackIndex)), Script.CameraNumber, Script.CameraStart, Script.CameraEnd,
                    Script.CameraStep);
            }

            Stage.Camera.Step(_IsPaused || Script.KeyWait == OpeningScript.HeldCameraKeyWait);
            if (!_IsPaused && ActiveScene != null)
            {
                ActiveScene.StepMotion();
            }
        }

        private void StepSounds()
        {
            OpeningSounds.Ports Port = OpeningSounds.Ports.Effect;
            if (Script.SoundKind == OpeningScript.SoundKinds.Special)
            {
                Port = OpeningSounds.Ports.Special;
            }

            if (Script.IsSoundStopRequested)
            {
                Script.IsSoundStopRequested = false;
                Stage.Sounds.Stop(Port, Script.SoundProgram, Script.SoundKey);
            }
            else if (Script.IsSoundRequested)
            {
                Script.IsSoundRequested = false;
                if (Script.SoundKind != OpeningScript.SoundKinds.All)
                {
                    Stage.Sounds.Play(Port, Script.SoundProgram, Script.SoundKey, 1f);
                }
            }

            if (Script.SoundFade != 0)
            {
                if (Script.SoundKind == OpeningScript.SoundKinds.All)
                {
                    Stage.Sounds.FadeAll(Script.SoundFade);
                }

                Script.SoundFade = 0;
            }

            if (ActiveScene != null)
            {
                ActiveScene.StepSounds();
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

        private void DrawPause(CustomSpriteBatch Batch)
        {
            Stage.Interface.FillBox(Batch, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, PauseShade));
            Texture2D PauseSheet = Stage.GetSheet(OpeningContent.SquarePicturePrefix, PausePictureName);
            if (PauseSheet != null)
            {
                Rectangle Target = new Rectangle(PauseLeft, OpeningMessage.ToScreenY(PauseTop), PauseSize, OpeningMessage.ToScreenY(PauseSize));
                Stage.Interface.DrawStretchedSprite(Batch, PauseSheet, Target, 0, 0, PauseSize, PauseSize, Color.White);
            }
        }
    }
}
