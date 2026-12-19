using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DirectionArrowHelper
    {
        private const string ArrowFolder = "Sorcerer Street/Direction Arrows";
        private const float ArrowScale = 0.3f;
        private const float IdleAmplitude = 0.0254f;
        private const double IdlePeriod = 40d / 60d;
        private const float SelectedAmplitude = 0.127f;
        private const double SelectedPeriod = 20d / 60d;

        private readonly SorcererStreetMap Map;
        private Dictionary<float, TerrainSorcererStreet> DicArrowTerritoryByDirection;
        private float SelectedDirection;
        private double ElapsedSeconds;
        private bool IsRequested;
        private bool IsVisible;
        private Texture2D sprNorthSouthArrow;
        private Texture2D sprEastWestArrow;
        private Tile3D ArrowQuad;

        public DirectionArrowHelper(SorcererStreetMap Map)
        {
            this.Map = Map;
            DicArrowTerritoryByDirection = new Dictionary<float, TerrainSorcererStreet>();
            SelectedDirection = DirectionNone;
        }

        public void ShowArrows(Dictionary<float, TerrainSorcererStreet> DicTerritoryByDirection, float ChosenDirection)
        {
            DicArrowTerritoryByDirection = DicTerritoryByDirection;
            IsRequested = true;
            IsVisible = true;
            if (ChosenDirection != SelectedDirection)
            {
                SelectedDirection = ChosenDirection;
                ElapsedSeconds = 0;
            }
        }

        public void HideArrows()
        {
            IsRequested = false;
            IsVisible = false;
            SelectedDirection = DirectionNone;
            ElapsedSeconds = 0;
        }

        public void Update(GameTime gameTime)
        {
            if (!IsRequested)
            {
                HideArrows();
                return;
            }

            IsRequested = false;
            ElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        }

        public void Draw(GraphicsDevice Device, BasicEffect PolygonEffect)
        {
            if (!IsVisible || Map.Content == null)
            {
                return;
            }

            if (sprNorthSouthArrow == null)
            {
                sprNorthSouthArrow = Map.Content.Load<Texture2D>(ArrowFolder + "/North South");
                sprEastWestArrow = Map.Content.Load<Texture2D>(ArrowFolder + "/East West");
                ArrowQuad = Terrain3D.CreateTile3D(0, new Vector3(-Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0), new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0),
                    new Vector3(-Map.TileSize.X / 2f, -Map.TileSize.Y / 2f, 0), new Vector3(Map.TileSize.X / 2f, -Map.TileSize.Y / 2f, 0), Map.TileSize, Point.Zero, Map.TileSize.X, Map.TileSize.Y, 0);
            }

            Matrix PreviousWorld = PolygonEffect.World;
            Texture2D PreviousTexture = PolygonEffect.Texture;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (KeyValuePair<float, TerrainSorcererStreet> ActiveArrow in DicArrowTerritoryByDirection)
            {
                PolygonEffect.Texture = sprNorthSouthArrow;
                Matrix Orientation = Matrix.Identity;
                Vector2 Forward = new Vector2(0, 1);
                if (ActiveArrow.Key == DirectionUp)
                {
                    Orientation = Matrix.CreateRotationY(MathHelper.Pi);
                    Forward = new Vector2(0, -1);
                }
                else if (ActiveArrow.Key == DirectionRight)
                {
                    PolygonEffect.Texture = sprEastWestArrow;
                    Orientation = Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationY(MathHelper.PiOver2);
                    Forward = new Vector2(1, 0);
                }
                else if (ActiveArrow.Key == DirectionLeft)
                {
                    PolygonEffect.Texture = sprEastWestArrow;
                    Orientation = Matrix.CreateScale(-1, 1, 1) * Matrix.CreateRotationY(-MathHelper.PiOver2);
                    Forward = new Vector2(-1, 0);
                }

                float Bob = GetBob(IdleAmplitude, IdlePeriod);
                if (ActiveArrow.Key == SelectedDirection)
                {
                    Bob = GetBob(SelectedAmplitude, SelectedPeriod);
                }

                float BobLength = Bob * Map.TileSize.X;
                Vector3 Center = Map.GetFinalPosition(ActiveArrow.Value.WorldPosition + new Vector3(Map.TileSize.X / 2f + Forward.X * BobLength, Map.TileSize.Y / 2f + Forward.Y * BobLength, 0.3f));
                PolygonEffect.World = Matrix.CreateScale(ArrowScale) * Orientation * Matrix.CreateTranslation(Center.X, Center.Z, Center.Y) * PreviousWorld;
                PolygonEffect.CurrentTechnique.Passes[0].Apply();
                ArrowQuad.Draw(Device);
            }

            Device.RasterizerState = PreviousRasterizer;
            PolygonEffect.Texture = PreviousTexture;
            PolygonEffect.World = PreviousWorld;
        }

        private float GetBob(float Amplitude, double Period)
        {
            double Progress = (ElapsedSeconds % Period) / Period;
            if (Progress < 0.25)
            {
                return Convert.ToSingle(Amplitude * Progress * 4);
            }

            if (Progress < 0.75)
            {
                return Convert.ToSingle(Amplitude * (2 - Progress * 4));
            }

            return Convert.ToSingle(Amplitude * (Progress * 4 - 4));
        }
    }
}
