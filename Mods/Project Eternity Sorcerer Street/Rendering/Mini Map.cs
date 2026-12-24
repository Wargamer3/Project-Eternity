using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MiniMap
    {
        private const string TileFolder = "Sorcerer Street/Ressources/Mini Map/";
        private const float WindowWidth = 740;

        private static readonly Vector2 WindowCenter = new Vector2(804, 300.5f);
        //Size of a square before the board is turned on its corner. The width is larger to see the board at an angle.
        private static readonly Vector2 SquareSize = new Vector2(24.81f, 16.67f);

        private readonly Dictionary<string, Texture2D> DicTileByTerrainType;
        private readonly Dictionary<string, Texture2D> DicOccupiedTileByTerrainType;
        private readonly Texture2D sprSpecialTile;

        public MiniMap(ContentManager Content)
        {
            Texture2D sprMorphTile = Content.Load<Texture2D>(TileFolder + "Morph Tile");
            Texture2D sprWarpTile = Content.Load<Texture2D>(TileFolder + "Warp");
            sprSpecialTile = Content.Load<Texture2D>(TileFolder + "Shrine Tile");

            DicTileByTerrainType = new Dictionary<string, Texture2D>();
            DicTileByTerrainType.Add(TerrainSorcererStreet.FireElement, Content.Load<Texture2D>(TileFolder + "Fire Tile"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.WaterElement, Content.Load<Texture2D>(TileFolder + "Water Tile"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.EarthElement, Content.Load<Texture2D>(TileFolder + "Earth Tile"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.AirElement, Content.Load<Texture2D>(TileFolder + "Air Tile"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.NeutralElement, Content.Load<Texture2D>(TileFolder + "Neutral Tile"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.MultiElement, Content.Load<Texture2D>(TileFolder + "Multi"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.MorphElement, sprMorphTile);
            DicTileByTerrainType.Add(TerrainSorcererStreet.Castle, Content.Load<Texture2D>(TileFolder + "Castle Tile"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.NorthTower, Content.Load<Texture2D>(TileFolder + "North"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.SouthTower, Content.Load<Texture2D>(TileFolder + "South"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.EastTower, Content.Load<Texture2D>(TileFolder + "East Tile"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.WestTower, Content.Load<Texture2D>(TileFolder + "West"));
            DicTileByTerrainType.Add(TerrainSorcererStreet.Warp, sprWarpTile);
            DicTileByTerrainType.Add(TerrainSorcererStreet.ForcedWarpCircle, sprWarpTile);
            DicTileByTerrainType.Add(TerrainSorcererStreet.Bridge, sprWarpTile);

            DicOccupiedTileByTerrainType = new Dictionary<string, Texture2D>();
            DicOccupiedTileByTerrainType.Add(TerrainSorcererStreet.FireElement, Content.Load<Texture2D>(TileFolder + "Fire Tile Occupied"));
            DicOccupiedTileByTerrainType.Add(TerrainSorcererStreet.WaterElement, Content.Load<Texture2D>(TileFolder + "Water Tile Occupied"));
            DicOccupiedTileByTerrainType.Add(TerrainSorcererStreet.EarthElement, Content.Load<Texture2D>(TileFolder + "Earth Tile Occupied"));
            DicOccupiedTileByTerrainType.Add(TerrainSorcererStreet.AirElement, Content.Load<Texture2D>(TileFolder + "Air Tile Occupied"));
            DicOccupiedTileByTerrainType.Add(TerrainSorcererStreet.NeutralElement, Content.Load<Texture2D>(TileFolder + "Neutral Tile Occupied"));
            DicOccupiedTileByTerrainType.Add(TerrainSorcererStreet.MultiElement, Content.Load<Texture2D>(TileFolder + "Multi Occupied"));
            DicOccupiedTileByTerrainType.Add(TerrainSorcererStreet.MorphElement, sprMorphTile);
        }

        public void Draw(CustomSpriteBatch g, SorcererStreetMap Map)
        {
            Matrix BoardToWindow = GetBoardToWindow(Map);

            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, BoardToWindow);

            foreach (Area BoardArea in Map.ListArea)
            {
                foreach (TerrainSorcererStreet Square in BoardArea.ListTerrainInArea)
                {
                    Texture2D sprTile = GetTile(Map, Square);
                    Vector2 TileCenter = new Vector2(sprTile.Width / 2f, sprTile.Height / 2f);
                    g.Draw(sprTile, GetBoardPosition(Map, Square), null, Color.White, 0f, TileCenter, 1f / sprTile.Width, SpriteEffects.None, 0f);
                }
            }

            g.End();
            g.Begin();

            foreach (Area BoardArea in Map.ListArea)
            {
                if (BoardArea.ListTerrainInArea.Count > 0)
                {
                    DrawAreaBorder(g, Map, BoardArea, BoardToWindow);
                }
            }
        }

        private static void DrawAreaBorder(CustomSpriteBatch g, SorcererStreetMap Map, Area BorderedArea, Matrix BoardToWindow)
        {
            Vector2 TopLeft = new Vector2(float.MaxValue);
            Vector2 BottomRight = new Vector2(float.MinValue);
            foreach (TerrainSorcererStreet Square in BorderedArea.ListTerrainInArea)
            {
                Vector2 SquareCenter = Vector2.Transform(GetBoardPosition(Map, Square), BoardToWindow);
                TopLeft = Vector2.Min(TopLeft, SquareCenter);
                BottomRight = Vector2.Max(BottomRight, SquareCenter);
            }

            GameScreen.DrawRectangle(g, TopLeft, BottomRight, Color.White, Convert.ToInt32(1.5f * Constants.Height / 720f));
        }

        private Texture2D GetTile(SorcererStreetMap Map, TerrainSorcererStreet Square)
        {
            string TerrainType = Map.TerrainHolder.ListTerrainType[Square.TerrainTypeIndex];
            if (Square.DefendingCreature != null)
            {
                return DicOccupiedTileByTerrainType[TerrainType];
            }

            if (DicTileByTerrainType.ContainsKey(TerrainType))
            {
                return DicTileByTerrainType[TerrainType];
            }

            return sprSpecialTile;
        }

        private static Vector2 GetBoardPosition(SorcererStreetMap Map, TerrainSorcererStreet Square)
        {
            return new Vector2(Square.WorldPosition.X / Map.TileSize.X, Square.WorldPosition.Y / Map.TileSize.Y);
        }

        private static Matrix GetBoardToWindow(SorcererStreetMap Map)
        {
            Vector2 FirstCorner = new Vector2(float.MaxValue);
            Vector2 LastCorner = new Vector2(float.MinValue);
            foreach (Area BoardArea in Map.ListArea)
            {
                foreach (TerrainSorcererStreet Square in BoardArea.ListTerrainInArea)
                {
                    Vector2 BoardPosition = GetBoardPosition(Map, Square);
                    FirstCorner = Vector2.Min(FirstCorner, BoardPosition);
                    LastCorner = Vector2.Max(LastCorner, BoardPosition);
                }
            }

            Vector2 BoardCenter = (FirstCorner + LastCorner) / 2f;
            Vector2 BoardSize = LastCorner - FirstCorner + Vector2.One;
            float BoardWidth = (BoardSize.X + BoardSize.Y) * SquareSize.X * (float)Math.Cos(MathHelper.PiOver4);
            float Ratio = Constants.Height / 720f;
            float Zoom = Ratio * Math.Min(1f, WindowWidth / BoardWidth);

            return Matrix.CreateTranslation(-BoardCenter.X, -BoardCenter.Y, 0f)
                * Matrix.CreateRotationZ(MathHelper.PiOver4)
                * Matrix.CreateScale(SquareSize.X * Zoom, SquareSize.Y * Zoom, 1f)
                * Matrix.CreateTranslation(WindowCenter.X * Ratio, WindowCenter.Y * Ratio, 0f);
        }
    }
}
