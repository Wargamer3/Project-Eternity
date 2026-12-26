using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The board of a match, for a scene that films it as it is, with its weather and its pieces. One unit of the scene is one square of the board.
    /// </summary>
    public sealed class BoardSceneWorld : ICinematicWorld
    {
        // In squares.
        private const float ClosestVisibleDistance = 0.15f;
        private const float FarthestVisibleDistance = 1000f;

        private readonly SorcererStreetMap Map;
        public readonly Camera3D SceneCamera;

        public Matrix View
        {
            get
            {
                Matrix SceneView = Map.Camera3D.View;
                SceneView.Translation /= Map.TileSize.X;
                return SceneView;
            }
        }

        public Matrix Projection
        {
            get
            {
                return Matrix.CreateScale(Map.TileSize.X) * Map.Camera3D.Projection;
            }
        }

        public float NearPlane
        {
            get
            {
                return ClosestVisibleDistance;
            }
        }

        public float FarPlane
        {
            get
            {
                return FarthestVisibleDistance;
            }
        }

        public BoardSceneWorld(SorcererStreetMap Map)
        {
            this.Map = Map;
            SceneCamera = new DefaultCamera(GameScreen.GraphicsDevice);
            ShowThroughLens(Map.Camera3D.View, Map.Camera3D.Projection);
        }

        // The pieces of a match belong to the match: a scene brings its own characters.
        public CinematicWorldCharacter GetCharacter(string CharacterName)
        {
            return null;
        }

        public void Draw(CustomSpriteBatch g, Matrix LensView, Matrix LensProjection, List<CinematicWorldCharacter> ListLentCharacter)
        {
            Matrix BoardView = LensView;
            BoardView.Translation *= Map.TileSize.X;
            // Only the distances of a lens are in squares.
            Matrix BoardProjection = LensProjection;
            BoardProjection.M43 *= Map.TileSize.X;
            ShowThroughLens(BoardView, BoardProjection);

            g.GraphicsDevice.Clear(Color.Black);
            g.Begin();
            Map.DrawBoard(g);
            g.End();
        }

        private void ShowThroughLens(Matrix BoardView, Matrix BoardProjection)
        {
            SceneCamera.View = BoardView;
            SceneCamera.Projection = BoardProjection;
            SceneCamera.CameraRotation = Matrix.Invert(BoardView);
            SceneCamera.CameraPosition3D = SceneCamera.CameraRotation.Translation;
            SceneCamera.CameraRotation.Translation = Vector3.Zero;
            SceneCamera.LookAtTarget = SceneCamera.CameraPosition3D + SceneCamera.CameraRotation.Forward;
        }
    }
}
