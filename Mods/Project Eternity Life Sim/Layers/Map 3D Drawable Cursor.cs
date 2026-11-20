using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Vehicle;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class Map3DDrawable
    {
        private void Create3DCursor()
        {
            ListEditorCursorFace.Clear();

            int X = (int)Map.CursorPositionVisible.X;
            int Y = (int)Map.CursorPositionVisible.Y;
            float ZTop = (Map.CursorPosition.Z + 1) * Map.LayerHeight + 0.3f;
            float ZBottom = Map.CursorPosition.Z * Map.LayerHeight + 0.3f;
            Terrain3D Cursor = new Terrain3D();
            Cursor.TerrainStyle = Terrain3D.TerrainStyles.Cube;
            Cursor.FrontFace = new DrawableTile();
            Cursor.FrontFace.TilesetIndex = 0;
            Cursor.FrontFace.Origin = new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y);
            Cursor.BackFace = new DrawableTile();
            Cursor.BackFace.TilesetIndex = 0;
            Cursor.BackFace.Origin = new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y);
            Cursor.LeftFace = new DrawableTile();
            Cursor.LeftFace.TilesetIndex = 0;
            Cursor.LeftFace.Origin = new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y);
            Cursor.RightFace = new DrawableTile();
            Cursor.RightFace.TilesetIndex = 0;
            Cursor.RightFace.Origin = new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y);

            ListEditorCursorFace = Cursor.CreateTile3D(0, Point.Zero,
                X, Y, ZTop, ZBottom, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, ZBottom, ZBottom, ZBottom, ZBottom, 0);
            ListEditorCursorFace.Add(Cursor.CreateTile3D(0, Point.Zero,
                X, Y, ZBottom, ZBottom, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, ZBottom, ZBottom, ZBottom, ZBottom, 0)[0]);
        }

        void EnsureCursorTexture()
        {
            if (sprCursor != null || Map.Content == null)
            {
                return;
            }

            sprCursor = Map.Content.Load<Texture2D>("Editors/Reticle");
            Map.sprCursor = sprCursor;
        }

        bool CursorHeight(float X, float Y, out float Z)
        {
            Z = 0f;
            HeightField Field;
            if (Map.Chunk == null)
            {
                Field = null;
            }
            else
            {
                Field = Map.Chunk.Heights;
            }
            if (Field == null)
            {
                return false;
            }

            float SlopeX;
            float SlopeY;
            return Field.Sample(X, Y, out Z, out SlopeX, out SlopeY);
        }

        void PlaceCursor(float X, float Y, float Z)
        {
            Terrain3D Marker = new Terrain3D();
            List<Tile3D> ListCursorTiles = Marker.CreateTile3D(0, Point.Zero,
                X, Y, Z, Z, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, Z, Z, Z, Z, 0);
            if (ListCursorTiles.Count > 0)
            {
                Cursor = ListCursorTiles[0];
            }
        }

        void RefreshCursor()
        {
            EnsureCursorTexture();
            if (Map.ActivePlatform != null || (Map.IsAPlatform && !Map.IsPlatformActive) || Map.IsServer || sprCursor == null || Map.TileSize.X <= 0 || Map.TileSize.Y <= 0)
            {
                return;
            }

            float MarkX = Map.CursorPositionVisible.X;
            float MarkY = Map.CursorPositionVisible.Y;
            float GroundZ;
            if (CursorHeight(MarkX + Map.TileSize.X * 0.5f, MarkY + Map.TileSize.Y * 0.5f, out GroundZ))
            {
                PlaceCursor(MarkX, MarkY, GroundZ + 0.3f);
                return;
            }

            if (Map.LayerManager == null || Map.LayerManager.ListLayer.Count == 0 || Map.MapSize.X <= 0 || Map.MapSize.Y <= 0)
            {
                return;
            }

            int Layer = (int)Map.CursorPosition.Z;
            if (Layer < 0 || Layer >= Map.LayerManager.ListLayer.Count)
            {
                Layer = 0;
            }

            int X = (int)System.Math.Floor(Map.CursorPositionVisible.X / Map.TileSize.X);
            int Y = (int)System.Math.Floor(Map.CursorPositionVisible.Y / Map.TileSize.Y);
            if (X < 0)
            {
                X = 0;
            }
            else if (X >= Map.MapSize.X)
            {
                X = Map.MapSize.X - 1;
            }

            if (Y < 0)
            {
                Y = 0;
            }
            else if (Y >= Map.MapSize.Y)
            {
                Y = Map.MapSize.Y - 1;
            }

            Terrain[,] ArrayGround = Map.LayerManager.ListLayer[Layer].ArrayTerrain;
            if (ArrayGround == null || X >= ArrayGround.GetLength(0) || Y >= ArrayGround.GetLength(1))
            {
                return;
            }

            float Z = ArrayGround[X, Y].WorldPosition.Z + 0.3f;
            DrawableTile ActiveTerrain = Map.LayerManager.ListLayer[Layer].ArrayTile[X, Y];
            Terrain3D ActiveTerrain3D = ActiveTerrain.Terrain3DInfo;
            if (ActiveTerrain3D == null)
            {
                return;
            }

            List<Tile3D> ListCursorTiles = ActiveTerrain3D.CreateTile3D(0, Point.Zero,
                Map.CursorPositionVisible.X, Map.CursorPositionVisible.Y, Z, Map.CursorPosition.Z + 0.3f, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, Z, Z, Z, Z, 0);
            if (ListCursorTiles.Count > 0)
            {
                Cursor = ListCursorTiles[0];
            }
        }

        private bool IsCursorHiddenByWall()
        {
            if (!Map.IsInsideMap(Map.CursorPosition))
            {
                return false;
            }

            int CursorX = (int)Map.CursorPosition.X / Map.TileSize.X;
            int CursorLayer = (int)Map.CursorPosition.Z;
            for (int Y = (int)Map.CursorPosition.Y / Map.TileSize.Y; Y < Map.MapSize.Y; ++Y)
            {
                if (CursorLayer < Map.LayerManager.ListLayer.Count && Map.LayerManager.ListLayer[CursorLayer].ArrayTerrain[CursorX, Y].TerrainTypeIndex == UnitStats.TerrainWallIndex)
                {
                    return true;
                }
                ++CursorLayer;
            }

            return false;
        }

        public Point GetVisiblePosition(Vector3 Position)
        {
            Point BaseMenuPosition;

            Vector3 Visible3DPosition = new Vector3(Position.X, Position.Y, Position.Z);

            if (Map.ActivePlatform != null)
            {
                Visible3DPosition = new Vector3(Map.ActivePlatform.Map.CursorTerrain.WorldPosition.X, Map.ActivePlatform.Map.CursorTerrain.WorldPosition.Z, Map.ActivePlatform.Map.CursorTerrain.WorldPosition.Y);
            }

            Vector3 Position2D = GameScreen.GraphicsDevice.Viewport.Project(Visible3DPosition, PolygonEffect.Projection, PolygonEffect.View, Matrix.Identity);

            BaseMenuPosition.X = (int)Position2D.X;
            BaseMenuPosition.Y = (int)Position2D.Y;

            return BaseMenuPosition;
        }

        public Vector3 Get3DPositionFromMouse(int MouseX, int MouseY)
        {
            Vector3 NearPoint = new Vector3(MouseX, MouseY, 0);
            Vector3 FarPoint = new Vector3(MouseX, MouseY, 1);

            NearPoint = WorldAnchor.Absolute(GameScreen.GraphicsDevice.Viewport.Unproject(NearPoint, Camera.Projection, Camera.View, Matrix.Identity));
            FarPoint = WorldAnchor.Absolute(GameScreen.GraphicsDevice.Viewport.Unproject(FarPoint, Camera.Projection, Camera.View, Matrix.Identity));

            Vector3 Direction = FarPoint - NearPoint;
            Direction.Normalize();

            Ray MouseRay = new Ray(NearPoint, Direction);

            Tile3D FoundTile = null;
            float NearestDistance = 0f;
            foreach (Tile3D ActiveTile in ListAllTile)
            {
                float? checkIntersectDistance = MouseRay.Intersects(ActiveTile.CollisionBox);

                if (checkIntersectDistance != null)
                {
                    if (checkIntersectDistance.Value < NearestDistance || NearestDistance == 0)
                    {
                        NearestDistance = checkIntersectDistance.Value;
                        FoundTile = ActiveTile;
                    }
                }
            }

            if (FoundTile != null)
            {
                return FoundTile.CollisionBox.Min;
            }

            return Vector3.Zero;
        }

        public void AddDrawablePoints(List<MovementAlgorithmTile> ListPoint, Color PointColor)
        {
            List<Tile3D> ListDrawablePoint3D = new List<Tile3D>(ListPoint.Count);

            foreach (MovementAlgorithmTile ActivePoint in ListPoint)
            {
                ListDrawableArrowPerColor.Add(Map.CreateTile3D(0, ActivePoint.WorldPosition, Point.Zero, ActivePoint.Owner.TileSize, ActivePoint.Owner.TileSize, 0));
            }

            DicDrawablePointPerColor.Add(new Vector4(PointColor.R / 255f, PointColor.G / 255f, PointColor.B / 255f, PointColor.A / 255f), ListDrawablePoint3D);
        }

        public void AddDrawablePath(List<MovementAlgorithmTile> ListPoint)
        {
            for (int P = 1; P < ListPoint.Count; P++)
            {
                MovementAlgorithmTile ActivePoint = ListPoint[P];
                MovementAlgorithmTile Previous = ListPoint[P - 1];
                MovementAlgorithmTile Next = null;
                if (P + 1 < ListPoint.Count)
                {
                    Next = ListPoint[P + 1];
                }

                ListDrawableArrowPerColor.Add(Map.CreateTile3D(0, ActivePoint.WorldPosition, MovementAlgorithm.GetMovementArrowTextureOffset(Previous, ActivePoint, Next), ActivePoint.Owner.TileSize, ActivePoint.Owner.TileSize, 0));
            }
        }

        public void AddDamageNumber(string Damage, Vector3 Position)
        {
            DicDamageNumberByPosition.Add(Damage, Position);
        }

        public void Reset()
        {
            CreateMap(Map, Map.LayerManager);
        }

        public void CursorMoved()
        {
            FilterTerrainObscuringUnits();
        }

        public void UnitMoved(int PlayerIndex)
        {
        }

        public void UnitKilled(int PlayerIndex)
        {
        }

    }
}
