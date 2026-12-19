using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A set of the garage's emblems, as the original's FIDecalSet data stores: its name and its emblems' textures, relative to Content, numbered
    /// Emblem0, Emblem1 and on. The textures are the decals a craft's front wears; the emblem menu shows them in their tiles.
    /// </summary>
    public class RacingEmblemSet
    {
        public readonly string Name;
        public readonly List<string> ListEmblemPath;

        public RacingEmblemSet(string Name, Dictionary<string, string> DicEmblemPathByField)
        {
            this.Name = Name;

            ListEmblemPath = new List<string>();
            for (int E = 0; DicEmblemPathByField.ContainsKey("Emblem" + E); ++E)
            {
                ListEmblemPath.Add(DicEmblemPathByField["Emblem" + E]);
            }
        }

        /// <summary>
        /// Loads the emblems' textures, as the set's tiles show them.
        /// </summary>
        public List<Texture2D> LoadEmblems(ContentManager Content)
        {
            List<Texture2D> ListEmblem = new List<Texture2D>();
            foreach (string EmblemPath in ListEmblemPath)
            {
                ListEmblem.Add(Content.Load<Texture2D>(EmblemPath));
            }

            return ListEmblem;
        }
    }
}
