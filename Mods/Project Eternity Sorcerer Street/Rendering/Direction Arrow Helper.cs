using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The direction choice: a chevron lies flat on each land
    /// the player can walk to and bobs along its direction. The selected one bobs 5 units over 20 frames, the others 1 unit over 40 frames.
    /// The panel asks for the arrows on every update, so they disappear with it.</summary>
    public sealed class DirectionArrowHelper
    {
        private const string ArrowFolder = "Sorcerer Street/Direction Arrows";
        // The arrow quad is one tile wide and drawn at 0.3 of its size.
        private const float ArrowScale = 0.3f;
        // Bob amplitudes in tiles: 1 and 5 units on tiles 39.37 units wide.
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

        /// <summary>Called on every update of the direction choice. Selecting another direction restarts the bob.</summary>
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

        public void Update(GameTime Time)
        {
            if (!IsRequested)
            {
                HideArrows();
                return;
            }

            IsRequested = false;
            ElapsedSeconds += Time.ElapsedGameTime.TotalSeconds;
        }

        public void Draw(GraphicsDevice Device, BasicEffect PolygonEffect)
        {
            if (!IsVisible || Map.Content == null)
            {
                return;
            }

            if (sprNorthSouthArrow == null)
            {
                sprNorthSouthArrow = LoadArrow(Device, "North South");
                sprEastWestArrow = LoadArrow(Device, "East West");
                // A tile-sized quad centered on the origin, built once the map knows its tile size. The top of the texture faces lower map Y,
                // so the chevron's tip points down the map.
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
                    // East and west arrows use the other image, turned over (roll 180).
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

        /// <summary>The offset rises to its amplitude over a quarter period, comes back, goes as far the other way and returns.</summary>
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

        private Texture2D LoadArrow(GraphicsDevice Device, string Name)
        {
            Texture2D Arrow;
            using (FileStream Stream = File.OpenRead(ProjectEternity.Core.ContentPaths.GetReadPath(Path.Combine(Map.Content.RootDirectory, ArrowFolder, Name + ".png"))))
            {
                Arrow = Texture2D.FromStream(Device, Stream);
            }

            Color[] ArrayPixel = new Color[Arrow.Width * Arrow.Height];
            Arrow.GetData(ArrayPixel);
            for (int P = 0; P < ArrayPixel.Length; P++)
            {
                ArrayPixel[P] = Color.FromNonPremultiplied(ArrayPixel[P].ToVector4());
            }

            Arrow.SetData(ArrayPixel);
            return Arrow;
        }
    }
}
