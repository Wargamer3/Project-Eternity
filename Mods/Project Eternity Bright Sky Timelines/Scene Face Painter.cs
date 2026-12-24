using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Shows the eyes and the mouths of the game's characters in the preview of the scene editor, as EditedScene plays them in the game: the World Name
    /// of a character gives the cfgs its texture animations come from, and the scene's "Face" keys play and stop them.
    /// </summary>
    public class SceneFacePainter : SceneModelPainter
    {
        private readonly Dictionary<string, SceneFace> DicFaceByModelName;

        public SceneFacePainter(CinematicPlayback Owner, GraphicsDevice Device)
            : base(Owner, Device)
        {
            DicFaceByModelName = new Dictionary<string, SceneFace>();
        }

        public override void Paint(string ModelName, List<string> ListMaterialName, float StoryFrame, double PageFrames, Dictionary<int, Texture2D> DicTextureByMaterial)
        {
            string WorldName = GetWorldName(ModelName);
            SceneFace ActiveFace;
            if (!DicFaceByModelName.TryGetValue(ModelName, out ActiveFace) || ActiveFace.WorldName != WorldName)
            {
                if (ActiveFace != null)
                {
                    ActiveFace.Release();
                }

                ActiveFace = new SceneFace(WorldName, CreateTextures(WorldName), ListMaterialName.ToArray());
                DicFaceByModelName[ModelName] = ActiveFace;
            }

            ActiveFace.PlayTo(Owner, ModelName, (int)StoryFrame, (int)PageFrames);
            Dictionary<int, Texture2D> DicFaceTexture = ActiveFace.GetTextures(Device);
            if (DicFaceTexture == null)
            {
                return;
            }

            foreach (KeyValuePair<int, Texture2D> FaceTexture in DicFaceTexture)
            {
                DicTextureByMaterial[FaceTexture.Key] = FaceTexture.Value;
            }
        }

        public override void Dispose()
        {
            foreach (SceneFace ActiveFace in DicFaceByModelName.Values)
            {
                ActiveFace.Release();
            }

            DicFaceByModelName.Clear();
        }

        private string GetWorldName(string ModelName)
        {
            foreach (SceneWorldModel WorldModel in Owner.PlayingRoute.ListWorldModel)
            {
                if (WorldModel.Name == ModelName)
                {
                    return WorldModel.WorldName;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// The texture animations of the cfgs a World Name lists, or null when it is not a character of the game or none has any.
        /// </summary>
        private static DungeonEventTextures CreateTextures(string WorldName)
        {
            DungeonEventTextures Textures = null;
            bool HasGroups = false;
            foreach (DungeonEventModel Definition in SceneCharacterDefinitions.GetSets(WorldName))
            {
                HasGroups |= Definition.ListTextureGroup.Count > 0;
                if (Textures == null)
                {
                    Textures = new DungeonEventTextures(Definition);
                }
                else
                {
                    Textures.AddEarlierConfig(Definition);
                }
            }

            if (!HasGroups)
            {
                return null;
            }

            return Textures;
        }
    }
}
