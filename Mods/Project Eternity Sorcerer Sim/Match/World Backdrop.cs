using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;
using ProjectEternity.GameScreens.LifeSimScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The scenery of a board that stands in a world: the world itself, seen from the camera of the board.
    /// </summary>
    public sealed class WorldBackdrop : AnimationBackground
    {
        private const string BackdropType = "World";

        private readonly NavMapGameManager MapManager;
        private readonly PlayerOverseer Viewer;
        private readonly SorcererStreetMap Board;
        private readonly BoardPlace Place;
        private readonly Structure BoardStructure;
        // The length of the world that a unit of the board covers.
        private readonly float Scale;
        // In the space of the world.
        private readonly Vector3 BoardCenter;
        // Null once the camera is where the board is played.
        private BoardApproach Approach;
        // Until then the world shows its own model of the board, because nothing could hide the tiles behind the walls.
        private bool IsWorldDepthReady;

        public WorldBackdrop(NavMapGameManager MapManager, PlayerOverseer Viewer, SorcererStreetMap Board, BoardPlace Place)
            : base(BackdropType, string.Empty, Board.Content, GameScreen.GraphicsDevice)
        {
            this.MapManager = MapManager;
            this.Viewer = Viewer;
            this.Board = Board;
            this.Place = Place;
            BoardStructure = Place.GetStructure();
            Scale = Place.TileLength / Board.TileSize.X;
            Vector3 HalfBoardSize = new Vector3(Board.MapSize.X * Place.TileLength / 2f, 0f, Board.MapSize.Y * Place.TileLength / 2f);
            BoardCenter = new Vector3(Place.Position.X, Place.Position.Z, Place.Position.Y) + HalfBoardSize;
            WorldAnchor.Push(MapManager.ViewChunk(Viewer));
            Approach = new BoardApproach(Viewer.Camera, Place, Scale);
            WorldAnchor.Pop();
        }

        // It belongs to the running match only.
        public override void Save(BinaryWriter BW)
        {
        }

        public override void Update(GameTime gameTime)
        {
            // The world waits for the end of the match, but its water and its clouds keep moving.
            float ElapsedSeconds = Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds);
            PlacedBoxDraw.Update(GameScreen.GraphicsDevice, gameTime);
            WaterDraw.AdvanceClock(ElapsedSeconds);
            SkyDraw.Advance(ElapsedSeconds);
            if (Approach == null || !IsWorldDepthReady)
            {
                return;
            }

            Approach.Update(gameTime);
            if (Approach.IsOver())
            {
                Approach = null;
                Board.Camera3DOverride = null;
            }
        }

        public override void Draw(CustomSpriteBatch g, int ScreenWidth, int ScreenHeight)
        {
            if (Approach != null)
            {
                // The board is drawn right after the world, with the same camera.
                Board.Camera3DOverride = Approach.GetCamera(g.GraphicsDevice, Board.Camera3D);
            }

            Camera3D BoardCamera = Board.Camera3D;
            if (Board.Camera3DOverride != null)
            {
                BoardCamera = Board.Camera3DOverride;
            }

            WorldAnchor.Push(MapManager.ViewChunk(Viewer));
            WorldBackdropCamera WorldCamera = new WorldBackdropCamera(g.GraphicsDevice, BoardCamera, Place, BoardCenter, Scale);
            g.Begin();
            MapManager.DrawChunks(g, WorldCamera, null, null, Viewer.Session);
            g.End();
            if (!IsWorldDepthReady)
            {
                IsWorldDepthReady = TownMass.PrepareViewDepth(g.GraphicsDevice, BoardStructure);
            }

            if (IsWorldDepthReady)
            {
                // What the world has in front of a tile hides it.
                g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
                TownMass.DrawViewDepth(g.GraphicsDevice, WorldCamera.View, WorldCamera.Projection, BoardStructure);
            }
            else
            {
                g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 0f, 0);
            }

            WorldAnchor.Pop();
        }

        public override void Draw3D(Camera3D Camera, Matrix World)
        {
        }
    }
}
