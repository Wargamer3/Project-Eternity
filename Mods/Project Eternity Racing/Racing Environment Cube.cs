using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A cube the ships' paint reflects, built from a folder of six faces, FacePosX.png to FaceNegZ.png in Unreal's axes, as the Fatal Inertia
    /// Explorer writes them: the paint's own beside the ship types, and each map's, its WorldInfo's FI_EnvironmentMapTexture, in
    /// Racing/Scenery/Environments under the map's scenery name. As the original, a map's cube takes the place of the paint's own.
    /// The faces keep their alpha, which brightens the reflection, so Content.mgcb builds them without premultiplied alpha.
    /// The content manager owns the faces; the caller owns the cube.
    /// </summary>
    public static class RacingEnvironmentCube
    {
        public const string SceneryEnvironmentFolder = "Racing/Scenery/Environments/";

        private static readonly string[] ArrayFaceName = { "FacePosX", "FaceNegX", "FacePosY", "FaceNegY", "FacePosZ", "FaceNegZ" };
        private static readonly CubeMapFace[] ArrayFace = { CubeMapFace.PositiveX, CubeMapFace.NegativeX, CubeMapFace.PositiveY, CubeMapFace.NegativeY,
            CubeMapFace.PositiveZ, CubeMapFace.NegativeZ };

        /// <param name="FolderPath">The folder in Content, such as Racing/Ships/Environment.</param>
        public static TextureCube Load(GraphicsDevice CubeGraphicsDevice, ContentManager Content, string FolderPath)
        {
            TextureCube LoadedCube = null;
            for (int F = 0; F < ArrayFaceName.Length; F++)
            {
                Texture2D FaceTexture = Content.Load<Texture2D>(FolderPath + "/" + ArrayFaceName[F]);
                if (LoadedCube == null)
                {
                    LoadedCube = new TextureCube(CubeGraphicsDevice, FaceTexture.Width, false, SurfaceFormat.Color);
                }

                Color[] ArrayPixel = new Color[FaceTexture.Width * FaceTexture.Height];
                FaceTexture.GetData(ArrayPixel);
                LoadedCube.SetData(ArrayFace[F], ArrayPixel);
            }

            return LoadedCube;
        }

        /// <summary>
        /// The cube of the map whose scenery file is given, such as Content/Racing/Scenery/Asia Morning.glb, or null when the map gives none.
        /// </summary>
        public static TextureCube LoadSceneryCube(GraphicsDevice CubeGraphicsDevice, ContentManager Content, string SceneryFilePath)
        {
            string FolderPath = SceneryEnvironmentFolder + Path.GetFileNameWithoutExtension(SceneryFilePath);
            if (!Directory.Exists("Content/" + FolderPath))
            {
                return null;
            }

            return Load(CubeGraphicsDevice, Content, FolderPath);
        }
    }
}
