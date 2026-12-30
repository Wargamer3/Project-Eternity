using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Phillips spectrum on the CPU when the wind changes. The inverse FFT runs
    // on the GPU. A matching CPU FFT supplies physics without GPU readback stalls.
    static class OceanField
    {
        const int N = 64;
        const float G = 9.81f * PracticeMath.UnitsPerMeter;
        const float TwoPi = (float)(Math.PI * 2.0);
        // The most turns a wave takes over its tile along x or z. The rest of the spectrum is empty.
        const int MostTurns = N / 4;
        // The slope the two finer cascades have for each unit of the sea's height, whatever the wind.
        const float RippleSlopePerHeight = 0.06f;

        public static readonly Vector3 Sizes;
        public static Texture2D Far;
        public static Texture2D Mid;
        public static Texture2D Near;

        static readonly float[] Tile;
        static readonly float[] Weight;
        static readonly float[] Chop;
        static readonly float[] GaussR;
        static readonly float[] GaussI;
        static readonly float[] H0R;
        static readonly float[] H0I;
        static readonly float[][] Height;
        static readonly Vector4[] SpectrumPixels;
        static readonly float[][] MoveX;
        static readonly float[][] MoveZ;
        // The waves of each cascade.
        static readonly List<SeaWave>[] ArrayListWave;
        static readonly float[] Unused;
        static readonly float[] TwiddleR;
        static readonly float[] TwiddleI;
        static readonly int[] Reverse;
        public static double CpuMilliseconds { get; private set; }
        static readonly VertexPosition[] Quad;
        static VertexBuffer QuadVertices;

        static bool Seeded;
        static bool Ready;
        static bool Shaped;
        static bool Pending;
        static bool CpuFieldsDirty;
        static bool SpectrumDirty;
        static bool FftFailed;
        static float SimTime = float.NaN;
        static float HeldRms;
        static float HeldWindSpeed;
        static float HeldLambda = 0.4f;
        static Vector2 ShapedWind;
        static Effect FftEffect;
        static Texture2D[] Spectrum;
        static RenderTarget2D[] Ping;
        static RenderTarget2D[] Pong;
        static RenderTarget2D[] Shown;
        static RenderTarget2D Sum8;
        static RenderTarget2D Sum1;

        static OceanField()
        {
            Sizes = new Vector3(1024f, 256f, 48f);
            Tile = new float[]
            {
                1024f,
                256f,
                48f
            };
            Weight = new float[]
            {
                0.90f,
                0.45f,
                0.10f
            };
            Chop = new float[]
            {
                1f,
                0.65f,
                0.25f
            };
            GaussR = new float[3 * N * N];
            GaussI = new float[3 * N * N];
            H0R = new float[3 * N * N];
            H0I = new float[3 * N * N];
            Height = new float[][]
            {
                new float[N * N],
                new float[N * N],
                new float[N * N]
            };
            SpectrumPixels = new Vector4[N * N];
            MoveX = new float[][]
            {
                new float[N * N],
                new float[N * N],
                new float[N * N]
            };
            MoveZ = new float[][]
            {
                new float[N * N],
                new float[N * N],
                new float[N * N]
            };
            ArrayListWave = new List<SeaWave>[]
            {
                new List<SeaWave>(),
                new List<SeaWave>(),
                new List<SeaWave>()
            };
            Unused = new float[N * N];
            TwiddleR = new float[N / 2];
            TwiddleI = new float[N / 2];
            Reverse = new int[N];
            Quad = new VertexPosition[]
            {
                new VertexPosition(new Vector3(-1f, 1f, 0f)),
                new VertexPosition(new Vector3(1f, 1f, 0f)),
                new VertexPosition(new Vector3(-1f, -1f, 0f)),
                new VertexPosition(new Vector3(1f, -1f, 0f)),
            };
        }


        // How tall the wind's waves stand before the depth limits them. With this spread, the usual wave rises to about half of what the depth allows.
        public static float GetWaveSpread()
        {
            return HeldRms * 1.5f;
        }

        // The heights between which a crest breaks into foam. Whitecaps start near 4 m/s of wind and cover more of the sea as it blows harder.
        public static Vector2 GetCrestFoam()
        {
            float Start = Math.Max(0.2f, 3.35f - HeldWindSpeed * 0.158f);
            return new Vector2(HeldRms * Start, HeldRms * (Start + 0.6f));
        }

        // The share of the sea's finer waves a lake takes: a gentle ripple that grows a little with the wind.
        public static float GetLakeRippleShare()
        {
            float RippleSlope = 0.04f + Math.Min(HeldWindSpeed, 10f) * 0.008f;
            return RippleSlope / (RippleSlopePerHeight * HeldRms);
        }

        // The share of a wave that stands where the depth limits it to Limit: tall waves round off as they near it instead of being cut flat.
        static float GetWaveShare(float Wave, float Limit)
        {
            float Spread = GetWaveSpread();
            return Limit / MathF.Sqrt(Limit * Limit + Spread * Spread + Wave * Wave);
        }

        // The height of the wave at a world point over the sea's level, where the depth limits waves to Limit. RestPlace is where the water there
        // lies without waves, which move it sideways too.
        public static float GetWave(float WorldX, float WorldZ, float Limit, out Vector2 RestPlace)
        {
            RestPlace = new Vector2(WorldX, WorldZ);
            if (!Ready)
            {
                return 0f;
            }

            if (CpuFieldsDirty)
            {
                long Start = Stopwatch.GetTimestamp();
                BuildCpuFields();
                CpuMilliseconds = (Stopwatch.GetTimestamp() - Start) * 1000d / Stopwatch.Frequency;
                CpuFieldsDirty = false;
            }

            float X = WorldX, Z = WorldZ;
            // The renderer moves vertices horizontally as well as vertically.
            // Invert that displacement to sample the surface under a world point.
            for (int I = 0; I < 5; I++)
            {
                float Share = GetWaveShare(Read(Height, X, Z), Limit);
                float Dx = Read(MoveX, X, Z) * Share, Dz = Read(MoveZ, X, Z) * Share;
                X = WorldX - Dx;
                Z = WorldZ - Dz;
            }

            RestPlace = new Vector2(X, Z);
            float Wave = Read(Height, X, Z);
            return Wave * GetWaveShare(Wave, Limit);
        }

        public static void Advance(Vector2 Wind, float Time)
        {
            if (FftFailed)
            {
                return;
            }
        
            // The waves move with every image, as the camera and what floats on them do.
            if (Time == SimTime)
            {
                return;
            }
        
        
            SimTime = Time;
            if (!Seeded)
            {
                Seed();
            }
        
        
            float Span = Wind.Length();
            if (Span < 0.2f)
            {
                Span = 0.2f;
            }
        
        
            Vector2 Dir;
            if (Wind.LengthSquared() > 0.04f)
            {
                Dir = Wind / Wind.Length();
            }
            else
            {
                Dir = new Vector2(1f, 0.2f);
            }
            Dir.Normalize();
            float Speed = (3.2f + Span * 1.7f) * PracticeMath.UnitsPerMeter;
            float Length = Speed * Speed / G;
            float Sea = 0.45f + Span * Span * 0.1f;
            HeldRms = Sea * 0.25f * PracticeMath.UnitsPerMeter;
            HeldLambda = Math.Min(1.05f, 0.25f + Span * 0.08f);
            HeldWindSpeed = Span;
            if (!Shaped || Math.Abs(Wind.X - ShapedWind.X) > 0.15f || Math.Abs(Wind.Y - ShapedWind.Y) > 0.15f)
            {
                for (int C = 0; C < 3; C++)
                {
                    Shape(C, Dir, Length);
                }
        
        
                ShapedWind = Wind;
                Shaped = true;
                SpectrumDirty = true;
            }
        
        
            CpuFieldsDirty = true;
            CpuMilliseconds = 0d;
            Pending = true;
        }

        public static void Upload(GraphicsDevice Device)
        {
            if (Device == null || !Pending || !EnsureGpu(Device))
            {
                return;
            }

            RenderTargetBinding[] ArrayWas = Device.GetRenderTargets();
            Viewport Pane = Device.Viewport;
            try
            {
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.None;
                Device.RasterizerState = RasterizerState.CullNone;
                if (SpectrumDirty)
                {
                    PushSpectrum();
                }

                FftEffect.Parameters["Time"].SetValue(SimTime);
                RunCascade(Device, 0, Shown[0]);
                RunCascade(Device, 1, Shown[1]);
                RunCascade(Device, 2, Shown[2]);
                Far = Shown[0];
                Mid = Shown[1];
                Near = Shown[2];
            }
            catch (Exception Ex)
            {
                FftFailed = true;
                Ready = false;
                PictureOptions.RenderDiagnostic = "Ocean waves failed: " + Ex.Message;
                Trace.TraceError("Life Sim ocean FFT: " + Ex);
                return;
            }
            finally
            {
                if (ArrayWas == null || ArrayWas.Length == 0)
                {
                    Device.SetRenderTarget(null);
                }
                else
                {
                    Device.SetRenderTargets(ArrayWas);
                }
                Device.Viewport = Pane;
            }

            Pending = false;
            Ready = true;
        }

        public static void Warm(GraphicsDevice Device)
        {
            EnsureGpu(Device);
        }

        static bool EnsureGpu(GraphicsDevice Device)
        {
            if (FftFailed)
            {
                return false;
            }

            if (FftEffect != null && Shown != null && !Shown[0].IsDisposed)
            {
                return true;
            }

            try
            {
                string PathName = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "OceanFft.mgfx");
                if (!System.IO.File.Exists(PathName))
                {
                    FftFailed = true;
                    return false;
                }

                FftEffect = new Effect(Device, System.IO.File.ReadAllBytes(PathName));
                Spectrum = new Texture2D[3];
                Ping = new RenderTarget2D[3];
                Pong = new RenderTarget2D[3];
                Shown = new RenderTarget2D[3];
                for (int S = 0; S < 3; S++)
                {
                    Spectrum[S] = new Texture2D(Device, N, N, false, SurfaceFormat.Vector4);
                    Ping[S] = Target(Device, N);
                    Pong[S] = Target(Device, N);
                    Shown[S] = Target(Device, N, true);
                }

                QuadVertices = new VertexBuffer(Device, VertexPosition.VertexDeclaration, Quad.Length, BufferUsage.WriteOnly);
                QuadVertices.SetData(Quad);
                Sum8 = Target(Device, 8);
                Sum1 = Target(Device, 1);
                SpectrumDirty = true;
                if (FftEffect.Techniques["Evolve"] == null)
                {
                    FftFailed = true;
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                FftFailed = true;
                return false;
            }
        }

        static RenderTarget2D Target(GraphicsDevice Device, int Size, bool Mips = false)
        {
            return new RenderTarget2D(Device, Size, Size, Mips, SurfaceFormat.Vector4, DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
        }

        static void PushSpectrum()
        {
            for (int S = 0; S < 3; S++)
            {
                int Base = S * N * N;
                for (int I = 0; I < N * N; I++)
                {
                    SpectrumPixels[I] = new Vector4(H0R[Base + I], H0I[Base + I], 0f, 0f);
                }

                Spectrum[S].SetData(SpectrumPixels);
            }

            SpectrumDirty = false;
        }

        static void RunCascade(GraphicsDevice Device, int Cascade, RenderTarget2D Dest)
        {
            FftEffect.Parameters["Tile"].SetValue(Tile[Cascade]);
            FftEffect.Parameters["Spec"].SetValue(Spectrum[Cascade]);
            FftEffect.Parameters["TargetRms"].SetValue(HeldRms * Weight[Cascade]);
            FftEffect.Parameters["Fold"].SetValue(HeldLambda * Chop[Cascade]);

            Device.SetRenderTargets(Ping[0], Ping[1], Ping[2]);
            DrawTechnique(Device, "Evolve");

            Device.SetRenderTargets(Pong[0], Pong[1], Pong[2]);
            BindPing();
            DrawTechnique(Device, "BitH");
            SwapPing();

            for (int L = 2; L <= N; L <<= 1)
            {
                Device.SetRenderTargets(Pong[0], Pong[1], Pong[2]);
                BindPing();
                FftEffect.Parameters["Len"].SetValue((float)L);
                float HorizontalNormalization;

                if (L == N)
                {
                    HorizontalNormalization = 1f / N;
                }
                else
                {
                    HorizontalNormalization = 1f;
                }

                FftEffect.Parameters["Inv"].SetValue(HorizontalNormalization);
                DrawTechnique(Device, "ButterH");
                SwapPing();
            }

            Device.SetRenderTargets(Pong[0], Pong[1], Pong[2]);
            BindPing();
            DrawTechnique(Device, "BitV");
            SwapPing();

            for (int L = 2; L <= N; L <<= 1)
            {
                Device.SetRenderTargets(Pong[0], Pong[1], Pong[2]);
                BindPing();
                FftEffect.Parameters["Len"].SetValue((float)L);
                float VerticalNormalization;

                if (L == N)
                {
                    VerticalNormalization = 1f / N;
                }
                else
                {
                    VerticalNormalization = 1f;
                }

                FftEffect.Parameters["Inv"].SetValue(VerticalNormalization);
                DrawTechnique(Device, "ButterV");
                SwapPing();
            }

            Device.SetRenderTarget(Sum8);
            FftEffect.Parameters["Src0"].SetValue(Ping[0]);
            DrawTechnique(Device, "Reduce8");

            Device.SetRenderTarget(Sum1);
            FftEffect.Parameters["Src0"].SetValue(Sum8);
            DrawTechnique(Device, "Reduce1");

            Device.SetRenderTarget(Dest);
            BindPing();
            FftEffect.Parameters["ScaleMap"].SetValue(Sum1);
            DrawTechnique(Device, "Finish");
        }

        static void BindPing()
        {
            FftEffect.Parameters["Src0"].SetValue(Ping[0]);
            FftEffect.Parameters["Src1"].SetValue(Ping[1]);
            FftEffect.Parameters["Src2"].SetValue(Ping[2]);
        }

        static void SwapPing()
        {
            RenderTarget2D[] ArrayHeld = Ping;
            Ping = Pong;
            Pong = ArrayHeld;
        }

        static void DrawTechnique(GraphicsDevice Device, string Name)
        {
            FftEffect.CurrentTechnique = FftEffect.Techniques[Name];
            FftEffect.CurrentTechnique.Passes[0].Apply();
            Device.SetVertexBuffer(QuadVertices);
            Device.DrawPrimitives(PrimitiveType.TriangleStrip, 0, 2);
        }

        static void BuildCpuFields()
        {
            for (int C = 0; C < 3; C++)
            {
                float Energy = 0f;
                foreach (SeaWave ActiveWave in ArrayListWave[C])
                {
                    ActiveWave.MoveTo(SimTime);
                    Energy += ActiveWave.Real * ActiveWave.Real + ActiveWave.Imaginary * ActiveWave.Imaginary;
                }

                float Scale = 0f;
                if (Energy > 0f)
                {
                    Scale = HeldRms * Weight[C] / MathF.Sqrt(Energy);
                }

                // A transform gives two fields, one in each part: the heights with the moves along x, then the moves along z alone.
                float Fold = HeldLambda * Chop[C];
                Array.Clear(Height[C], 0, N * N);
                Array.Clear(MoveX[C], 0, N * N);
                Array.Clear(MoveZ[C], 0, N * N);
                Array.Clear(Unused, 0, N * N);
                foreach (SeaWave ActiveWave in ArrayListWave[C])
                {
                    int Place = ActiveWave.TransformPlace;
                    float Real = ActiveWave.Real * Scale;
                    float Imaginary = ActiveWave.Imaginary * Scale;
                    float HeightAndMoveX = 1f + ActiveWave.Along.X * Fold;
                    float MoveZShare = ActiveWave.Along.Y * Fold;
                    Height[C][Place] = Real * HeightAndMoveX;
                    MoveX[C][Place] = Imaginary * HeightAndMoveX;
                    MoveZ[C][Place] = Imaginary * MoveZShare;
                    Unused[Place] = -Real * MoveZShare;
                }

                Inverse(Height[C], MoveX[C]);
                Inverse(MoveZ[C], Unused);
            }
        }

        // The inverse transform of waves that stand at their TransformPlace, whose order spares the usual shuffle.
        static void Inverse(float[] Real, float[] Imaginary)
        {
            for (int Z = 0; Z < N; Z++)
            {
                if (Z <= MostTurns || Z >= N - MostTurns)
                {
                    InverseRow(Real, Imaginary, Reverse[Z] * N);
                }
            }

            // The columns, all together: each step mixes whole rows.
            for (int L = 2; L <= N; L <<= 1)
            {
                int Half = L / 2;
                for (int M = 0; M < Half; M++)
                {
                    float TurnReal = TwiddleR[M * (N / L)];
                    float TurnImaginary = TwiddleI[M * (N / L)];
                    for (int Z = M; Z < N; Z += L)
                    {
                        Mix(Real, Imaginary, Z * N, Z * N + N, 1, Half * N, TurnReal, TurnImaginary);
                    }
                }
            }
        }

        static void InverseRow(float[] Real, float[] Imaginary, int Start)
        {
            for (int L = 2; L <= N; L <<= 1)
            {
                int Half = L / 2;
                for (int M = 0; M < Half; M++)
                {
                    float TurnReal = TwiddleR[M * (N / L)];
                    float TurnImaginary = TwiddleI[M * (N / L)];
                    Mix(Real, Imaginary, Start + M, Start + N, L, Half, TurnReal, TurnImaginary);
                }
            }
        }

        // Mixes each cell from First to End, Step apart, with the one Gap after it, which the angle of Turn rotates first.
        static void Mix(float[] Real, float[] Imaginary, int First, int End, int Step, int Gap, float TurnReal, float TurnImaginary)
        {
            for (int C = First; C < End; C += Step)
            {
                int Partner = C + Gap;
                float PartnerReal = Real[Partner] * TurnReal - Imaginary[Partner] * TurnImaginary;
                float PartnerImaginary = Real[Partner] * TurnImaginary + Imaginary[Partner] * TurnReal;
                float CellReal = Real[C];
                float CellImaginary = Imaginary[C];
                Real[C] = CellReal + PartnerReal;
                Imaginary[C] = CellImaginary + PartnerImaginary;
                Real[Partner] = CellReal - PartnerReal;
                Imaginary[Partner] = CellImaginary - PartnerImaginary;
            }
        }

        static float Read(float[][] Fields, float WorldX, float WorldZ)
        {
            return Sample(Fields[0], WorldX, WorldZ, Tile[0]) + Sample(Fields[1], WorldX, WorldZ, Tile[1]) + Sample(Fields[2], WorldX, WorldZ, Tile[2]);
        }

        static void Seed()
        {
            for (int T = 0; T < N / 2; T++)
            {
                TwiddleR[T] = (float)Math.Cos(TwoPi * T / N);
                TwiddleI[T] = (float)Math.Sin(TwoPi * T / N);
            }
        
            for (int R = 0; R < N; R++)
            {
                int Reversed = 0;
                for (int B = 0; B < 6; B++)
                {
                    Reversed = (Reversed << 1) | ((R >> B) & 1);
                }
        
                Reverse[R] = Reversed;
            }
        
            for (int C = 0; C < 3; C++)
            {
                AddWaves(C);
            }

            Random Roll = new Random(17391);
            for (int I = 0; I < GaussR.Length; I++)
            {
                double U = 1.0 - Roll.NextDouble();
                double V = Roll.NextDouble();
                double Mag = Math.Sqrt(-2.0 * Math.Log(U));
                double Ang = Math.PI * 2.0 * V;
                GaussR[I] = (float)(Mag * Math.Cos(Ang));
                GaussI[I] = (float)(Mag * Math.Sin(Ang));
            }
        
        
            Seeded = true;
        }

        // Finds the waves of a cascade: those its grid can draw, and that repeat at least twice over its tile.
        static void AddWaves(int Cascade)
        {
            for (int Z = 0; Z < N; Z++)
            {
                int TurnsZ = Z;
                if (Z > N / 2)
                {
                    TurnsZ = Z - N;
                }

                for (int X = 0; X < N; X++)
                {
                    int TurnsX = X;
                    if (X > N / 2)
                    {
                        TurnsX = X - N;
                    }

                    float Turns = MathF.Sqrt(TurnsX * TurnsX + TurnsZ * TurnsZ);
                    if (Turns < 2f || Turns > MostTurns)
                    {
                        continue;
                    }

                    int OppositePlace = ((N - Z) & (N - 1)) * N + ((N - X) & (N - 1));
                    float WaveNumber = Turns * TwoPi / Tile[Cascade];
                    ArrayListWave[Cascade].Add(new SeaWave(Z * N + X, OppositePlace, Reverse[Z] * N + Reverse[X], new Vector2(TurnsX / Turns, TurnsZ / Turns), WaveNumber, MathF.Sqrt(G * WaveNumber)));
                }
            }
        }

        static void Shape(int Cascade, Vector2 Dir, float Length)
        {
            int Base = Cascade * N * N;
            float Cut = 0.35f;
            float Cut2 = Cut * Cut;
            float L2 = Length * Length;
            foreach (SeaWave ActiveWave in ArrayListWave[Cascade])
            {
                float K2 = ActiveWave.WaveNumber * ActiveWave.WaveNumber;
                float Align = Vector2.Dot(ActiveWave.Along, Dir);
                float Spread = 0.25f + 0.75f * Align * Align;
                if (Align < 0f)
                {
                    Spread *= 0.07f;
                }

                float Phillips = MathF.Exp(-1f / (K2 * L2)) / (K2 * K2) * Spread * MathF.Exp(-K2 * Cut2);
                float Amp = MathF.Sqrt(Phillips * 0.5f);
                H0R[Base + ActiveWave.Place] = GaussR[Base + ActiveWave.Place] * Amp;
                H0I[Base + ActiveWave.Place] = GaussI[Base + ActiveWave.Place] * Amp;
            }

            foreach (SeaWave ActiveWave in ArrayListWave[Cascade])
            {
                Vector2 Start = new Vector2(H0R[Base + ActiveWave.Place], H0I[Base + ActiveWave.Place]);
                Vector2 OppositeStart = new Vector2(H0R[Base + ActiveWave.OppositePlace], H0I[Base + ActiveWave.OppositePlace]);
                ActiveWave.SetStart(Start, OppositeStart);
            }
        }

        static float Sample(float[] Field, float WorldX, float WorldZ, float TileSize)
        {
            float U = WorldX / TileSize * N - 0.5f;
            float V = WorldZ / TileSize * N - 0.5f;
            U -= (float)Math.Floor(U / N) * N;
            V -= (float)Math.Floor(V / N) * N;
            int X0 = (int)U;
            int Z0 = (int)V;
            if (X0 >= N)
            {
                X0 = 0;
            }

            if (Z0 >= N)
            {
                Z0 = 0;
            }

            int X1 = X0 + 1;
            if (X1 >= N)
            {
                X1 = 0;
            }

            int Z1 = Z0 + 1;
            if (Z1 >= N)
            {
                Z1 = 0;
            }

            float Fx = U - X0;
            float Fz = V - Z0;
            float A = Field[Z0 * N + X0] + (Field[Z0 * N + X1] - Field[Z0 * N + X0]) * Fx;
            float B = Field[Z1 * N + X0] + (Field[Z1 * N + X1] - Field[Z1 * N + X0]) * Fx;
            return A + (B - A) * Fz;
        }
    }
}
