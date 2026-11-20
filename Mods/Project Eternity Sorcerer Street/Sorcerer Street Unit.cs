using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetUnit : UnitMapComponent
    {
        public string SpriteMapPath;
        public Texture2D SpriteMap;
        public UnitMap3D Unit3DSprite;
        public string Model3DPath;
        public string GltfPath;
        public AnimatedModelTransparent Unit3DModel;
        public Animated3DModel UnitGltfModel;
        internal UnitStats UnitStat;

        // Native board action 3. Frame 29 returns to the normal unit scale.
        private static readonly float[] ArrivalHeight;
        // Native board action 7. A relocated defender lands from above.
        private static readonly float[] LandingWidth;
        private static readonly float[] LandingHeight;
        private bool LandsFromAbove;
        private double ArrivalFrame = double.PositiveInfinity;
        public Vector3 ArrivalScale;

        internal const int DepartureEndFrame = 39;

        public SorcererStreetUnit()
        {
            Direction = DirectionDown;
            ArrivalScale = Vector3.One;
        }

        static SorcererStreetUnit()
        {
            ArrivalHeight = new float[]
            {
                0f, 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f,
                1f, 1.05f, 1.1f, 1.15f, 1.2f, 1.2f, 1.2f, 1.2f, 1.19f, 1.19f,
                1.18f, 1.16f, 1.14f, 1.12f, 1.1f, 1.08f, 1.06f, 1.04f, 1.02f, 1f
            };
            LandingWidth = new float[]
            {
                0.01f, 0.02f, 0.02f, 0.03f, 0.03f, 0.03f, 0.04f, 0.04f, 0.04f, 0.04f,
                0.05f, 0.05f, 0.05f, 0.05f, 0.05f, 0.15f, 0.29f, 0.42f, 0.54f, 0.65f,
                0.75f, 0.84f, 0.92f, 0.99f, 1.05f, 1.1f, 1.14f, 1.17f, 1.19f, 1.2f,
                1.18f, 1.16f, 1.14f, 1.12f, 1.1f, 1.08f, 1.06f, 1.04f, 1.02f, 1f
            };
            LandingHeight = new float[]
            {
                9.5f, 8.92f, 8.36f, 7.82f, 7.3f, 6.8f, 6.32f, 5.86f, 5.42f, 5f,
                4.6f, 4.22f, 3.86f, 3.52f, 3.2f, 2.9f, 2.62f, 2.36f, 2.12f, 1.9f,
                1.7f, 1.52f, 1.36f, 1.22f, 1.1f, 1f, 0.92f, 0.86f, 0.82f, 0.8f,
                0.82f, 0.84f, 0.86f, 0.88f, 0.9f, 0.92f, 0.94f, 0.96f, 0.98f, 1f
            };
        }


        internal static Vector3 GetDepartureScale(double Seconds)
        {
            int Frame = (int)(Seconds * 60);
            if (Frame >= DepartureEndFrame)
            {
                return Vector3.Zero;
            }

            int Sample = DepartureEndFrame - Frame;
            return new Vector3(LandingWidth[Sample], LandingHeight[Sample], LandingWidth[Sample]);
        }

        internal void StartArrival(bool LandsFromAbove)
        {
            this.LandsFromAbove = LandsFromAbove;
            ArrivalFrame = 0;
            UpdateArrivalScale(0);
        }

        internal void UpdateArrival(GameTime GameTime)
        {
            int LastFrame = (LandsFromAbove ? LandingHeight.Length : ArrivalHeight.Length) - 1;
            if (ArrivalFrame >= LastFrame)
            {
                return;
            }

            ArrivalFrame = Math.Min(LastFrame, ArrivalFrame + GameTime.ElapsedGameTime.TotalSeconds * 60);
            UpdateArrivalScale((int)ArrivalFrame);
        }

        private void UpdateArrivalScale(int Frame)
        {
            if (LandsFromAbove)
            {
                ArrivalScale = new Vector3(LandingWidth[Frame], LandingHeight[Frame], LandingWidth[Frame]);
                return;
            }

            float Width = Frame <= 15 ? Frame * 0.02f : 0.3f + (Frame - 15) * 0.05f;
            ArrivalScale = new Vector3(Width, ArrivalHeight[Frame], Width);
        }

        public override int Width => 32;

        public override int Height => 32;

        public override bool IsActive => throw new System.NotImplementedException();

        public override bool[, ] ArrayMapSize
        {
            get
            {
                return new bool[, ]
                {
                    {
                        true
                    }
                };
            }
        }

        public void EnsureGltf(ContentManager Content)
        {
            if (UnitGltfModel != null || string.IsNullOrEmpty(GltfPath) || GameScreen.GraphicsDevice == null)
            {
                return;
            }

            UnitGltfModel = new Animated3DModel(GameScreen.GraphicsDevice, Content, GltfPath, null, SagaSceneLighting.Default) { Lighting = SagaSceneLighting.CharacterSelection };
            SorcererStreetGltf.PlayCreatureIdle(UnitGltfModel);
        }

        public override void Draw2DOnMap(CustomSpriteBatch g, Vector3 Position, int SizeX, int SizeY, Color UnitColor)
        {
            throw new System.NotImplementedException();
        }

        public override void DrawExtraOnMap(CustomSpriteBatch g, Vector3 PositionY, Color UnitColor)
        {
            throw new System.NotImplementedException();
        }

        public override void DrawOverlayOnMap(CustomSpriteBatch g, Vector3 Position)
        {
            throw new System.NotImplementedException();
        }

        public override void DrawTimeOfDayOverlayOnMap(CustomSpriteBatch g, Vector3 Position, int TimeOfDay)
        {
            throw new System.NotImplementedException();
        }

        public override void Draw3DOnMap(GraphicsDevice GraphicsDevice, Matrix View, Matrix Projection)
        {
            throw new NotImplementedException();
        }

        internal void KillUnit()
        {
            throw new NotImplementedException();
        }
    }
}
