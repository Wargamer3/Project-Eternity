using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The item menu's effects (CMenuEffect): an item Spectrumized flashes, breaks into bouncing pieces, and sparks gather where its Synth Sphere
    /// comes; a sphere fused has sparks turning in to its weapon, whose colours change (FusionColor).
    /// </summary>
    public class SynthesisEffect
    {
        public enum Phases { None, Flash, Break, Gather, Swirl }

        private const int BreakCount = 112;
        private const int SwirlCount = 96;
        private const int PieceCount = 48;
        private const int PieceKinds = 16;
        private const int SparkEnd = 80;
        private const int SparkSize = 8;
        private const float FlashAngle = 0.07853982f;
        private const float FlashStrength = 168f;
        private const int FlashSize = 52;
        private const float PieceRadius = 10f;
        private const float PieceTurn = 0.05235988f;
        private const int BreakFrames = 90;
        private const int PieceWait = 26;
        private const int NearDistance = 9;
        private const float RingLimit = 30f;
        private const float RingShown = 29f;
        private const int GatheredCount = BreakCount * 14 / 15;
        private const int SwirlRadius = 100;
        private const int SwirlSize = 32;
        private const float FullStrength = 128f;
        private const float TintStart = 86f;
        private const float TintStep = 0.38f;
        private const float TintShift = 2.0943952f;
        private const float ShakeStart = 8f;
        private const float ShakeDecay = 0.88f;
        private const int ShakenShade = 200;
        private static readonly float[] ArrayTintTurn = { 0.0981747732f, 0.0897597894f, 0.08267349f };
        private static readonly Rectangle SparkSource = new Rectangle(0, 32, SparkSize, SparkSize);
        private static readonly Rectangle RingSource = new Rectangle(64, 0, 32, 32);

        /// <summary>
        /// star_color_table.
        /// </summary>
        private static readonly Vector3[] ArrayStarColor = { new Vector3(255f, 111f, 111f), new Vector3(34f, 230f, 23f), new Vector3(0f, 0f, 128f) };

        /// <summary>
        /// The three corners of the swirl's sparks in their sheet.
        /// </summary>
        private static readonly Point[] ArraySwirlCorner = { new Point(0, 0), new Point(32, 0), new Point(0, 32) };

        /// <summary>
        /// spectol_break_pos: the three corners of each piece in the icon, and spectol_break_angle: where its second and third are from its first.
        /// </summary>
        private static readonly int[] ArrayPieceCorner =
        {
            0, 0, 16, 0, 8, 8, 0, 0, 8, 8, 0, 16, 16, 0, 32, 0, 24, 8, 16, 0, 24, 8, 16, 16,
            16, 0, 32, 0, 24, 8, 16, 0, 24, 8, 16, 16, 32, 0, 32, 16, 24, 8, 16, 16, 24, 8, 32, 16,
            0, 16, 16, 16, 8, 24, 0, 16, 8, 24, 0, 32, 16, 16, 32, 16, 24, 24, 16, 16, 24, 24, 16, 32,
            16, 16, 32, 16, 24, 24, 16, 16, 24, 24, 16, 32, 32, 16, 32, 32, 24, 24, 16, 32, 24, 24, 32, 32,
        };

        private const int CornerValues = 6;
        private static readonly float[] ArrayFirstAngle = { 0f, -1.5708f, 0f, -1.5708f, 0f, -1.5708f, -2.35619f, 0.785398f };
        private static readonly float[] ArraySecondAngle = { -0.785398f, -0.785398f, -0.785398f, -0.785398f, -0.785398f, -0.785398f, -1.5708f, 0f };

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D SparkSheet;
        private readonly Texture2D SwirlSheet;
        private readonly BasicEffect PieceEffect;
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly Random EffectRandom;
        private readonly SynthesisParticle[] ArrayParticle;
        private readonly float[] ArrayTintAngle;
        private float TintReach;
        private float Shake;
        private int Frames;
        private float FlashAlpha;

        /// <summary>
        /// What is broken or fused: its icon.
        /// </summary>
        private Texture2D IconSheet;
        private Rectangle IconSource;

        public Phases Phase
        {
            get;
            private set;
        }

        /// <summary>
        /// The middle of what breaks, or the place of the weapon fused, and the middle of the cell the Synth Sphere comes to.
        /// </summary>
        public Vector2 Place;
        public Vector2 Goal;

        /// <summary>
        /// The Synth Sphere is there, under the ring.
        /// </summary>
        public bool IsSphereShown
        {
            get;
            private set;
        }

        public SynthesisEffect(GraphicsDevice Device, BrightSky2Interface Interface, Texture2D SparkSheet, Texture2D SwirlSheet)
        {
            this.Interface = Interface;
            this.SparkSheet = SparkSheet;
            this.SwirlSheet = SwirlSheet;
            PieceEffect = new BasicEffect(Device);
            PieceEffect.TextureEnabled = true;
            PieceEffect.VertexColorEnabled = true;
            ArrayVertex = new VertexPositionColorTexture[PieceCount * 3];
            EffectRandom = new Random();
            ArrayParticle = new SynthesisParticle[BreakCount];
            for (int P = 0; P < ArrayParticle.Length; ++P)
            {
                ArrayParticle[P] = new SynthesisParticle();
            }

            ArrayTintAngle = new float[ArrayTintTurn.Length];
            Phase = Phases.None;
        }

        private float GetRandom(float Range)
        {
            return (float)EffectRandom.NextDouble() * Range;
        }

        public void StartBreak(Texture2D NewIconSheet, Rectangle NewIconSource)
        {
            IconSheet = NewIconSheet;
            IconSource = NewIconSource;
            Phase = Phases.Flash;
            Frames = EffectRandom.Next(8) + 4;
            FlashAlpha = 0f;
            IsSphereShown = false;
        }

        public void StartSwirl(Texture2D NewIconSheet, Rectangle NewIconSource)
        {
            IconSheet = NewIconSheet;
            IconSource = NewIconSource;
            Phase = Phases.Swirl;
            Frames = 0;
            Shake = ShakeStart;
            TintReach = TintStart;
            for (int T = 0; T < ArrayTintAngle.Length; ++T)
            {
                ArrayTintAngle[T] = T * TintShift;
            }

            for (int P = 0; P < SwirlCount; ++P)
            {
                PresetSwirl(ArrayParticle[P]);
                ArrayParticle[P].Cycles = EffectRandom.Next(2) + 3;
            }
        }

        private void PresetSwirl(SynthesisParticle NewParticle)
        {
            NewParticle.Frame = EffectRandom.Next(EffectRandom.Next(30) + 120);
            NewParticle.Piece = EffectRandom.Next(ArraySwirlCorner.Length);
            NewParticle.Period = EffectRandom.Next(100) + 70;
            NewParticle.SwayX = EffectRandom.Next(20);
            NewParticle.SwayY = EffectRandom.Next(20);
            NewParticle.SwayPeriod = EffectRandom.Next(5) + 14;
            NewParticle.Pulse = EffectRandom.Next(4) + 4;
            NewParticle.Alpha = EffectRandom.Next(32) + FullStrength;
            NewParticle.AlphaStep = -EffectRandom.Next(5) - 1;
            NewParticle.Radius = SwirlRadius + EffectRandom.Next(44);
            NewParticle.RadiusStep = -(EffectRandom.Next(3) + 2);
        }

        private void PresetPiece(SynthesisParticle NewParticle, int Number)
        {
            int Kind = Number % PieceKinds;
            NewParticle.Frame = EffectRandom.Next(12);
            NewParticle.Piece = Kind;
            NewParticle.X = Place.X - 16f + ArrayPieceCorner[Kind * CornerValues];
            NewParticle.Y = Place.Y - 16f + ArrayPieceCorner[Kind * CornerValues + 1];
            NewParticle.FirstAngle = ArrayFirstAngle[Kind % ArrayFirstAngle.Length];
            NewParticle.SecondAngle = ArraySecondAngle[Kind % ArraySecondAngle.Length];
            NewParticle.Bounce = 4f * (0.98f + GetRandom(0.02f));
            float Speed = (1f + GetRandom(0.01f)) * GetRandom(3f) + GetRandom(0.005f);
            int Corner = Kind % 8;
            NewParticle.SpeedX = Speed;
            if (Corner < 4)
            {
                NewParticle.SpeedX = -Speed;
            }

            float Rate = 1f;
            if (Corner <= 1 || Corner >= 6)
            {
                Rate = 0.8f;
            }

            if (Kind < 8)
            {
                NewParticle.SpeedY = -(GetRandom(2.7f * Rate) * (1f + GetRandom(0.01f))) - 3f;
                NewParticle.FloorY = Place.Y - GetRandom(5f) - 6f;
            }
            else
            {
                NewParticle.SpeedY = -(GetRandom(4f * Rate) * (1f + GetRandom(0.01f))) - 1f;
                NewParticle.FloorY = Place.Y + GetRandom(13f) + 3f;
            }

            NewParticle.Gravity = 0f;
            NewParticle.Damping = 0.66f + GetRandom(0.032f);
            NewParticle.Alpha = 138f;
        }

        public void Step()
        {
            switch (Phase)
            {
                case Phases.Flash:
                    ++Frames;
                    FlashAlpha = FlashStrength * (float)Math.Sin(FlashAngle * Frames);
                    if (FlashAlpha <= 0f)
                    {
                        Phase = Phases.Break;
                        Frames = 0;
                        for (int P = 0; P < BreakCount; ++P)
                        {
                            PresetPiece(ArrayParticle[P], P);
                        }
                    }
                    break;

                case Phases.Break:
                    StepBreak();
                    break;

                case Phases.Gather:
                    StepGather();
                    break;

                case Phases.Swirl:
                    StepSwirl();
                    break;
            }
        }

        private void StepBreak()
        {
            int EndedCount = 0;
            for (int P = 0; P < BreakCount; ++P)
            {
                SynthesisParticle ActivePiece = ArrayParticle[P];
                ++ActivePiece.Frame;
                if (ActivePiece.Frame > PieceWait)
                {
                    ActivePiece.Alpha -= 2f;
                }

                if (ActivePiece.Alpha < 0f)
                {
                    ActivePiece.Alpha = 0f;
                    ++EndedCount;
                }

                if (ActivePiece.Y <= BrightSky2Interface.MenuHeight && ActivePiece.X <= BrightSky2Interface.ScreenWidth)
                {
                    MovePiece(ActivePiece);
                }
            }

            ++Frames;
            if (EndedCount >= PieceCount && Frames > BreakFrames)
            {
                Phase = Phases.Gather;
                Frames = 0;
                foreach (SynthesisParticle ActiveSpark in ArrayParticle)
                {
                    ActiveSpark.Frame = EffectRandom.Next(80);
                    ActiveSpark.Radius = EffectRandom.Next(8) + 2;
                    ActiveSpark.StarColor = EffectRandom.Next(ArrayStarColor.Length);
                }

                ArrayParticle[BreakCount - 1].Radius = 0f;
            }
        }

        private void MovePiece(SynthesisParticle ActivePiece)
        {
            int PieceFrame = (int)ActivePiece.Frame;
            ActivePiece.X += ActivePiece.SpeedX;
            ActivePiece.Y += ActivePiece.SpeedY;
            if (PieceFrame % 6 == 0)
            {
                ActivePiece.SpeedX *= ActivePiece.Damping;
                ActivePiece.SpeedY += ActivePiece.Gravity;
            }

            bool IsBouncing = ActivePiece.SpeedY > 2f && ActivePiece.FloorY < ActivePiece.Y;
            if (IsBouncing && ActivePiece.FloorY <= Place.Y)
            {
                ActivePiece.SpeedY = -(0.8f * ActivePiece.Bounce);
                ActivePiece.Gravity = -1f;
                ActivePiece.FloorY += 3.5f * (0.998f + GetRandom(0.004f));
                if (ActivePiece.Bounce > 2.9f)
                {
                    ActivePiece.Bounce -= 1.6f;
                }
            }
            else if (IsBouncing)
            {
                ActivePiece.SpeedY = -(0.9f * ActivePiece.Bounce);
                ActivePiece.Gravity = 2f;
                ActivePiece.FloorY += 3.6f * (0.998f + GetRandom(0.004f));
                if (ActivePiece.Bounce > 2.6f)
                {
                    ActivePiece.Bounce -= 1.1f;
                }
            }

            if (ActivePiece.FloorY < Place.Y && PieceFrame % 6 == 0)
            {
                ++ActivePiece.Gravity;
            }

            if (ActivePiece.FloorY >= Place.Y && PieceFrame % 12 == 0)
            {
                ++ActivePiece.Gravity;
            }

            if (PieceFrame % 12 == 0)
            {
                ++ActivePiece.Gravity;
            }
        }

        /// <summary>
        /// The sparks come from where the pieces fell and turn round the cell; the last one is the ring that grows until most are there.
        /// </summary>
        private void StepGather()
        {
            int NearCount = 0;
            for (int P = 0; P < BreakCount - 1; ++P)
            {
                SynthesisParticle ActiveSpark = ArrayParticle[P];
                ++ActiveSpark.Frame;
                ActiveSpark.X += (Goal.X - ActiveSpark.X) / 9f;
                ActiveSpark.Y += (Goal.Y - ActiveSpark.Y) / 9f;
                float Fade = 3f;
                if (Math.Abs((int)(ActiveSpark.X - Goal.X)) < NearDistance && Math.Abs((int)(ActiveSpark.Y - Goal.Y)) < NearDistance)
                {
                    ActiveSpark.X = Goal.X + ActiveSpark.Radius * (float)Math.Sin(FlashAngle * ActiveSpark.Frame);
                    ActiveSpark.Y = Goal.Y + ActiveSpark.Radius * (float)Math.Cos(FlashAngle * ActiveSpark.Frame);
                    Fade = -5f;
                    ++NearCount;
                }

                ActiveSpark.Alpha = MathHelper.Clamp(ActiveSpark.Alpha + Fade, 0f, FullStrength);
            }

            SynthesisParticle Ring = ArrayParticle[BreakCount - 1];
            ++Ring.Frame;
            if (NearCount < GatheredCount)
            {
                Ring.Radius = Math.Min(RingLimit, Ring.Radius + 2f);
            }
            else if ((int)Ring.Frame % 2 == 0)
            {
                IsSphereShown = true;
                Ring.Radius = Math.Max(0f, Ring.Radius - 1f);
            }

            if (Ring.Radius >= RingShown)
            {
                IsSphereShown = true;
            }

            Ring.Alpha = 7f * Ring.Radius;
            if (NearCount == BreakCount - 1 && Ring.Radius <= 0f)
            {
                Phase = Phases.None;
                IsSphereShown = true;
            }
        }

        private void StepSwirl()
        {
            ++Frames;
            if (Frames % 2 != 0)
            {
                Shake *= ShakeDecay;
            }

            TintReach = Math.Max(0f, TintReach - TintStep);
            for (int T = 0; T < ArrayTintAngle.Length; ++T)
            {
                ArrayTintAngle[T] = MathHelper.WrapAngle(ArrayTintAngle[T] + ArrayTintTurn[T]);
            }

            bool IsDone = true;
            for (int P = 0; P < SwirlCount; ++P)
            {
                SynthesisParticle ActiveSpark = ArrayParticle[P];
                ActiveSpark.Alpha = Math.Max(0f, ActiveSpark.Alpha + ActiveSpark.AlphaStep);
                if (ActiveSpark.Cycles > 0f)
                {
                    float Angle = MathHelper.Pi / ActiveSpark.Period * ActiveSpark.Frame;
                    float Sway = (float)Math.Sin(MathHelper.Pi * ActiveSpark.Frame / ActiveSpark.SwayPeriod);
                    ActiveSpark.X = Place.X + ActiveSpark.Radius * (float)Math.Cos(Angle) + (int)(ActiveSpark.SwayX * Sway);
                    ActiveSpark.Y = Place.Y + ActiveSpark.Radius * (float)Math.Sin(Angle) + (int)(ActiveSpark.SwayY * Sway);
                    ActiveSpark.Radius += ActiveSpark.RadiusStep;
                    ++ActiveSpark.Frame;
                    if (ActiveSpark.Cycles > 1f && ActiveSpark.Radius < 3f)
                    {
                        --ActiveSpark.Cycles;
                        PresetSwirl(ActiveSpark);
                    }
                    else if (ActiveSpark.Cycles == 1f && ActiveSpark.Radius < 2f)
                    {
                        ActiveSpark.Cycles = 0f;
                    }

                    IsDone = false;
                }

                if (ActiveSpark.Alpha > 0f)
                {
                    IsDone = false;
                }
            }

            if (IsDone)
            {
                Phase = Phases.None;
            }
        }

        /// <summary>
        /// FusionColor: the colours of the weapon fused, 1 for its own.
        /// </summary>
        public Vector3 GetTint()
        {
            return Vector3.One + new Vector3((float)Math.Sin(ArrayTintAngle[0]), (float)Math.Sin(ArrayTintAngle[1]), (float)Math.Sin(ArrayTintAngle[2]))
                * (TintReach / FullStrength);
        }

        /// <summary>
        /// A colour of the game added to what is under it.
        /// </summary>
        private static Color GetAdded(int Red, int Green, int Blue, float Alpha)
        {
            Color Added = BrightSkyInterface.GetColor(Red, Green, Blue, (int)Alpha);
            Added.A = 0;
            return Added;
        }

        private static Color GetStarColor(SynthesisParticle ActiveSpark, float Alpha)
        {
            Vector3 StarColor = ArrayStarColor[ActiveSpark.StarColor];
            return GetAdded((int)StarColor.X, (int)StarColor.Y, (int)StarColor.Z, Alpha);
        }

        private static Rectangle GetSquare(float X, float Y, float Size)
        {
            return new Rectangle((int)X, (int)Y, (int)Size, (int)Size);
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (Phase == Phases.None)
            {
                return;
            }

            if (Phase == Phases.Break)
            {
                DrawPieces(g.GraphicsDevice);
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            switch (Phase)
            {
                case Phases.Flash:
                    g.Draw(SparkSheet, new Rectangle((int)Place.X - 16, (int)Place.Y - 12, FlashSize, FlashSize), SparkSource, GetAdded(128, 128, 128, FlashAlpha));
                    break;

                case Phases.Break:
                    for (int P = PieceCount; P < SparkEnd; ++P)
                    {
                        DrawSpark(g, ArrayParticle[P], GetAdded(128, 128, 128, ArrayParticle[P].Alpha));
                    }
                    break;

                case Phases.Gather:
                    for (int P = 0; P < BreakCount - 1; ++P)
                    {
                        DrawSpark(g, ArrayParticle[P], GetStarColor(ArrayParticle[P], ArrayParticle[P].Alpha));
                    }

                    SynthesisParticle Ring = ArrayParticle[BreakCount - 1];
                    g.Draw(SparkSheet, GetSquare(Goal.X - Ring.Radius, Goal.Y - Ring.Radius, 2f * Ring.Radius), RingSource,
                        GetStarColor(ArrayParticle[BreakCount - 2], Ring.Alpha));
                    break;

                case Phases.Swirl:
                    DrawSwirl(g);
                    break;
            }

            g.End();
        }

        private void DrawSpark(CustomSpriteBatch g, SynthesisParticle ActiveSpark, Color SparkColor)
        {
            g.Draw(SparkSheet, GetSquare(ActiveSpark.X, ActiveSpark.Y, SparkSize), SparkSource, SparkColor);
        }

        private void DrawSwirl(CustomSpriteBatch g)
        {
            for (int P = 0; P < SwirlCount; ++P)
            {
                SynthesisParticle ActiveSpark = ArrayParticle[P];
                float Size = SwirlSize + ActiveSpark.Pulse * (float)Math.Sin(MathHelper.Pi / 8f * ActiveSpark.Frame);
                Point Corner = ArraySwirlCorner[ActiveSpark.Piece];
                g.Draw(SwirlSheet, GetSquare(ActiveSpark.X, ActiveSpark.Y, Size), new Rectangle(Corner.X, Corner.Y, SwirlSize, SwirlSize),
                    GetAdded(128, 128, 128, ActiveSpark.Alpha));
            }

            if (IconSheet != null)
            {
                int X = (int)(Place.X + Shake * Math.Sin(GetRandom(MathHelper.TwoPi)));
                int Y = (int)(Place.Y + Shake * Math.Sin(GetRandom(MathHelper.TwoPi)));
                g.Draw(IconSheet, new Rectangle(X, Y, BrightSky2Interface.ItemIconWidth, BrightSky2Interface.ItemIconHeight), IconSource,
                    GetAdded(ShakenShade, ShakenShade, ShakenShade, FullStrength / 3f));
            }
        }

        private void DrawPieces(GraphicsDevice Device)
        {
            int V = 0;
            for (int P = 0; P < PieceCount; ++P)
            {
                SynthesisParticle ActivePiece = ArrayParticle[P];
                Color PieceColor = BrightSkyInterface.GetAlpha((int)Math.Min(FullStrength, ActivePiece.Alpha));
                float Turn = PieceTurn * ActivePiece.Frame;
                Vector2 First = GetCorner(ActivePiece, ActivePiece.FirstAngle + Turn);
                Vector2 Second = GetCorner(ActivePiece, ActivePiece.SecondAngle + Turn);
                ArrayVertex[V] = new VertexPositionColorTexture(new Vector3(ActivePiece.X, ActivePiece.Y, 0f), PieceColor, GetTexel(ActivePiece.Piece, 0));
                ArrayVertex[V + 1] = new VertexPositionColorTexture(new Vector3(First, 0f), PieceColor, GetTexel(ActivePiece.Piece, 1));
                ArrayVertex[V + 2] = new VertexPositionColorTexture(new Vector3(Second, 0f), PieceColor, GetTexel(ActivePiece.Piece, 2));
                V += 3;
            }

            Viewport View = Device.Viewport;
            PieceEffect.World = BrightSky2Interface.GetMenuMatrix(View);
            PieceEffect.View = Matrix.Identity;
            PieceEffect.Projection = Matrix.CreateOrthographicOffCenter(0f, View.Width, View.Height, 0f, 0f, 1f);
            PieceEffect.Texture = IconSheet;
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearClamp;
            PieceEffect.CurrentTechnique.Passes[0].Apply();
            Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, PieceCount);
        }

        private static Vector2 GetCorner(SynthesisParticle ActivePiece, float Angle)
        {
            return new Vector2(ActivePiece.X + PieceRadius * (float)Math.Cos(Angle), ActivePiece.Y + PieceRadius * (float)Math.Sin(Angle));
        }

        private Vector2 GetTexel(int Piece, int Corner)
        {
            int Index = Piece * CornerValues + Corner * 2;
            return new Vector2((IconSource.X + ArrayPieceCorner[Index]) / (float)IconSheet.Width, (IconSource.Y + ArrayPieceCorner[Index + 1]) / (float)IconSheet.Height);
        }
    }
}
