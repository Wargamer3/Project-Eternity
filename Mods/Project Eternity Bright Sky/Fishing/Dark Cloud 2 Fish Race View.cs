using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a fish race draws over its pool: the fish, their splashes, the ripples of a camera under water, and the board of the places and times.
    /// </summary>
    public class DarkCloud2FishRaceView
    {
        /// <summary>
        /// The light around everything while the camera is under the water.
        /// </summary>
        public static readonly Vector3 WaterAmbient = new Vector3(16f, 16f, 128f);

        /// <summary>
        /// The bands of the picture under water, on the game's own screen, and how far their sides slide.
        /// </summary>
        private const int BandCount = 48;
        private const float BandSlide = 3f;
        private const float GameWidth = 640f;
        private const float RippleGain = 0.0004363323f;

        private static readonly Rectangle BoardPlace = new Rectangle(21, 19, 470, 84);
        private const int BarLeft = 41;
        private const int BarTop = 35;
        private const int BarWidth = 326;
        private const int BarHeight = 2;
        private const int LaneHeight = 10;
        private const int IconLeft = 31;
        private const int IconTop = 28;
        private static readonly Rectangle HeroIcon = new Rectangle(0x1EE, 0xC, 0x12, 0xC);
        private static readonly Rectangle RivalIcon = new Rectangle(0x1EE, 0, 0x12, 0xC);
        private static readonly Color AheadColor = Color.FromNonPremultiplied(148, 224, 255, 255);
        private static readonly Color DoneColor = Color.FromNonPremultiplied(168, 255, 255, 82);

        private const int BlankDigit = 10;
        private static readonly Rectangle TimeDigit = new Rectangle(0xC0, 0x54, 0x10, 0xE);
        private static readonly Rectangle LapDigit = new Rectangle(0xC0, 0x62, 0xC, 0xC);
        private static readonly Rectangle PlaceDigit = new Rectangle(0, 0x54, 0x18, 0x20);
        private const int BlankPlace = 7;
        private static readonly int[] ArrayTimeLeft = { 0x176, 0x189, 0x197, 0x1AB, 0x1B9 };
        private const int TimeTop = 0x2B;
        private static readonly int[] ArrayLapLeft = { 0x1A2, 0x1B0, 0x1BA, 0x1C9, 0x1D3 };
        private const int LapTop = 0x41;
        private const int LapShiftX = 2;
        private const int LapShiftY = 0x10;
        private const int PlaceLeft = 0x1CB;
        private const int PlaceTop = 0x1B;
        private const int LapNumberLeft = 0x178;
        private const int LapTotalLeft = 0x187;
        private const int LapNumberTop = 0x1C;
        private const float MinuteUnits = 3600f;
        private const float SecondUnits = 60f;

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly DarkCloud2FishModels Models;
        private readonly ActionEffectMesh EffectMesh;
        private readonly List<ActionEffect> ListNoEffect;
        private readonly Texture2D Sheet;
        private float RippleTurn;

        public DarkCloud2FishRaceView(GraphicsDevice Device, BrightSky2Interface Interface, DarkCloud2FishModels Models, ActionEffectMesh EffectMesh)
        {
            this.Device = Device;
            this.Interface = Interface;
            this.Models = Models;
            this.EffectMesh = EffectMesh;
            ListNoEffect = new List<ActionEffect>();
            Sheet = Models.LoadPicture(BrightSky2Content.InterfaceTextureFolder, DarkCloud2FishRaceContent.SheetPicture);
            RippleTurn = 0f;
        }

        public void Draw(GameTime gameTime, AlphaTestEffect ModelEffect, GridFloorCamera Camera, DungeonLighting Lighting, GridFloorLights Lights, DarkCloud2FishRace Race)
        {
            Vector3 Ambient = Lights.Map.Light.GetCharacterAmbient(Lights.GetAmbient());
            foreach (DarkCloud2RaceFish ActiveFish in Race.ListFish)
            {
                CharacterModel FishModel = Models.GetFishModel(ActiveFish.Entrant.Slot);
                if (FishModel == null)
                {
                    continue;
                }

                Matrix World = ActiveFish.GetWorld();
                ActiveFish.Pose(FishModel);
                Lights.LightCharacter(Lighting, World.Translation, true);
                FishModel.SetLighting(Lighting, Ambient, World);
                FishModel.Draw(Device, gameTime, ModelEffect, Camera.View, Camera.Projection, World, 1f);
            }

            Race.Splashes.HitPicture = Sheet;
            EffectMesh.Draw(Camera.View, Camera.Projection, ListNoEffect, Race.Splashes, null, Vector3.One, null);
        }

        /// <summary>
        /// DivSpriteScreen: under water the picture's bands grow and shrink sideways, a little more from one to the next.
        /// </summary>
        public void DrawRipples(CustomSpriteBatch g, Texture2D Picture, int ScreenWidth, int ScreenHeight)
        {
            float BandTurn = 0f;
            float Phase = 0f;
            for (int B = 0; B < BandCount; ++B)
            {
                BandTurn += RippleTurn;
                Phase += BandTurn;
                int Slide = (int)Math.Round(BandSlide * Math.Sin(Phase) * ScreenWidth / GameWidth);
                int Top = B * ScreenHeight / BandCount;
                int Height = (B + 1) * ScreenHeight / BandCount - Top;
                g.Draw(Picture, new Rectangle(0, Top, ScreenWidth, Height), new Rectangle(Slide, Top, ScreenWidth - 2 * Slide, Height), Color.White);
            }

            RippleTurn = MathHelper.WrapAngle(RippleTurn + RippleGain);
        }

        /// <summary>
        /// sgSysDrawGyoRace: how far each lane's fish is, then the player's place, lap and times.
        /// </summary>
        public void DrawInterface(CustomSpriteBatch g, DarkCloud2FishRace Race)
        {
            if (Sheet == null)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.DrawRect(g, Sheet, BoardPlace.X, BoardPlace.Y, BoardPlace.Width, BoardPlace.Height, 0, 0, Color.White);
            for (int F = 0; F < Race.ListFish.Count; ++F)
            {
                DrawLane(g, Race.ListFish[F], F == Race.Hero && !Race.IsFree);
            }

            bool IsStarted = Race.Mode != DarkCloud2FishRace.Modes.Ready && Race.Mode != DarkCloud2FishRace.Modes.GateOpen;
            DarkCloud2RaceFish HeroFish = Race.ListFish[Race.Hero];
            DrawTime(g, HeroFish.TotalTime, ArrayTimeLeft, 0, TimeTop, TimeDigit, IsStarted);
            for (int L = 0; L < DarkCloud2FishRace.LapCount; ++L)
            {
                DrawTime(g, HeroFish.ArrayLapTime[L], ArrayLapLeft, LapShiftX * L, LapTop + LapShiftY * L, LapDigit, IsStarted && L <= HeroFish.Lap);
            }

            int Place = BlankPlace;
            if (IsStarted)
            {
                Place = HeroFish.Place + 1;
            }

            DrawDigit(g, PlaceLeft, PlaceTop, PlaceDigit, Place);
            DrawDigit(g, LapNumberLeft, LapNumberTop, LapDigit, HeroFish.Lap + 1);
            DrawDigit(g, LapTotalLeft, LapNumberTop, LapDigit, DarkCloud2FishRace.LapCount);
            g.End();
        }

        private void DrawLane(CustomSpriteBatch g, DarkCloud2RaceFish LaneFish, bool IsHero)
        {
            int Done = (int)(BarWidth * Math.Min(1f, LaneFish.Step.Position / DarkCloud2RaceSimulation.GoalPosition));
            int Top = LaneHeight * LaneFish.Entrant.Lane;
            Interface.FillBox(g, BarLeft + Done, BarTop + Top, BarLeft + BarWidth, BarTop + Top + BarHeight, AheadColor);
            Interface.FillBox(g, BarLeft, BarTop + Top, BarLeft + Done, BarTop + Top + BarHeight, DoneColor);
            if (LaneFish.Step.State == DarkCloud2RaceStep.States.Goal)
            {
                return;
            }

            Rectangle Icon = RivalIcon;
            if (IsHero)
            {
                Icon = HeroIcon;
            }

            Interface.DrawRect(g, Sheet, IconLeft + Done, IconTop + Top, Icon.Width, Icon.Height, Icon.X, Icon.Y, Color.White);
        }

        private void DrawDigit(CustomSpriteBatch g, int X, int Y, Rectangle FirstDigit, int Digit)
        {
            Interface.DrawRect(g, Sheet, X, Y, FirstDigit.Width, FirstDigit.Height, FirstDigit.X + Digit * FirstDigit.Width, FirstDigit.Y, Color.White);
        }

        /// <summary>
        /// Minutes, seconds and hundredths, a digit at each place of ArrayLeft.
        /// </summary>
        private void DrawTime(CustomSpriteBatch g, float Time, int[] ArrayLeft, int ShiftX, int Y, Rectangle FirstDigit, bool IsKnown)
        {
            int Minutes = (int)(Time / MinuteUnits);
            float SecondTime = Time - MinuteUnits * Minutes;
            int Seconds = (int)(SecondTime / SecondUnits);
            int Hundredths = (int)(100f * (SecondTime - SecondUnits * Seconds) / SecondUnits);
            int[] ArrayDigit = { Minutes, Seconds / 10, Seconds % 10, Hundredths / 10, Hundredths % 10 };
            for (int D = 0; D < ArrayDigit.Length; ++D)
            {
                if (!IsKnown)
                {
                    ArrayDigit[D] = BlankDigit;
                }

                DrawDigit(g, ArrayLeft[D] + ShiftX, Y, FirstDigit, ArrayDigit[D]);
            }
        }

        public void Dispose()
        {
            if (Sheet != null)
            {
                Sheet.Dispose();
            }
        }
    }
}
