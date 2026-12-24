using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The cave and its wall painting behind the title (TitleMapDraw): the camera comes near, stays a while, then looks all around it.
    /// </summary>
    public class DarkCloud2TitleScene
    {
        private enum CameraSteps { Approach, Hold, Around }

        /// <summary>
        /// The map of the title, which is also the last floor of Ocean's Roar Cave.
        /// </summary>
        public const string MapName = "s19";

        private const float NearPlane = 3f;
        private const float FarPlane = 30000f;
        private const float ProjectionScale = 480f;
        private const float StartDistance = 1300f;
        private const float StartHeight = -214f;
        private const float EndDistance = 800f;
        private const float ApproachSpeed = 0.25f;

        /// <summary>
        /// The camera rises faster as it goes under each of these distances.
        /// </summary>
        private static readonly float[] ArrayRiseDistance = { 1100f, 1000f, 900f };
        private static readonly float[] ArrayRiseSpeed = { 0.04f, 0.05f, 0.05f };
        private const int HoldTicks = 300;
        private const float TurnSpeed = 0.0008726647f;
        private static readonly Vector3 FirstTarget = new Vector3(-70.1f, 280.8f, -493f);

        private readonly GridFloor Map;
        private readonly GridSky Sky;
        private readonly Matrix Projection;
        private CameraSteps CameraStep;
        private int StepTime;
        private float Distance;
        private float Height;
        private float Turn;
        private Vector3 Position;
        private Vector3 Target;

        public DarkCloud2TitleScene(GridFloor Map, GridSky Sky, GridFloorCamera Camera)
        {
            this.Map = Map;
            this.Sky = Sky;
            Projection = Camera.CreateProjection(ProjectionScale, NearPlane, FarPlane);
            Restart();
        }

        /// <summary>
        /// TitleModeInit: the camera is far again.
        /// </summary>
        public void Restart()
        {
            CameraStep = CameraSteps.Approach;
            StepTime = 0;
            Distance = StartDistance;
            Height = StartHeight;
            Turn = 0f;
            Follow();
        }

        /// <summary>
        /// GetFollowNextPos.
        /// </summary>
        private void Follow()
        {
            Target = FirstTarget;
            Position = FirstTarget + new Vector3(0f, Height, Distance);
        }

        public void Step()
        {
            Map.StepAnimations();
            Map.StepTextures();
            Sky.Step();
            switch (CameraStep)
            {
                case CameraSteps.Approach:
                    Distance -= ApproachSpeed;
                    for (int R = 0; R < ArrayRiseDistance.Length; ++R)
                    {
                        if (Distance < ArrayRiseDistance[R])
                        {
                            Height += ArrayRiseSpeed[R];
                        }
                    }

                    Follow();
                    if (Distance < EndDistance)
                    {
                        StepTime = 0;
                        CameraStep = CameraSteps.Hold;
                    }
                    break;

                case CameraSteps.Hold:
                    ++StepTime;
                    if (StepTime > HoldTicks)
                    {
                        Turn = 0f;
                        CameraStep = CameraSteps.Around;
                    }
                    break;

                case CameraSteps.Around:
                    Target.X = Position.X + Distance * (float)Math.Sin(Turn);
                    Target.Z = Position.Z - Distance * (float)Math.Cos(Turn);
                    Turn += TurnSpeed;
                    if (Turn >= MathHelper.TwoPi)
                    {
                        Follow();
                        StepTime = 0;
                        CameraStep = CameraSteps.Hold;
                    }
                    break;
            }
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, float Hour)
        {
            Matrix View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
            ModelEffect.FogEnabled = false;
            g.Clear(Map.Map.Light.BackColor);
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.Default;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearWrap;
            Sky.Draw(g, gameTime, ModelEffect, View, Projection, Position, Hour);
            Map.Map.Light.SetFog(ModelEffect);
            Map.Draw(g, gameTime, ModelEffect, View, Projection, Target);
            ModelEffect.FogEnabled = false;
        }

        public void Dispose()
        {
            Sky.Dispose();
        }
    }
}
