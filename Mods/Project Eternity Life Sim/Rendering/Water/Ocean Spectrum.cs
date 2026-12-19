using System;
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
        static readonly float[] EvolvedR;
        static readonly float[] EvolvedI;
        static readonly float[] Imaginary;
        static readonly float[] TwiddleR;
        static readonly float[] TwiddleI;
        static readonly int[] Reverse;
        public static double CpuMilliseconds { get; private set; }
        public static float WaveReach => HeldRms * 4f;
        static readonly VertexPosition[] Quad;

        static bool Seeded;
        static bool Ready;
        static bool Shaped;
        static bool Pending;
        static bool CpuFieldsDirty;
        static bool SpectrumDirty;
        static bool FftFailed;
        static float SimTime = float.NaN;
        static float HeldRms;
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
            EvolvedR = new float[N * N];
            EvolvedI = new float[N * N];
            Imaginary = new float[N * N];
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


        public static float HeightAt(float WorldX, float WorldZ)
        {
            if (!Ready)
            {
                return Ocean.Level;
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
                float Dx = Read(MoveX, X, Z), Dz = Read(MoveZ, X, Z);
                X = WorldX - Dx;
                Z = WorldZ - Dz;
            }
            return Ocean.Level + Read(Height, X, Z);
        }

        public static void Advance(Vector2 Wind, float Time)
        {
            if (FftFailed)
            {
                return;
            }
        
            float Tick = (float)(Math.Floor(Time * 30.0) / 30.0);
            if (Tick == SimTime)
            {
                return;
            }
        
        
            SimTime = Tick;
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
            FftEffect.Parameters["World"].SetValue(N / Tile[Cascade]);
            float FoamEnabled = Convert.ToSingle(Cascade == 2);
            FftEffect.Parameters["FoamOn"].SetValue(FoamEnabled);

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
            Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, Quad, 0, 2);
        }

        static void BuildCpuFields()
        {
            for (int T = 0; T < 3; T++)
            {
                int Base = T * N * N;
                for (int Z = 0; Z < N; Z++)
                {
                    for (int X = 0; X < N; X++)
                    {
                        int At = Z * N + X;
                        int Mirror = ((N - Z) & (N - 1)) * N + ((N - X) & (N - 1));
                        int Kx = X;
                        if (X > N / 2)
                        {
                            Kx = X - N;
                        }
                        int Kz = Z;
                        if (Z > N / 2)
                        {
                            Kz = Z - N;
                        }
                        float K = (float)Math.Sqrt(Kx * Kx + Kz * Kz) * TwoPi / Tile[T];
                        float Angle = (float)Math.Sqrt(G * K) * SimTime;
                        float Cos = (float)Math.Cos(Angle), Sin = (float)Math.Sin(Angle);
                        float A = H0R[Base + At], B = H0I[Base + At], C = H0R[Base + Mirror], D = H0I[Base + Mirror];
                        EvolvedR[At] = A * Cos - B * Sin + C * Cos - D * Sin;
                        EvolvedI[At] = A * Sin + B * Cos - C * Sin - D * Cos;
                        Height[T][At] = EvolvedR[At];
                        Imaginary[At] = EvolvedI[At];
                    }
                }
        
                Inverse(Height[T]);
                double Sum = 0d, Sum2 = 0d;
                foreach (float Value in Height[T])
                {
                    Sum += Value;
                    Sum2 += Value * Value;
                }
        
                float Mean = (float)(Sum / (N * N));
                float Rms = (float)Math.Sqrt(Math.Max(0d, Sum2 / (N * N) - Mean * Mean));
                float Scale;
                if (Rms > 0.00001f)
                {
                    Scale = HeldRms * Weight[T] / Rms;
                }
                else
                {
                    Scale = 0f;
                }
                for (int I = 0; I < N * N; I++)
                {
                    Height[T][I] = (Height[T][I] - Mean) * Scale;
                }
        
                for (int A = 0; A < 2; A++)
                {
                    float[] ArrayField;
                    if (A == 0)
                    {
                        ArrayField = MoveX[T];
                    }
                    else
                    {
                        ArrayField = MoveZ[T];
                    }
                    for (int Z = 0; Z < N; Z++)
                    {
                        for (int X = 0; X < N; X++)
                        {
                            int At = Z * N + X;
                            int Kx = X;
                            if (X > N / 2)
                            {
                                Kx = X - N;
                            }
                            int Kz = Z;
                            if (Z > N / 2)
                            {
                                Kz = Z - N;
                            }
                            float K = (float)Math.Sqrt(Kx * Kx + Kz * Kz);
                            float Along;
                            if (K > 0f)
                            {
                                int AlongAdjustment;

                                if (A == 0)
                                {
                                    AlongAdjustment = Kx;
                                }
                                else
                                {
                                    AlongAdjustment = Kz;
                                }

                                Along = (AlongAdjustment) / K;
                            }
                            else
                            {
                                Along = 0f;
                            }
                            ArrayField[At] = Along * EvolvedI[At];
                            Imaginary[At] = -Along * EvolvedR[At];
                        }
                    }
        
                    Inverse(ArrayField);
                    float Fold = Scale * HeldLambda * Chop[T];
                    for (int F = 0; F < N * N; F++)
                    {
                        ArrayField[F] *= Fold;
                    }
                }
            }
        }

        static void Inverse(float[] Real)
        {
            for (int I = 0; I < 2; I++)
            {
                for (int L = 0; L < N; L++)
                {
                    int Start;
                    if (I == 0)
                    {
                        Start = L * N;
                    }
                    else
                    {
                        Start = L;
                    }
                    int Stride;
                    if (I == 0)
                    {
                        Stride = 1;
                    }
                    else
                    {
                        Stride = N;
                    }
                    for (int R = 0; R < N; R++)
                    {
                        int j = Reverse[R];
                        if (j <= R)
                        {
                            continue;
                        }
        
                        int A = Start + R * Stride, B = Start + j * Stride;
                        float OriginalReal = Real[A];
                        Real[A] = Real[B];
                        Real[B] = OriginalReal;
                        float OriginalImaginary = Imaginary[A];
                        Imaginary[A] = Imaginary[B];
                        Imaginary[B] = OriginalImaginary;
                    }
        
                    for (int J = 2; J <= N; J <<= 1)
                    {
                        int Half = J / 2, Step = N / J;
                        for (int K = 0; K < N; K += J)
                        {
                            for (int M = 0; M < Half; M++)
                            {
                                int A = Start + (K + M) * Stride, B = A + Half * Stride;
                                float Wr = TwiddleR[M * Step], Wi = TwiddleI[M * Step];
                                float Br = Real[B] * Wr - Imaginary[B] * Wi;
                                float Bi = Real[B] * Wi + Imaginary[B] * Wr;
                                float Ar = Real[A], Ai = Imaginary[A];
                                Real[A] = Ar + Br;
                                Imaginary[A] = Ai + Bi;
                                Real[B] = Ar - Br;
                                Imaginary[B] = Ai - Bi;
                            }
                        }
                    }
                }
            }
        
            float Normalize = 1f / (N * N);
            for (int R = 0; R < N * N; R++)
            {
                Real[R] *= Normalize;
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

        static void Shape(int Cascade, Vector2 Dir, float Length)
        {
            int Base = Cascade * N * N;
            float TileSize = Tile[Cascade];
            float Cut = 0.35f;
            float Cut2 = Cut * Cut;
            float L2 = Length * Length;
            for (int Z = 0; Z < N; Z++)
            {
                int Kz;
                if (Z <= N / 2)
                {
                    Kz = Z;
                }
                else
                {
                    Kz = Z - N;
                }
                float Kzz = Kz * TwoPi / TileSize;
                for (int X = 0; X < N; X++)
                {
                    int At = Base + Z * N + X;
                    int Kx;
                    if (X <= N / 2)
                    {
                        Kx = X;
                    }
                    else
                    {
                        Kx = X - N;
                    }
                    float Kxx = Kx * TwoPi / TileSize;
                    float K2 = Kxx * Kxx + Kzz * Kzz;
                    if (K2 < 1e-8f)
                    {
                        H0R[At] = 0f;
                        H0I[At] = 0f;
                        continue;
                    }

                    float K = (float)Math.Sqrt(K2);
                    float Wave = TwoPi / K;
                    float Short = TileSize * 4f / N;
                    float Long = TileSize * 0.5f;
                    if (Wave < Short || Wave > Long)
                    {
                        H0R[At] = 0f;
                        H0I[At] = 0f;
                        continue;
                    }

                    float Align = (Kxx * Dir.X + Kzz * Dir.Y) / K;
                    float Spread = 0.25f + 0.75f * Align * Align;
                    if (Align < 0f)
                    {
                        Spread *= 0.07f;
                    }

                    float Phillips = (float)(Math.Exp(-1.0 / (K2 * L2)) / (K2 * K2) * Spread * Math.Exp(-K2 * Cut2));
                    float Amp = (float)Math.Sqrt(Phillips * 0.5);
                    H0R[At] = GaussR[At] * Amp;
                    H0I[At] = GaussI[At] * Amp;
                }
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
