using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What an item used on a weapon shows in the items' menu (CMenuItemInfo::SetItemEffect): the repair powder over its icon and in the lens, and
    /// the words and the sparks of a level gained.
    /// </summary>
    public class ItemUseEffects
    {
        /// <summary>
        /// The KEY line of the powder of the lens (menu/eff/repair_powder.chr), its size at the start and what it grows by.
        /// </summary>
        private const int RepairFirstFrame = 2;
        private const int RepairLastFrame = 20;
        private const float RepairSpeed = 0.25f;
        private const float RepairScale = 0.4f;
        private const float RepairGrowth = 0.6f;
        private const float RepairAngleStep = MathHelper.Pi / 72f;
        private const float RepairHiddenScale = 0.46f;

        /// <summary>
        /// CLevelUpEffect: the words of each character, which rise and fade.
        /// </summary>
        private const int WordsFrames = 30;
        private const int WordsFadeStart = 20;
        private const int WordsFadeStep = 12;
        private const int WordsShift = 16;
        private const int WordsX = 0xB8;
        private const int WordsY = 0xE4;
        private const int WordsWidth = 0x48;
        private const int WordsHeight = 0xE;

        /// <summary>
        /// The sparks around the weapon of the lens, each born again a few times.
        /// </summary>
        private const int SparkCount = 32;
        private const float SparkReach = 14f;
        private const float SparkSize = 1.5f;
        private const int FullAlpha = 0x80;

        private static readonly Rectangle LightCell = new Rectangle(64, 0, 32, 32);
        private static readonly Rectangle GrainCell = new Rectangle(0, 32, 8, 8);
        private static readonly Color[] ArraySparkColor = { GetLightColor(79, 125, 75, FullAlpha), GetLightColor(125, 90, 100, FullAlpha) };

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D LightSheet;
        private readonly Texture2D WordsSheet;
        private readonly CharacterModel RepairModel;
        private readonly MonsterMotion RepairMotion;
        private readonly Random EffectRandom;
        private readonly List<RepairPowder> ListPowder;
        private readonly Vector3[] ArraySpark;
        private readonly Vector3[] ArraySparkSpeed;
        private readonly int[] ArraySparkTime;
        private readonly int[] ArraySparkBirth;
        private Color SparkColor;
        private int RepairFrames;
        private bool IsRepairShown;
        private Vector2 WordsPlace;
        private int WordsOwner;
        private int WordsTime;

        public ItemUseEffects(BrightSky2Interface Interface, Texture2D LightSheet, Texture2D WordsSheet, CharacterModel RepairModel)
        {
            this.Interface = Interface;
            this.LightSheet = LightSheet;
            this.WordsSheet = WordsSheet;
            this.RepairModel = RepairModel;
            RepairMotion = new MonsterMotion(RepairFirstFrame, RepairLastFrame, RepairSpeed);
            EffectRandom = new Random();
            ListPowder = new List<RepairPowder>();
            ArraySpark = new Vector3[SparkCount];
            ArraySparkSpeed = new Vector3[SparkCount];
            ArraySparkTime = new int[SparkCount];
            ArraySparkBirth = new int[SparkCount];
            Clear();
        }

        /// <summary>
        /// A light on the PS2's scale, 0x80 being full, for the additive blend.
        /// </summary>
        private static Color GetLightColor(int Red, int Green, int Blue, int Alpha)
        {
            return new Color(Math.Min(255, Red * 2), Math.Min(255, Green * 2), Math.Min(255, Blue * 2), MathHelper.Clamp(Alpha * 2, 0, 255));
        }

        public void Clear()
        {
            ListPowder.Clear();
            IsRepairShown = false;
            RepairFrames = 0;
            WordsPlace = Vector2.Zero;
            WordsOwner = 0;
            WordsTime = WordsFrames;
            SparkColor = Color.White;
            Array.Clear(ArraySparkBirth, 0, SparkCount);
        }

        /// <summary>
        /// The weapon whose icon is at Place is repaired; IsInLens when it is also the one read.
        /// </summary>
        public void StartRepair(Vector2 Place, bool IsInLens)
        {
            ListPowder.Add(new RepairPowder(Place, EffectRandom));
            if (IsInLens)
            {
                IsRepairShown = true;
                RepairFrames = 0;
            }
        }

        /// <summary>
        /// The weapon of a character whose icon is at Place gains a level.
        /// </summary>
        public void StartLevelUp(Vector2 Place, int OwnerNumber, bool IsInLens)
        {
            WordsPlace = Place - new Vector2(WordsShift, 0f);
            WordsOwner = Math.Min(OwnerNumber, ArraySparkColor.Length - 1);
            WordsTime = 0;
            if (!IsInLens)
            {
                return;
            }

            SparkColor = ArraySparkColor[WordsOwner];
            for (int S = 0; S < SparkCount; ++S)
            {
                PlaceSpark(S, 0.5f);
                ArraySparkTime[S] = EffectRandom.Next(21);
                ArraySparkBirth[S] = EffectRandom.Next(3) + 2;
            }
        }

        private float GetRandom(float Range)
        {
            return (float)EffectRandom.NextDouble() * Range;
        }

        private void PlaceSpark(int Spark, float RiseSpeed)
        {
            float HalfReach = SparkReach / 2f;
            ArraySpark[Spark] = ItemMenuStage.WeaponPosition + new Vector3(GetRandom(SparkReach) - HalfReach, GetRandom(3f) - 3f, GetRandom(SparkReach) - HalfReach);
            ArraySparkSpeed[Spark] = new Vector3(GetRandom(0.3f) - 0.15f, GetRandom(RiseSpeed), GetRandom(0.3f) - 0.15f);
        }

        public void Step()
        {
            for (int P = ListPowder.Count - 1; P >= 0; --P)
            {
                ListPowder[P].Step();
                if (!ListPowder[P].IsFalling)
                {
                    ListPowder.RemoveAt(P);
                }
            }

            if (WordsTime < WordsFrames)
            {
                ++WordsTime;
            }

            for (int S = 0; S < SparkCount; ++S)
            {
                if (ArraySparkBirth[S] <= 0)
                {
                    continue;
                }

                ArraySpark[S] += ArraySparkSpeed[S];
                --ArraySparkTime[S];
                if (ArraySparkTime[S] < 0)
                {
                    PlaceSpark(S, 0.4f);
                    ArraySparkTime[S] = EffectRandom.Next(6) + 16;
                    --ArraySparkBirth[S];
                }
            }

            if (!IsRepairShown)
            {
                return;
            }

            ++RepairFrames;
            if (RepairFirstFrame + RepairFrames * RepairSpeed >= RepairLastFrame)
            {
                IsRepairShown = false;
            }
        }

        /// <summary>
        /// The powder and the sparks around the weapon of the lens.
        /// </summary>
        public void DrawLens(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect, ItemMenuStage Stage)
        {
            float Angle = RepairAngleStep * RepairFrames;
            float Scale = RepairScale + RepairGrowth * (float)Math.Sin(Angle);
            if (IsRepairShown && RepairModel != null && (Scale >= RepairHiddenScale || Angle <= MathHelper.PiOver2))
            {
                RepairModel.Pose(0, RepairMotion.GetSeconds(RepairFirstFrame + RepairFrames * RepairSpeed), false);
                Stage.DrawEffect(g.GraphicsDevice, gameTime, ModelEffect, RepairModel, Scale);
            }

            if (LightSheet == null)
            {
                return;
            }

            Matrix View = ItemMenuStage.GetRestView();
            Matrix Projection = ItemMenuStage.GetProjection();
            Interface.BeginMenu(g, true, Rectangle.Empty);
            for (int S = 0; S < SparkCount; ++S)
            {
                if (ArraySparkBirth[S] <= 0)
                {
                    continue;
                }

                Vector2 Corner = GetMenuPlace(ArraySpark[S] + new Vector3(-SparkSize / 2f, SparkSize / 2f, 0f), View, Projection);
                Vector2 Size = GetMenuPlace(ArraySpark[S] + new Vector3(SparkSize / 2f, -SparkSize / 2f, 0f), View, Projection) - Corner;
                Interface.DrawStretch(g, LightSheet, (int)Corner.X, (int)Corner.Y, (int)Size.X, (int)Size.Y, LightCell.X, LightCell.Y, LightCell.Width, LightCell.Height,
                    SparkColor);
            }

            g.End();
        }

        private static Vector2 GetMenuPlace(Vector3 Position, Matrix View, Matrix Projection)
        {
            Vector3 Screen = BrightSky2Interface.ProjectToScreen(Position, View, Projection);
            return new Vector2(Screen.X, Screen.Y * BrightSky2Interface.MenuHeight / BrightSky2Interface.ScreenHeight);
        }

        /// <summary>
        /// The powder over the icons and the words, over the menu's panels.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (ListPowder.Count > 0 && LightSheet != null)
            {
                Interface.BeginMenu(g, true, Rectangle.Empty);
                foreach (RepairPowder ActivePowder in ListPowder)
                {
                    Interface.DrawStretch(g, LightSheet, (int)ActivePowder.Place.X, (int)ActivePowder.Place.Y, 0x28, 0x2C, LightCell.X, LightCell.Y, LightCell.Width,
                        LightCell.Height, GetLightColor(0xC4, 0xC4, 0x80, ActivePowder.LightAlpha));
                    for (int G = 0; G < RepairPowder.GrainCount; ++G)
                    {
                        if (ActivePowder.ArrayGrainAlpha[G] > 0f)
                        {
                            Interface.DrawStretch(g, LightSheet, (int)ActivePowder.ArrayGrain[G].X, (int)ActivePowder.ArrayGrain[G].Y, GrainCell.Width, GrainCell.Height,
                                GrainCell.X, GrainCell.Y, GrainCell.Width, GrainCell.Height, GetLightColor(0xA4, 0xA4, 0x6E, (int)ActivePowder.ArrayGrainAlpha[G]));
                        }
                    }
                }

                g.End();
            }

            if (WordsTime < WordsFrames && WordsSheet != null)
            {
                int Alpha = FullAlpha;
                if (WordsTime > WordsFadeStart)
                {
                    Alpha -= (WordsTime - WordsFadeStart) * WordsFadeStep;
                }

                Interface.BeginMenu(g, false, Rectangle.Empty);
                Interface.DrawStretch(g, WordsSheet, (int)WordsPlace.X, (int)(WordsPlace.Y - 0.5f * WordsTime), WordsWidth, WordsHeight, WordsX,
                    WordsY + WordsOwner * WordsHeight, WordsWidth, WordsHeight, BrightSkyInterface.GetAlpha(Alpha));
                g.End();
            }
        }
    }
}
