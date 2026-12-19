using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The maps of the glows a ship's paint shows, the PNG files the Fatal Inertia Explorer writes in an Effect Layers folder beside the ship types,
    /// built by Content.mgcb, by file name without the extension, as ShipEffectLayerSettings names them. The content manager owns the textures.
    /// </summary>
    public class ShipEffectLayerMaps
    {
        public const string EffectLayerFolder = "Effect Layers";

        private readonly Dictionary<string, Texture2D> DicMapByName;

        private ShipEffectLayerMaps(ContentManager Content, string FolderPath)
        {
            DicMapByName = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            foreach (string MapPath in Directory.GetFiles("Content/" + FolderPath, "*.xnb"))
            {
                string MapName = Path.GetFileNameWithoutExtension(MapPath);
                DicMapByName.Add(MapName, Content.Load<Texture2D>(FolderPath + "/" + MapName));
            }
        }

        /// <summary>
        /// The maps of the content folder, such as Racing/Ships/Effect Layers, or null when the folder is missing.
        /// </summary>
        public static ShipEffectLayerMaps Load(ContentManager Content, string FolderPath)
        {
            if (!Directory.Exists("Content/" + FolderPath))
            {
                return null;
            }

            return new ShipEffectLayerMaps(Content, FolderPath);
        }

        /// <summary>
        /// Null when the folder has no map of the name.
        /// </summary>
        public Texture2D GetMap(string MapName)
        {
            Texture2D FoundMap;
            DicMapByName.TryGetValue(MapName, out FoundMap);
            return FoundMap;
        }
    }
}
