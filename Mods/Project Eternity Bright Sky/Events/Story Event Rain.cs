using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The rain of an event (CRain, _SET_RAIN): drops near and far of the camera, rings on the ground, splashes there and on a character's hat
    /// (_SET_RAIN_CHARA_NO), and strokes over the whole picture. The game draws all of it with added lines.
    /// </summary>
    public class StoryEventRain
    {
        private const int DropCount = 100;
        private const int FarDropCount = 50;
        private const int SplashCount = 100;
        private const int RippleCount = 200;
        private const int DrawnRippleCount = 100;
        private const int StrokeCount = 50;
        private const int GroundSplashCount = 3;
        private const int NoCharacter = -1;

        /// <summary>
        /// RandXYinViewArea: how far from the camera the drops start, within 45 degrees of its sight and as high as it sees.
        /// </summary>
        private const float NearDistance = 110f;
        private const float MiddleDistance = 600f;
        private const float FarDistance = 800f;
        private const float ViewAngle = MathHelper.PiOver4;

        private const float HatSplashSpeed = 4f;
        private const float GroundSplashRise = 2f;

        /// <summary>
        /// The lines' alphas over 128, for the grey of 128: a trail's end and start, a stroke's end, a splash by its distance.
        /// </summary>
        private const float TrailEndAlpha = 8f;
        private const float TrailStartAlpha = 16f;
        private const float StrokeAlpha = 32f;
        private const float SplashAlpha = 128f;
        private const float SplashAlphaLoss = 0.42666668f;
        private const float SplashLength = 0.8f;
        private const int RingSides = 10;

        private const float StrokeTurn = 0.0490873866f;
        private const float GameHeight = 448f;

        private readonly Random RainRandom;
        private readonly StoryEventRainDrop[] ArrayDrop;
        private readonly StoryEventRainDrop[] ArrayFarDrop;
        private readonly StoryEventRainSplash[] ArraySplash;
        private readonly StoryEventRainRipple[] ArrayRipple;
        private readonly List<VertexPositionColor> ListVertex;
        private BasicEffect LineEffect;
        private bool IsFalling;
        private int CharacterNumber;
        private Vector3 CameraPosition;
        private Vector3 CameraReference;

        public StoryEventRain()
        {
            RainRandom = new Random();
            ArrayDrop = new StoryEventRainDrop[DropCount];
            for (int D = 0; D < DropCount; ++D)
            {
                ArrayDrop[D] = new StoryEventRainDrop(false);
            }

            ArrayFarDrop = new StoryEventRainDrop[FarDropCount];
            for (int D = 0; D < FarDropCount; ++D)
            {
                ArrayFarDrop[D] = new StoryEventRainDrop(true);
            }

            ArraySplash = new StoryEventRainSplash[SplashCount];
            for (int S = 0; S < SplashCount; ++S)
            {
                ArraySplash[S] = new StoryEventRainSplash();
            }

            ArrayRipple = new StoryEventRainRipple[RippleCount];
            for (int R = 0; R < RippleCount; ++R)
            {
                ArrayRipple[R] = new StoryEventRainRipple();
            }

            ListVertex = new List<VertexPositionColor>();
            LineEffect = null;
            IsFalling = false;
            CharacterNumber = 0;
            CameraPosition = Vector3.Zero;
            CameraReference = Vector3.Forward;
        }

        public void SetFalling(bool IsNowFalling, Vector3 NewCameraPosition, Vector3 NewCameraReference)
        {
            IsFalling = IsNowFalling;
            if (!IsFalling)
            {
                return;
            }

            CameraPosition = NewCameraPosition;
            CameraReference = NewCameraReference;
            foreach (StoryEventRainDrop ActiveDrop in ArrayDrop)
            {
                ActiveDrop.Start(GetViewPoint(NearDistance, MiddleDistance), RainRandom);
            }

            foreach (StoryEventRainDrop ActiveDrop in ArrayFarDrop)
            {
                ActiveDrop.Start(GetViewPoint(MiddleDistance, FarDistance), RainRandom);
            }

            foreach (StoryEventRainRipple ActiveRipple in ArrayRipple)
            {
                ActiveRipple.Start(GetViewPoint(NearDistance, MiddleDistance), RainRandom);
            }
        }

        /// <summary>
        /// _SET_RAIN_CHARA_NO: whose hat the splashes jump from, -1 for nobody.
        /// </summary>
        public void SetCharacter(int NewCharacterNumber)
        {
            CharacterNumber = NewCharacterNumber;
            if (CharacterNumber != NoCharacter)
            {
                return;
            }

            foreach (StoryEventRainSplash ActiveSplash in ArraySplash)
            {
                ActiveSplash.IsActive = false;
            }
        }

        /// <summary>
        /// Whose hat the rain falls on, NoCharacter for nobody or without rain.
        /// </summary>
        public int GetCharacter()
        {
            if (!IsFalling)
            {
                return NoCharacter;
            }

            return CharacterNumber;
        }

        public void Step(Vector3 NewCameraPosition, Vector3 NewCameraReference, bool HasHat, Vector3 HatPosition)
        {
            if (!IsFalling)
            {
                return;
            }

            CameraPosition = NewCameraPosition;
            CameraReference = NewCameraReference;
            foreach (StoryEventRainDrop ActiveDrop in ArrayDrop)
            {
                if (ActiveDrop.Step())
                {
                    ActiveDrop.Start(GetViewPoint(NearDistance, MiddleDistance), RainRandom);
                }
            }

            foreach (StoryEventRainDrop ActiveDrop in ArrayFarDrop)
            {
                if (ActiveDrop.Step())
                {
                    ActiveDrop.Start(GetViewPoint(MiddleDistance, FarDistance), RainRandom);
                }
            }

            foreach (StoryEventRainSplash ActiveSplash in ArraySplash)
            {
                if (ActiveSplash.Step() && HasHat)
                {
                    float Yaw = GetRandom(-MathHelper.Pi, MathHelper.Pi);
                    float Pitch = GetRandom(0f, MathHelper.PiOver2);
                    float Radius = HatSplashSpeed * (float)Math.Cos(Pitch);
                    Vector3 SplashStart = new Vector3(Radius * (float)Math.Cos(Yaw), HatSplashSpeed * (float)Math.Sin(Pitch), Radius * (float)Math.Sin(Yaw));
                    AddSplash(HatPosition + SplashStart, new Vector3(0f, GetRandom(0f, 1f), 0f));
                }
            }

            foreach (StoryEventRainRipple ActiveRipple in ArrayRipple)
            {
                if (!ActiveRipple.Step())
                {
                    continue;
                }

                ActiveRipple.Start(GetViewPoint(NearDistance, MiddleDistance), RainRandom);
                for (int S = 0; S < GroundSplashCount; ++S)
                {
                    AddSplash(ActiveRipple.Position, new Vector3(GetRandom(-1f, 1f), GetRandom(0f, GroundSplashRise), GetRandom(-1f, 1f)));
                }
            }
        }

        private float GetRandom(float Minimum, float Maximum)
        {
            return Minimum + (float)RainRandom.NextDouble() * (Maximum - Minimum);
        }

        private void AddSplash(Vector3 Position, Vector3 Speed)
        {
            foreach (StoryEventRainSplash ActiveSplash in ArraySplash)
            {
                if (!ActiveSplash.IsActive)
                {
                    ActiveSplash.Start(Position, Speed);
                    return;
                }
            }
        }

        /// <summary>
        /// A point in sight of the camera, at the top of what it sees.
        /// </summary>
        private Vector3 GetViewPoint(float MinimumDistance, float MaximumDistance)
        {
            Vector3 Sight = CameraReference - CameraPosition;
            float Heading = (float)Math.Atan2(Sight.X, Sight.Z) + GetRandom(-ViewAngle / 2f, ViewAngle / 2f);
            float Distance = GetRandom(MinimumDistance, MaximumDistance);
            float Rise = (float)Math.Atan2(Sight.Y, Math.Sqrt(Sight.X * Sight.X + Sight.Z * Sight.Z)) + MathHelper.PiOver4;
            return CameraPosition + new Vector3(Distance * (float)Math.Sin(Heading), Distance * (float)Math.Atan(Rise), Distance * (float)Math.Cos(Heading));
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection)
        {
            if (!IsFalling)
            {
                return;
            }

            if (LineEffect == null)
            {
                LineEffect = new BasicEffect(g);
                LineEffect.VertexColorEnabled = true;
                LineEffect.LightingEnabled = false;
                LineEffect.TextureEnabled = false;
                LineEffect.World = Matrix.Identity;
            }

            // A line is one pixel wide on any screen: it is brighter on a finer one to give as much light.
            float Strength = Math.Max(1f, g.Viewport.Height / GameHeight);
            ListVertex.Clear();
            foreach (StoryEventRainDrop ActiveDrop in ArrayFarDrop)
            {
                AddTrail(ActiveDrop, Strength);
            }

            foreach (StoryEventRainDrop ActiveDrop in ArrayDrop)
            {
                AddTrail(ActiveDrop, Strength);
            }

            foreach (StoryEventRainSplash ActiveSplash in ArraySplash)
            {
                Vector3 Offset = ActiveSplash.Position - CameraPosition;
                float Alpha = SplashAlpha - SplashAlphaLoss * (float)Math.Sqrt(Offset.X * Offset.X + Offset.Z * Offset.Z);
                if (ActiveSplash.IsActive && Alpha > 0f)
                {
                    Color SplashColor = GetLight(Alpha);
                    AddLine(ActiveSplash.Position, ActiveSplash.Position + new Vector3(0f, SplashLength, 0f), SplashColor, SplashColor);
                }
            }

            for (int R = 0; R < DrawnRippleCount; ++R)
            {
                AddRing(ArrayRipple[R], Strength);
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            g.BlendState = BlendState.Additive;
            g.DepthStencilState = DepthStencilState.DepthRead;
            LineEffect.View = View;
            LineEffect.Projection = Projection;
            DrawLines(g);

            ListVertex.Clear();
            for (int S = 0; S < StrokeCount; ++S)
            {
                AddStroke(g.Viewport, Strength);
            }

            g.DepthStencilState = DepthStencilState.None;
            LineEffect.View = Matrix.Identity;
            LineEffect.Projection = Matrix.CreateOrthographicOffCenter(0f, g.Viewport.Width, g.Viewport.Height, 0f, -1f, 1f);
            DrawLines(g);
            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
        }

        private void DrawLines(GraphicsDevice g)
        {
            VertexPositionColor[] ArrayVertex = ListVertex.ToArray();
            foreach (EffectPass ActivePass in LineEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.LineList, ArrayVertex, 0, ArrayVertex.Length / 2);
            }
        }

        /// <summary>
        /// The light an added line of an alpha over 128 gives, its grey being half of the full one.
        /// </summary>
        private static Color GetLight(float Alpha)
        {
            int Light = (int)Math.Min(255f, Alpha);
            return new Color(Light, Light, Light, 255);
        }

        private void AddLine(Vector3 Start, Vector3 End, Color StartColor, Color EndColor)
        {
            ListVertex.Add(new VertexPositionColor(Start, StartColor));
            ListVertex.Add(new VertexPositionColor(End, EndColor));
        }

        private void AddTrail(StoryEventRainDrop ActiveDrop, float Strength)
        {
            for (int P = StoryEventRainDrop.TrailCount - 1; P > 0; P -= 2)
            {
                AddLine(ActiveDrop.ArrayPosition[P], ActiveDrop.ArrayPosition[P - 1], GetLight(TrailEndAlpha * Strength), GetLight(TrailStartAlpha * Strength));
            }
        }

        private void AddRing(StoryEventRainRipple ActiveRipple, float Strength)
        {
            Color RingColor = GetLight(ActiveRipple.Alpha * Strength);
            Vector3 Start = ActiveRipple.Position + new Vector3(ActiveRipple.Size / 2f, 0f, 0f);
            for (int S = 1; S <= RingSides; ++S)
            {
                float Angle = MathHelper.TwoPi * S / RingSides;
                Vector3 End = ActiveRipple.Position + new Vector3((float)Math.Cos(Angle), 0f, (float)Math.Sin(Angle)) * (ActiveRipple.Size / 2f);
                AddLine(Start, End, RingColor, RingColor);
                Start = End;
            }
        }

        /// <summary>
        /// DrawScreenRain: strokes anywhere on the picture, others each time.
        /// </summary>
        private void AddStroke(Viewport ScreenView, float Strength)
        {
            float Length = GetRandom(ScreenView.Height / 8f, ScreenView.Height / 4f);
            float Turn = GetRandom(-StrokeTurn, StrokeTurn);
            Vector3 Start = new Vector3(GetRandom(0f, ScreenView.Width), GetRandom(0f, ScreenView.Height), 0f);
            Vector3 End = Start + new Vector3(Length * (float)Math.Sin(Turn), Length * (float)Math.Cos(Turn), 0f);
            AddLine(Start, End, Color.Black, GetLight(StrokeAlpha * Strength));
        }
    }
}
