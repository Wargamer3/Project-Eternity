using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The map's texture scrolls (TEX_SCROLL_DATA in the map pack's texanime.cfg), run as BtTexAnime.TexAnime(3) runs them each frame before the
    /// dungeon draws its map: every scroll group copies its picture onto the picture the parts wear, shifted by its scroll and wrapped, then moves
    /// the scroll on. The water of the cave (d01b10, one texel a tick to the side) and of the forest (d02b16, one a tick down) flows this way.
    /// The Dark Cloud Explorer writes a part's groups into the root extras of its glTF (dcTextureScroll: the game's coordinates, counted from the
    /// bottom of each picture, and glTF texture indices, a source with "sourceOriginal" being the destination's own pixels as loaded).
    /// A picture several parts wear is drawn once for all of them, by the first group that names it, so that their water stays together. The parts
    /// stay loaded for every floor, and so do their scrolls.
    /// </summary>
    public class DungeonMapTextures
    {
        public const string ExtrasName = "dcTextureScroll";

        private const char MaterialCodeSeparator = '@';

        private readonly Dictionary<string, MonsterPicture> DicPictureByName;
        private readonly Dictionary<string, MonsterTextureCanvas> DicCanvasByName;
        private readonly Dictionary<string, MonsterTextureAnimator> DicAnimatorByKey;
        private readonly List<MonsterTextureAnimator> ListAnimator;
        private readonly List<Animated3DModel> ListModel;
        private readonly List<Dictionary<int, string>> ListPictureNameByMaterial;
        private readonly List<Dictionary<int, Texture2D>> ListTextureByMaterial;
        private readonly DetailedTextures LargerTextures;
        private readonly List<MonsterTextureStroke> ListStroke;
        private readonly List<MonsterTextureStroke> ListGroupStroke;
        private readonly List<MonsterTextureStroke> ListLastStroke;

        public DungeonMapTextures()
        {
            DicPictureByName = new Dictionary<string, MonsterPicture>();
            DicCanvasByName = new Dictionary<string, MonsterTextureCanvas>();
            DicAnimatorByKey = new Dictionary<string, MonsterTextureAnimator>();
            ListAnimator = new List<MonsterTextureAnimator>();
            ListModel = new List<Animated3DModel>();
            ListPictureNameByMaterial = new List<Dictionary<int, string>>();
            ListTextureByMaterial = new List<Dictionary<int, Texture2D>>();
            LargerTextures = new DetailedTextures();
            ListStroke = new List<MonsterTextureStroke>();
            ListGroupStroke = new List<MonsterTextureStroke>();
            ListLastStroke = new List<MonsterTextureStroke>();
        }

        /// <summary>
        /// The number of pictures the scrolls draw on.
        /// </summary>
        public int CanvasCount
        {
            get
            {
                return DicCanvasByName.Count;
            }
        }

        /// <summary>
        /// A part model just read from Root: its scroll groups join the map's (a group another part already brought is not run twice), and the
        /// materials wearing a picture they draw on are given that picture's texture once it is drawn.
        /// </summary>
        public void Add(GraphicsDevice g, Animated3DModel Model, ModelRoot Root)
        {
            if (Model == null || Root == null)
            {
                return;
            }

            Dictionary<int, Texture2D> DicTexture = LargerTextures.GetTextures(g, Root);
            if (DicTexture.Count > 0)
            {
                Model.SetMaterialTextures(DicTexture);
            }

            List<MonsterTextureGroup> ListGroup = ReadScrollGroups(Root);
            if (ListGroup.Count == 0)
            {
                return;
            }

            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                string Key = GetGroupKey(ActiveGroup);
                if (!DicAnimatorByKey.ContainsKey(Key))
                {
                    List<MonsterTextureGroup> ListOwnGroup = new List<MonsterTextureGroup>();
                    ListOwnGroup.Add(ActiveGroup);
                    MonsterTextureAnimator NewAnimator = new MonsterTextureAnimator(ListOwnGroup);
                    DicAnimatorByKey.Add(Key, NewAnimator);
                    ListAnimator.Add(NewAnimator);
                }
            }

            LoadPictures(g, Root, ListGroup);

            Dictionary<int, string> DicPictureName = new Dictionary<int, string>();
            for (int M = 0; M < Root.LogicalMaterials.Count; ++M)
            {
                string PictureName = GetTextureName(Root, GetBaseColorTexture(Root.LogicalMaterials[M]));
                if (DicCanvasByName.ContainsKey(PictureName))
                {
                    DicPictureName.Add(M, PictureName);
                    DicTexture.Remove(M);
                }
            }

            if (DicPictureName.Count == 0)
            {
                return;
            }

            ListModel.Add(Model);
            ListPictureNameByMaterial.Add(DicPictureName);
            ListTextureByMaterial.Add(DicTexture);
            Model.SetMaterialTextures(DicTexture);
            ListLastStroke.Clear();
        }

        /// <summary>
        /// One tick of TexAnime: each group applies and moves its records, then the pictures they drew on are drawn again from their own pixels
        /// and sent to their textures. Nothing is redone when the records and their scrolls are the ones of the last tick.
        /// </summary>
        public void Step(GraphicsDevice g)
        {
            ListStroke.Clear();
            foreach (MonsterTextureAnimator ActiveAnimator in ListAnimator)
            {
                ActiveAnimator.Step(ListGroupStroke);
                ListStroke.AddRange(ListGroupStroke);
            }

            if (DungeonMonsterTextures.HasSameStrokes(ListStroke, ListLastStroke))
            {
                return;
            }

            ListLastStroke.Clear();
            ListLastStroke.AddRange(ListStroke);

            foreach (MonsterTextureCanvas ActiveCanvas in DicCanvasByName.Values)
            {
                ActiveCanvas.IsPainted = false;
            }

            foreach (MonsterTextureStroke ActiveStroke in ListStroke)
            {
                MonsterTextureCanvas ActiveCanvas;
                MonsterPicture SourcePicture;
                if (!DicCanvasByName.TryGetValue(ActiveStroke.Frame.DestinationName, out ActiveCanvas)
                    || !DicPictureByName.TryGetValue(ActiveStroke.Frame.SourceName, out SourcePicture))
                {
                    continue;
                }

                if (!ActiveCanvas.IsPainted)
                {
                    ActiveCanvas.BeginPaint();
                }

                ActiveCanvas.AddDrawnArea(DungeonMonsterTextures.Apply(SourcePicture, ActiveCanvas.ArrayPixel, ActiveCanvas.BasePicture.Width,
                    ActiveCanvas.BasePicture.Height, ActiveStroke));
            }

            foreach (MonsterTextureCanvas ActiveCanvas in DicCanvasByName.Values)
            {
                if (ActiveCanvas.IsPainted)
                {
                    ActiveCanvas.Upload(g);
                }
            }

            for (int M = 0; M < ListModel.Count; ++M)
            {
                Dictionary<int, Texture2D> DicTexture = ListTextureByMaterial[M];
                foreach (KeyValuePair<int, string> ActivePicture in ListPictureNameByMaterial[M])
                {
                    DicTexture.Remove(ActivePicture.Key);
                    MonsterTextureCanvas ActiveCanvas = DicCanvasByName[ActivePicture.Value];
                    if (ActiveCanvas.IsPainted && ActiveCanvas.Texture != null)
                    {
                        DicTexture.Add(ActivePicture.Key, ActiveCanvas.Texture);
                    }
                }
            }
        }

        /// <summary>
        /// The parts wear their own textures again and every picture and scroll is let go (the screen frees the part models after this).
        /// </summary>
        public void Clear()
        {
            foreach (Animated3DModel ActiveModel in ListModel)
            {
                ActiveModel.SetMaterialTextures(null);
            }

            foreach (MonsterTextureCanvas ActiveCanvas in DicCanvasByName.Values)
            {
                if (ActiveCanvas.Texture != null)
                {
                    ActiveCanvas.Texture.Dispose();
                    ActiveCanvas.Texture = null;
                }
            }

            LargerTextures.Clear();
            DicPictureByName.Clear();
            DicCanvasByName.Clear();
            DicAnimatorByKey.Clear();
            ListAnimator.Clear();
            ListModel.Clear();
            ListPictureNameByMaterial.Clear();
            ListTextureByMaterial.Clear();
            ListStroke.Clear();
            ListLastStroke.Clear();
        }

        /// <summary>
        /// The scroll groups of a part's glTF, each on from the start (the explorer writes only the groups the cfg turns on), their records named
        /// after the pictures they read and draw on. A record whose texture has no name leaves its group out.
        /// </summary>
        public static List<MonsterTextureGroup> ReadScrollGroups(ModelRoot Root)
        {
            List<MonsterTextureGroup> ListGroup = new List<MonsterTextureGroup>();
            JsonObject RootExtras = Root.Extras as JsonObject;
            if (RootExtras == null)
            {
                return ListGroup;
            }

            JsonObject Scroll = RootExtras[ExtrasName] as JsonObject;
            if (Scroll == null)
            {
                return ListGroup;
            }

            JsonArray ArrayGroup = Scroll["groups"] as JsonArray;
            if (ArrayGroup == null)
            {
                return ListGroup;
            }

            foreach (JsonNode GroupNode in ArrayGroup)
            {
                JsonObject GroupObject = GroupNode as JsonObject;
                if (GroupObject == null)
                {
                    continue;
                }

                JsonArray ArrayRecord = GroupObject["records"] as JsonArray;
                if (ArrayRecord == null || ArrayRecord.Count == 0)
                {
                    continue;
                }

                MonsterTextureGroup NewGroup = new MonsterTextureGroup(0);
                NewGroup.IsEnabled = true;
                bool IsComplete = true;
                foreach (JsonNode RecordNode in ArrayRecord)
                {
                    JsonObject Record = RecordNode as JsonObject;
                    if (Record == null)
                    {
                        IsComplete = false;
                        break;
                    }

                    MonsterTextureFrame NewFrame = ReadScrollRecord(Root, Record);
                    if (NewFrame.SourceName.Length == 0 || NewFrame.DestinationName.Length == 0)
                    {
                        IsComplete = false;
                        break;
                    }

                    NewGroup.ListFrame.Add(NewFrame);
                }

                if (IsComplete)
                {
                    ListGroup.Add(NewGroup);
                }
            }

            return ListGroup;
        }

        /// <summary>
        /// The name a texture of Root goes by: the name of the first material wearing it, its codes after '@' left out (d02b16@nozw is d02b16),
        /// else its image's name; empty for none.
        /// </summary>
        public static string GetTextureName(ModelRoot Root, int TextureIndex)
        {
            if (TextureIndex < 0 || TextureIndex >= Root.LogicalTextures.Count)
            {
                return string.Empty;
            }

            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                if (GetBaseColorTexture(ActiveMaterial) == TextureIndex && !string.IsNullOrEmpty(ActiveMaterial.Name))
                {
                    int CodeStart = ActiveMaterial.Name.IndexOf(MaterialCodeSeparator);
                    if (CodeStart < 0)
                    {
                        return ActiveMaterial.Name;
                    }

                    return ActiveMaterial.Name.Substring(0, CodeStart);
                }
            }

            Image PrimaryImage = Root.LogicalTextures[TextureIndex].PrimaryImage;
            if (PrimaryImage != null && !string.IsNullOrEmpty(PrimaryImage.Name))
            {
                return PrimaryImage.Name;
            }

            return string.Empty;
        }

        /// <summary>
        /// The texture a material's base colour reads, or -1.
        /// </summary>
        public static int GetBaseColorTexture(Material ActiveMaterial)
        {
            MaterialChannel? BaseColor = ActiveMaterial.FindChannel("BaseColor");
            if (!BaseColor.HasValue || BaseColor.Value.Texture == null)
            {
                return -1;
            }

            return BaseColor.Value.Texture.LogicalIndex;
        }

        private static MonsterTextureFrame ReadScrollRecord(ModelRoot Root, JsonObject Record)
        {
            MonsterTextureFrame NewFrame = new MonsterTextureFrame();
            NewFrame.Kind = MonsterTextureFrame.FrameKinds.Scroll;
            NewFrame.SourceName = GetTextureName(Root, (int)ReadNumber(Record, "source", -1f));
            NewFrame.SourceX = (int)ReadNumber(Record, "sourceX", 0f);
            NewFrame.SourceY = (int)ReadNumber(Record, "sourceY", 0f);
            NewFrame.Width = (int)ReadNumber(Record, "width", 0f);
            NewFrame.Height = (int)ReadNumber(Record, "height", 0f);
            NewFrame.DestinationName = GetTextureName(Root, (int)ReadNumber(Record, "destination", -1f));
            NewFrame.DestinationX = (int)ReadNumber(Record, "destinationX", 0f);
            NewFrame.DestinationY = (int)ReadNumber(Record, "destinationY", 0f);
            NewFrame.ScrollStepX = ReadNumber(Record, "stepX", 0f);
            NewFrame.ScrollStepY = ReadNumber(Record, "stepY", 0f);
            NewFrame.Duration = (int)ReadNumber(Record, "duration", 0f);
            NewFrame.LinkedGroup = MonsterTextureFrame.NoLinkedGroup;
            return NewFrame;
        }

        private static float ReadNumber(JsonObject Record, string Name, float DefaultValue)
        {
            JsonValue Value = Record[Name] as JsonValue;
            if (Value == null)
            {
                return DefaultValue;
            }

            float FloatValue;
            if (Value.TryGetValue(out FloatValue))
            {
                return FloatValue;
            }

            int IntegerValue;
            if (Value.TryGetValue(out IntegerValue))
            {
                return IntegerValue;
            }

            double DoubleValue;
            if (Value.TryGetValue(out DoubleValue))
            {
                return (float)DoubleValue;
            }

            return DefaultValue;
        }

        /// <summary>
        /// What makes two parts' groups the same group of the map pack: their records, value for value.
        /// </summary>
        private static string GetGroupKey(MonsterTextureGroup ActiveGroup)
        {
            string Key = string.Empty;
            foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
            {
                Key += ActiveFrame.SourceName + "," + ActiveFrame.SourceX + "," + ActiveFrame.SourceY + "," + ActiveFrame.Width + "," + ActiveFrame.Height
                    + "," + ActiveFrame.DestinationName + "," + ActiveFrame.DestinationX + "," + ActiveFrame.DestinationY + "," + ActiveFrame.ScrollStepX
                    + "," + ActiveFrame.ScrollStepY + "," + ActiveFrame.Duration + ";";
            }

            return Key;
        }

        /// <summary>
        /// The pictures the groups read and draw on, from Root's images, and a canvas for each picture drawn on; those already loaded are kept.
        /// </summary>
        private void LoadPictures(GraphicsDevice g, ModelRoot Root, List<MonsterTextureGroup> ListGroup)
        {
            for (int T = 0; T < Root.LogicalTextures.Count; ++T)
            {
                string PictureName = GetTextureName(Root, T);
                if (PictureName.Length == 0 || DicPictureByName.ContainsKey(PictureName) || !IsPictureUsed(ListGroup, PictureName))
                {
                    continue;
                }

                Image PrimaryImage = Root.LogicalTextures[T].PrimaryImage;
                if (PrimaryImage == null)
                {
                    continue;
                }

                Stream PictureStream = PrimaryImage.Content.Open();
                MonsterPicture LoadedPicture = MonsterPicture.Load(g, PictureStream);
                PictureStream.Close();
                DicPictureByName.Add(PictureName, LoadedPicture);
            }

            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                {
                    MonsterPicture BasePicture;
                    if (!DicCanvasByName.ContainsKey(ActiveFrame.DestinationName) && DicPictureByName.TryGetValue(ActiveFrame.DestinationName, out BasePicture))
                    {
                        DicCanvasByName.Add(ActiveFrame.DestinationName, new MonsterTextureCanvas(ActiveFrame.DestinationName, BasePicture, new List<int>()));
                    }
                }
            }
        }

        private static bool IsPictureUsed(List<MonsterTextureGroup> ListGroup, string PictureName)
        {
            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                {
                    if (ActiveFrame.SourceName == PictureName || ActiveFrame.DestinationName == PictureName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
