using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The towns' effect sprites (EdEffectGroup, 128 at most): the smoke of the chimneys (EffectSmoke, a puff every 13 ticks on each) and the
    /// spray at the foot of Matataki's waterfall (EffectWaterSpray, a puff every 10 ticks on each of five places).
    /// </summary>
    public class DungeonTownPuffs
    {
        public const string SmokeSheetName = "smoke";
        public const string SpraySheetName = "shibuki";

        /// <summary>
        /// The only map with a spray, Matataki Village.
        /// </summary>
        public const int SprayMap = 2;
        public const int Capacity = 128;
        public const int SmokePeriod = 13;
        public const int SprayPeriod = 10;
        private const int SprayPlaces = 5;
        private const float SprayPlaceStep = 20f;
        private const int SourceSize = 0x40;
        private const float SpriteWidth = 10f;

        /// <summary>
        /// The game gives its sprites the same width and height in fields half the height of the screen, so they show twice as high as wide.
        /// </summary>
        private const float SpriteHeight = 20f;
        private const int SmokeLife = 0x78;
        private const float SmokeOpacity = 0.1f;
        private const float SmokeRise = 0.2f;
        private const float SmokeGrowth = 0.02f;
        private const float SmokeSway = 0.3f;
        private const float SmokeSwayTicks = 30f;
        private const float SmokeSwayExtraTicks = 20f;
        private const int SprayLife = 0x28;
        private const float SprayOpacity = 0.5f;
        private const float SprayFall = -0.03f;
        private const float SpraySpread = 0.2f;
        private const float SprayDrift = -0.5f;
        private const float SprayGrowTicks = 30f;
        private const float SprayStartScale = 0.2f;
        private static readonly Vector3 SprayPlace = new Vector3(800f, -20f, 1300f);
        private static readonly Vector3 SprayExtent = new Vector3(10f, 7f, 10f);

        private readonly List<DungeonTownPuff> ListPuff;
        private int StepCount;

        public DungeonTownPuffs()
        {
            ListPuff = new List<DungeonTownPuff>();
            StepCount = 0;
        }

        public int Count
        {
            get
            {
                return ListPuff.Count;
            }
        }

        /// <summary>
        /// EffectMacroStep and the group's Step: a tick more, and the puffs whose life is over go.
        /// </summary>
        public void Step()
        {
            ++StepCount;
            for (int P = ListPuff.Count - 1; P >= 0; --P)
            {
                ListPuff[P].Step();
                if (ListPuff[P].IsOver)
                {
                    ListPuff.RemoveAt(P);
                }
            }
        }

        /// <summary>
        /// EffectSmoke at a chimney: a puff every 13 ticks, half of them swaying as they rise, one of the picture's four quarters.
        /// </summary>
        public void StepSmoke(Vector3 Position, float Size, Random PuffRandom)
        {
            if (StepCount % SmokePeriod != 0 || ListPuff.Count >= Capacity)
            {
                return;
            }

            bool IsSwaying = PuffRandom.Next(2) != 0;
            Vector2 Sway = Vector2.Zero;
            Vector2 SwayRate = Vector2.Zero;
            if (IsSwaying)
            {
                Sway.X = SmokeSway * (float)PuffRandom.NextDouble();
                SwayRate.X = MathHelper.Pi / (SmokeSwayTicks + SmokeSwayExtraTicks * (float)PuffRandom.NextDouble());
                Sway.Y = SmokeSway * (float)PuffRandom.NextDouble();
                SwayRate.Y = MathHelper.Pi / (SmokeSwayTicks + SmokeSwayExtraTicks * (float)PuffRandom.NextDouble());
            }

            float Rise = SmokeRise + SmokeRise * (float)PuffRandom.NextDouble();
            int Quarter = PuffRandom.Next(4);
            Rectangle Source = new Rectangle(Quarter % 2 * SourceSize, Quarter / 2 * SourceSize, SourceSize, SourceSize);
            DungeonTownPuff NewPuff = new DungeonTownPuff(false, Source, Position, SmokeLife, SmokeOpacity);
            NewPuff.Velocity = new Vector3(0f, Rise, 0f);
            NewPuff.Sway = Sway;
            NewPuff.SwayRate = SwayRate;
            NewPuff.Scale = new Vector2(Size, Size);
            NewPuff.ScaleVelocity = new Vector2(SmokeGrowth, SmokeGrowth);
            ListPuff.Add(NewPuff);
        }

        /// <summary>
        /// The town loop's five sprays under Matataki's waterfall, each a tick after the one before.
        /// </summary>
        public void StepWaterfall(Random PuffRandom)
        {
            for (int P = 0; P < SprayPlaces; ++P)
            {
                StepSpray(SprayPlace + new Vector3(P * SprayPlaceStep, 0f, 0f), SprayExtent, P, PuffRandom);
            }
        }

        private void StepSpray(Vector3 Position, Vector3 Extent, int Phase, Random PuffRandom)
        {
            if ((StepCount + Phase) % SprayPeriod != 0 || ListPuff.Count >= Capacity)
            {
                return;
            }

            float SpreadX = SpraySpread * Extent.X;
            float SpreadZ = SpraySpread * Extent.Z;
            float Rise = 0.1f * Extent.Y * (1f + (float)PuffRandom.NextDouble());
            Vector2 Grown = new Vector2(Rise + 0.5f * (Extent.X + Extent.Z), Extent.Y + Rise);
            DungeonTownPuff NewPuff = new DungeonTownPuff(true, new Rectangle(0, 0, SourceSize, SourceSize), Position, SprayLife, SprayOpacity);

            // The game spreads Z by the X spread too.
            NewPuff.Velocity.X = SpreadX * (float)PuffRandom.NextDouble() - 0.5f * SpreadX;
            NewPuff.Velocity.Z = SpreadX * (float)PuffRandom.NextDouble() - 0.5f * SpreadZ + SprayDrift;
            NewPuff.Velocity.Y = 1f + 0.5f * (float)PuffRandom.NextDouble();
            NewPuff.Acceleration = new Vector3(0f, SprayFall, 0f);
            NewPuff.Scale = SprayStartScale * Grown;
            NewPuff.ScaleVelocity = Grown / SprayGrowTicks;
            ListPuff.Add(NewPuff);
        }

        /// <summary>
        /// The group's Draw: each puff facing the camera, writing no depth. A missing picture shows nothing.
        /// </summary>
        public void Draw(GraphicsDevice g, BillboardSprite Billboard, Matrix View, Matrix Projection, Texture2D SmokeSheet, Texture2D SpraySheet)
        {
            foreach (DungeonTownPuff ActivePuff in ListPuff)
            {
                Texture2D Sheet = SmokeSheet;
                if (ActivePuff.IsSpray)
                {
                    Sheet = SpraySheet;
                }

                if (Sheet != null)
                {
                    Billboard.DrawColored(g, View, Projection, ActivePuff.Position, ActivePuff.Scale.X * SpriteWidth, ActivePuff.Scale.Y * SpriteHeight, Sheet,
                        ActivePuff.Source, ActivePuff.GetColor());
                }
            }
        }
    }
}
