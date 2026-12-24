using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A picture of a monster's pack as its texture animations read it: RGBA with premultiplied alpha, rows top down as the GS stores them.
    /// </summary>
    public class MonsterPicture
    {
        public const int BytesPerPixel = 4;

        public readonly int Width;
        public readonly int Height;
        public readonly byte[] ArrayPixel;

        public MonsterPicture(int Width, int Height, byte[] ArrayPixel)
        {
            this.Width = Width;
            this.Height = Height;
            this.ArrayPixel = ArrayPixel;
        }

        /// <summary>
        /// The PNG file the import wrote, or null when it is missing.
        /// </summary>
        public static MonsterPicture Load(GraphicsDevice g, string PicturePath)
        {
            if (!File.Exists(PicturePath))
            {
                return null;
            }

            FileStream PictureStream = new FileStream(PicturePath, FileMode.Open, FileAccess.Read);
            MonsterPicture LoadedPicture = Load(g, PictureStream);
            PictureStream.Close();
            return LoadedPicture;
        }

        /// <summary>
        /// A PNG read from a stream, such as an image of a glTF.
        /// </summary>
        public static MonsterPicture Load(GraphicsDevice g, Stream PictureStream)
        {
            Texture2D PictureTexture = Texture2D.FromStream(g, PictureStream);
            byte[] ArrayPixel = new byte[PictureTexture.Width * PictureTexture.Height * BytesPerPixel];
            PictureTexture.GetData(ArrayPixel);
            MonsterPicture LoadedPicture = new MonsterPicture(PictureTexture.Width, PictureTexture.Height, ArrayPixel);
            PictureTexture.Dispose();

            for (int P = 0; P < ArrayPixel.Length; P += BytesPerPixel)
            {
                int Alpha = ArrayPixel[P + 3];
                ArrayPixel[P] = (byte)((ArrayPixel[P] * Alpha + 127) / 255);
                ArrayPixel[P + 1] = (byte)((ArrayPixel[P + 1] * Alpha + 127) / 255);
                ArrayPixel[P + 2] = (byte)((ArrayPixel[P + 2] * Alpha + 127) / 255);
            }

            return LoadedPicture;
        }
    }

    /// <summary>
    /// A picture a monster's model wears that its texture animations draw on: the monster's own copy of its pixels and of the mip levels under
    /// them, the area that differs from the pack's picture, and its texture, made the first time a record draws on it. Only the area records
    /// drew on this tick or the last is put back, drawn on, averaged into the levels and sent to the texture.
    /// </summary>
    public class MonsterTextureCanvas
    {
        public readonly string Name;
        public readonly MonsterPicture BasePicture;
        public readonly List<int> ListMaterialIndex;
        public readonly byte[] ArrayPixel;
        public Texture2D Texture;
        public bool IsPainted;

        /// <summary>
        /// The mip levels under the pixels, each half the one above down to one texel, with their sizes.
        /// </summary>
        private readonly List<byte[]> ListLevel;
        private readonly List<Point> ListLevelSize;
        private readonly byte[] ArrayUpload;

        /// <summary>
        /// Where the pixels differ from the pack's picture, and what this paint must send: that area as it was before the paint, then
        /// everything drawn.
        /// </summary>
        private Rectangle DirtyArea;
        private Rectangle PaintArea;

        public MonsterTextureCanvas(string Name, MonsterPicture BasePicture, List<int> ListMaterialIndex)
        {
            this.Name = Name;
            this.BasePicture = BasePicture;
            this.ListMaterialIndex = ListMaterialIndex;
            ArrayPixel = new byte[BasePicture.ArrayPixel.Length];
            Array.Copy(BasePicture.ArrayPixel, ArrayPixel, ArrayPixel.Length);
            ArrayUpload = new byte[BasePicture.ArrayPixel.Length];
            ListLevel = new List<byte[]>();
            ListLevelSize = new List<Point>();
            int LevelWidth = BasePicture.Width;
            int LevelHeight = BasePicture.Height;
            while (LevelWidth > 1 || LevelHeight > 1)
            {
                LevelWidth = Math.Max(1, LevelWidth / 2);
                LevelHeight = Math.Max(1, LevelHeight / 2);
                ListLevel.Add(new byte[LevelWidth * LevelHeight * MonsterPicture.BytesPerPixel]);
                ListLevelSize.Add(new Point(LevelWidth, LevelHeight));
            }

            BuildLevels(new Rectangle(0, 0, BasePicture.Width, BasePicture.Height));
            Texture = null;
            IsPainted = false;
            DirtyArea = Rectangle.Empty;
            PaintArea = Rectangle.Empty;
        }

        /// <summary>
        /// The pixels records drew on last are the pack's again.
        /// </summary>
        public void BeginPaint()
        {
            int RowLength = DirtyArea.Width * MonsterPicture.BytesPerPixel;
            for (int Y = DirtyArea.Top; Y < DirtyArea.Bottom; ++Y)
            {
                int Start = (Y * BasePicture.Width + DirtyArea.Left) * MonsterPicture.BytesPerPixel;
                Array.Copy(BasePicture.ArrayPixel, Start, ArrayPixel, Start, RowLength);
            }

            PaintArea = DirtyArea;
            DirtyArea = Rectangle.Empty;
            IsPainted = true;
        }

        public void AddDrawnArea(Rectangle DrawnArea)
        {
            DirtyArea = GetUnion(DirtyArea, DrawnArea);
            PaintArea = GetUnion(PaintArea, DrawnArea);
        }

        /// <summary>
        /// The painted area into the levels and the texture, every level whole the first time.
        /// </summary>
        public void Upload(GraphicsDevice g)
        {
            Rectangle Area = PaintArea;
            if (Texture == null)
            {
                Texture = new Texture2D(g, BasePicture.Width, BasePicture.Height, true, SurfaceFormat.Color);
                Area = new Rectangle(0, 0, BasePicture.Width, BasePicture.Height);
            }

            if (Area.Width <= 0 || Area.Height <= 0)
            {
                return;
            }

            BuildLevels(Area);
            SendArea(0, ArrayPixel, BasePicture.Width, Area);
            for (int L = 0; L < ListLevel.Count && L + 1 < Texture.LevelCount; ++L)
            {
                Area = GetLevelArea(Area, ListLevelSize[L]);
                SendArea(L + 1, ListLevel[L], ListLevelSize[L].X, Area);
            }
        }

        public static Rectangle GetUnion(Rectangle First, Rectangle Second)
        {
            if (First.Width <= 0 || First.Height <= 0)
            {
                return Second;
            }

            if (Second.Width <= 0 || Second.Height <= 0)
            {
                return First;
            }

            return Rectangle.Union(First, Second);
        }

        /// <summary>
        /// The texels of a level made from an area of the level above: half of it, rounded out.
        /// </summary>
        private static Rectangle GetLevelArea(Rectangle AboveArea, Point LevelSize)
        {
            int Left = AboveArea.Left / 2;
            int Top = AboveArea.Top / 2;
            int Right = Math.Min(LevelSize.X, (AboveArea.Right + 1) / 2);
            int Bottom = Math.Min(LevelSize.Y, (AboveArea.Bottom + 1) / 2);
            return new Rectangle(Left, Top, Math.Max(1, Right - Left), Math.Max(1, Bottom - Top));
        }

        /// <summary>
        /// Each level's texels under the area, the mean of the 2 by 2 texels above them, which premultiplied alpha allows without weighing
        /// the colours.
        /// </summary>
        private void BuildLevels(Rectangle Area)
        {
            byte[] ArrayAbove = ArrayPixel;
            int AboveWidth = BasePicture.Width;
            int AboveHeight = BasePicture.Height;
            for (int L = 0; L < ListLevel.Count; ++L)
            {
                byte[] ArrayLevel = ListLevel[L];
                int LevelWidth = ListLevelSize[L].X;
                int StepX = AboveWidth / LevelWidth;
                int StepY = AboveHeight / ListLevelSize[L].Y;
                Area = GetLevelArea(Area, ListLevelSize[L]);
                for (int Y = Area.Top; Y < Area.Bottom; ++Y)
                {
                    int Top = Y * StepY * AboveWidth;
                    int Bottom = (Y * StepY + StepY - 1) * AboveWidth;
                    for (int X = Area.Left; X < Area.Right; ++X)
                    {
                        int Left = X * StepX;
                        int Right = Left + StepX - 1;
                        int To = (Y * LevelWidth + X) * MonsterPicture.BytesPerPixel;
                        int TopLeft = (Top + Left) * MonsterPicture.BytesPerPixel;
                        int TopRight = (Top + Right) * MonsterPicture.BytesPerPixel;
                        int BottomLeft = (Bottom + Left) * MonsterPicture.BytesPerPixel;
                        int BottomRight = (Bottom + Right) * MonsterPicture.BytesPerPixel;
                        for (int C = 0; C < MonsterPicture.BytesPerPixel; ++C)
                        {
                            ArrayLevel[To + C] = (byte)((ArrayAbove[TopLeft + C] + ArrayAbove[TopRight + C] + ArrayAbove[BottomLeft + C]
                                + ArrayAbove[BottomRight + C] + 2) / 4);
                        }
                    }
                }

                ArrayAbove = ArrayLevel;
                AboveWidth = LevelWidth;
                AboveHeight = ListLevelSize[L].Y;
            }
        }

        private void SendArea(int Level, byte[] ArrayLevelPixel, int LevelWidth, Rectangle Area)
        {
            int RowLength = Area.Width * MonsterPicture.BytesPerPixel;
            for (int R = 0; R < Area.Height; ++R)
            {
                Array.Copy(ArrayLevelPixel, ((Area.Top + R) * LevelWidth + Area.Left) * MonsterPicture.BytesPerPixel, ArrayUpload, R * RowLength, RowLength);
            }

            Texture.SetData(Level, Area, ArrayUpload, 0, RowLength * Area.Height);
        }
    }

    /// <summary>
    /// What a monster's texture animations draw (CTextureAnime::TexAnime before the monster is drawn): the pictures its model wears, each started
    /// again from the pack's own pixels every tick and drawn on by the records applied that tick (CMonstorUnit reloads the monsters' texture
    /// block before drawing them), then put on the materials named after them in place of their textures. A picture nothing draws on keeps
    /// the model's texture.
    /// </summary>
    public class DungeonMonsterTextures : IDisposable
    {
        private readonly GraphicsDevice g;
        private readonly Dictionary<string, MonsterPicture> DicPictureByName;
        private readonly List<MonsterTextureCanvas> ListCanvas;
        private readonly List<MonsterTextureStroke> ListLastStroke;
        private readonly Dictionary<int, Texture2D> DicTextureByMaterial;

        /// <summary>
        /// DicPictureByName holds the kind's pictures, shared by its monsters; a canvas is made for each destination the model wears.
        /// </summary>
        public DungeonMonsterTextures(GraphicsDevice g, CharacterModel Model, Dictionary<string, MonsterPicture> DicPictureByName,
            List<MonsterTextureGroup> ListGroup)
            : this(g, Model.ArrayMaterialName, DicPictureByName, ListGroup)
        {
        }

        /// <summary>
        /// The same for any model whose materials have these names, in their order.
        /// </summary>
        public DungeonMonsterTextures(GraphicsDevice g, string[] ArrayMaterialName, Dictionary<string, MonsterPicture> DicPictureByName,
            List<MonsterTextureGroup> ListGroup)
        {
            this.g = g;
            this.DicPictureByName = DicPictureByName;
            ListCanvas = new List<MonsterTextureCanvas>();
            ListLastStroke = new List<MonsterTextureStroke>();
            DicTextureByMaterial = new Dictionary<int, Texture2D>();

            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                {
                    string Name = ActiveFrame.DestinationName;
                    MonsterPicture BasePicture;
                    if (GetCanvas(Name) != null || !DicPictureByName.TryGetValue(Name, out BasePicture))
                    {
                        continue;
                    }

                    List<int> ListMaterialIndex = CharacterModel.GetPictureMaterials(ArrayMaterialName, Name);
                    if (ListMaterialIndex.Count > 0)
                    {
                        ListCanvas.Add(new MonsterTextureCanvas(Name, BasePicture, ListMaterialIndex));
                    }
                }
            }
        }

        /// <summary>
        /// Whether the model wears any picture the animations draw on.
        /// </summary>
        public bool HasCanvases
        {
            get
            {
                return ListCanvas.Count > 0;
            }
        }

        /// <summary>
        /// The textures to draw the monster with, by material index; empty while nothing draws on its pictures.
        /// </summary>
        public Dictionary<int, Texture2D> DicTexture
        {
            get
            {
                return DicTextureByMaterial;
            }
        }

        /// <summary>
        /// Draws this tick's records on the pictures they land on, put back as the pack has them first. Nothing is redone when the records and
        /// their scrolls are the ones of the last tick.
        /// </summary>
        public void Paint(List<MonsterTextureStroke> ListStroke)
        {
            if (HasSameStrokes(ListStroke, ListLastStroke))
            {
                return;
            }

            ListLastStroke.Clear();
            ListLastStroke.AddRange(ListStroke);

            foreach (MonsterTextureCanvas ActiveCanvas in ListCanvas)
            {
                ActiveCanvas.IsPainted = false;
            }

            foreach (MonsterTextureStroke ActiveStroke in ListStroke)
            {
                MonsterTextureCanvas ActiveCanvas = GetCanvas(ActiveStroke.Frame.DestinationName);
                MonsterPicture SourcePicture;
                if (ActiveCanvas == null || !DicPictureByName.TryGetValue(ActiveStroke.Frame.SourceName, out SourcePicture))
                {
                    continue;
                }

                if (!ActiveCanvas.IsPainted)
                {
                    ActiveCanvas.BeginPaint();
                }

                ActiveCanvas.AddDrawnArea(Apply(SourcePicture, ActiveCanvas.ArrayPixel, ActiveCanvas.BasePicture.Width, ActiveCanvas.BasePicture.Height,
                    ActiveStroke));
            }

            DicTextureByMaterial.Clear();
            foreach (MonsterTextureCanvas ActiveCanvas in ListCanvas)
            {
                if (!ActiveCanvas.IsPainted)
                {
                    continue;
                }

                ActiveCanvas.Upload(g);
                foreach (int MaterialIndex in ActiveCanvas.ListMaterialIndex)
                {
                    DicTextureByMaterial[MaterialIndex] = ActiveCanvas.Texture;
                }
            }
        }

        public void Dispose()
        {
            foreach (MonsterTextureCanvas ActiveCanvas in ListCanvas)
            {
                if (ActiveCanvas.Texture != null)
                {
                    ActiveCanvas.Texture.Dispose();
                    ActiveCanvas.Texture = null;
                }
            }

            DicTextureByMaterial.Clear();
        }

        private MonsterTextureCanvas GetCanvas(string Name)
        {
            foreach (MonsterTextureCanvas ActiveCanvas in ListCanvas)
            {
                if (ActiveCanvas.Name == Name)
                {
                    return ActiveCanvas;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether two ticks applied the same records with the same scrolls, in the same order.
        /// </summary>
        public static bool HasSameStrokes(List<MonsterTextureStroke> ListStroke, List<MonsterTextureStroke> ListLastStroke)
        {
            if (ListStroke.Count != ListLastStroke.Count)
            {
                return false;
            }

            for (int S = 0; S < ListStroke.Count; ++S)
            {
                MonsterTextureStroke Stroke = ListStroke[S];
                MonsterTextureStroke LastStroke = ListLastStroke[S];
                if (Stroke.Frame != LastStroke.Frame || Stroke.ScrollX != LastStroke.ScrollX || Stroke.ScrollY != LastStroke.ScrollY)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// One record drawn on a picture (TexAnime), and the area it drew. The record counts its rectangles from the bottom of each picture;
        /// EnterTexAnime turns them over into rows counted from the top. A copy moves the rectangle (with a 4-bit source copied whole, its CLUT
        /// goes with it, which its pixels already carry here). A scroll moves it in four pieces wrapped by its scroll; the last piece starts
        /// from the source's left, not the destination's, as in the game.
        /// </summary>
        public static Rectangle Apply(MonsterPicture Source, byte[] ArrayDestination, int DestinationWidth, int DestinationHeight,
            MonsterTextureStroke Stroke)
        {
            MonsterTextureFrame Frame = Stroke.Frame;
            int SourceX = Frame.SourceX;
            int SourceY = Source.Height - Frame.SourceY - Frame.Height;
            int Width = Frame.Width;
            int Height = Frame.Height;
            int DestinationX = Frame.DestinationX;
            int DestinationY = DestinationHeight - Frame.DestinationY - Frame.Height;

            if (Frame.Kind == MonsterTextureFrame.FrameKinds.Copy)
            {
                return MoveImage(Source, SourceX, SourceY, Width, Height, ArrayDestination, DestinationWidth, DestinationHeight, DestinationX, DestinationY);
            }

            int ScrollX = Stroke.ScrollX;
            int ScrollY = Stroke.ScrollY;
            Rectangle DrawnArea = MoveImage(Source, SourceX + ScrollX, SourceY + ScrollY, Width - ScrollX, Height - ScrollY,
                ArrayDestination, DestinationWidth, DestinationHeight, DestinationX, DestinationY);
            DrawnArea = MonsterTextureCanvas.GetUnion(DrawnArea, MoveImage(Source, SourceX + ScrollX, SourceY, Width - ScrollX, ScrollY,
                ArrayDestination, DestinationWidth, DestinationHeight, DestinationX, DestinationY + Height - ScrollY));
            DrawnArea = MonsterTextureCanvas.GetUnion(DrawnArea, MoveImage(Source, SourceX, SourceY + ScrollY, ScrollX, Height - ScrollY,
                ArrayDestination, DestinationWidth, DestinationHeight, DestinationX + Width - ScrollX, DestinationY));
            return MonsterTextureCanvas.GetUnion(DrawnArea, MoveImage(Source, SourceX, SourceY, ScrollX, ScrollY,
                ArrayDestination, DestinationWidth, DestinationHeight, SourceX + Width - ScrollX, DestinationY + Height - ScrollY));
        }

        /// <summary>
        /// MGMoveImage: a rectangle of Source copied to ToX, ToY of the destination, nothing for an empty one; texels outside either picture
        /// are left out. Returns the destination texels it wrote.
        /// </summary>
        private static Rectangle MoveImage(MonsterPicture Source, int X, int Y, int Width, int Height, byte[] ArrayDestination, int DestinationWidth,
            int DestinationHeight, int ToX, int ToY)
        {
            // Clip the rectangle to both pictures.
            int Left = Math.Max(0, Math.Max(-X, -ToX));
            int Top = Math.Max(0, Math.Max(-Y, -ToY));
            int Right = Math.Min(Width, Math.Min(Source.Width - X, DestinationWidth - ToX));
            int Bottom = Math.Min(Height, Math.Min(Source.Height - Y, DestinationHeight - ToY));
            if (Right <= Left || Bottom <= Top)
            {
                return Rectangle.Empty;
            }

            int RowLength = (Right - Left) * MonsterPicture.BytesPerPixel;
            for (int R = Top; R < Bottom; ++R)
            {
                int From = ((Y + R) * Source.Width + X + Left) * MonsterPicture.BytesPerPixel;
                int To = ((ToY + R) * DestinationWidth + ToX + Left) * MonsterPicture.BytesPerPixel;
                Array.Copy(Source.ArrayPixel, From, ArrayDestination, To, RowLength);
            }

            return new Rectangle(ToX + Left, ToY + Top, Right - Left, Bottom - Top);
        }
    }
}
