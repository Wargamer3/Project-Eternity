using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The moving pictures of a Dark Cloud 2 map (the TEX_ANIME groups of its picture banks): its water, falls, mists and fires. Once a tick each group
    /// draws its records on the pictures the map's models wear, which keep what was drawn on them, as the game does in the texture memory.
    /// The importer writes the text of the groups beside the map and the pictures it names under the map's path in Textures.
    /// </summary>
    public class GridMapTextures
    {
        private const char MaterialCodeSeparator = '@';
        private const int VertexCountPerQuad = 6;
        private const int ShiftJisCodePage = 932;

        /// <summary>
        /// The blend states of ALPHA_BLEND. The game writes the source's alpha whatever the blend.
        /// </summary>
        private static readonly BlendState MixedBlend = CreateBlend(Blend.InverseSourceAlpha, BlendFunction.Add);
        private static readonly BlendState AddedBlend = CreateBlend(Blend.One, BlendFunction.Add);
        private static readonly BlendState SubtractedBlend = CreateBlend(Blend.One, BlendFunction.ReverseSubtract);
        private static readonly BlendState PremultipliedCopy = CreateBlend(Blend.Zero, BlendFunction.Add);

        private readonly GraphicsDevice Device;
        private readonly List<GridTextureGroup> ListGroup;
        private readonly Dictionary<string, Texture2D> DicPictureByName;

        /// <summary>
        /// The pictures drawn on, by name, as the game's memory holds them, and as the models wear them (colours multiplied by alpha, with mipmaps).
        /// </summary>
        private readonly Dictionary<string, RenderTarget2D> DicCanvasByName;
        private readonly Dictionary<string, RenderTarget2D> DicShownCanvasByName;

        /// <summary>
        /// The drawn pictures that may take alpha from what is drawn on them.
        /// </summary>
        private readonly List<string> ListTranslucentName;
        private readonly List<GridTextureRecord> ListShownRecord;
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly BasicEffect Effect;

        public GridMapTextures(GraphicsDevice Device, string MapFilePath)
            : this(Device, MapFilePath, MapFilePath)
        {
        }

        /// <summary>
        /// The groups of a pack drawn with the pictures of another bank of the same names.
        /// </summary>
        public GridMapTextures(GraphicsDevice Device, string MapFilePath, string PictureFolder)
        {
            this.Device = Device;
            ListGroup = new List<GridTextureGroup>();
            DicPictureByName = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            DicCanvasByName = new Dictionary<string, RenderTarget2D>(StringComparer.OrdinalIgnoreCase);
            DicShownCanvasByName = new Dictionary<string, RenderTarget2D>(StringComparer.OrdinalIgnoreCase);
            ListTranslucentName = new List<string>();
            ListShownRecord = new List<GridTextureRecord>();
            ArrayVertex = new VertexPositionColorTexture[VertexCountPerQuad];
            Effect = new BasicEffect(Device);
            Effect.TextureEnabled = true;
            Effect.VertexColorEnabled = true;

            string AnimationPath = BrightSky2Content.DataPath + MapFilePath + BrightSky2Content.TextureAnimationEnd;
            if (File.Exists(AnimationPath))
            {
                Encoding ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(ShiftJisCodePage);
                ReadGroups(PictureFolder, ShiftJis.GetString(File.ReadAllBytes(AnimationPath)));
                CreateCanvases();
            }
        }

        private static BlendState CreateBlend(Blend DestinationBlend, BlendFunction ColorFunction)
        {
            BlendState NewState = new BlendState();
            NewState.ColorSourceBlend = Blend.SourceAlpha;
            NewState.ColorDestinationBlend = DestinationBlend;
            NewState.ColorBlendFunction = ColorFunction;
            NewState.AlphaSourceBlend = Blend.One;
            NewState.AlphaDestinationBlend = Blend.Zero;
            NewState.AlphaBlendFunction = BlendFunction.Add;
            return NewState;
        }

        /// <summary>
        /// LoadCFGFile. A record naming a picture the map lacks is left out.
        /// </summary>
        private void ReadGroups(string PictureFolder, string AnimationText)
        {
            GridTextureGroup ActiveGroup = null;
            GridTextureRecord ActiveRecord = null;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(AnimationText))
            {
                switch (ActiveStatement.Tag)
                {
                    case "TEX_ANIME":
                        ActiveGroup = new GridTextureGroup(ActiveStatement.GetInteger(1) != 0);
                        break;

                    case "TEX_ANIME_DATA":
                        ActiveRecord = new GridTextureRecord(ActiveStatement.GetInteger(0));
                        break;

                    case "TEX_ANIME_DATA_END":
                        LoadPicture(PictureFolder, ActiveRecord.SourceName);
                        LoadPicture(PictureFolder, ActiveRecord.DestinationName);
                        if (DicPictureByName.ContainsKey(ActiveRecord.SourceName) && DicPictureByName.ContainsKey(ActiveRecord.DestinationName))
                        {
                            ActiveRecord.TurnOver(DicPictureByName[ActiveRecord.SourceName].Height, DicPictureByName[ActiveRecord.DestinationName].Height);
                            ActiveGroup.ListRecord.Add(ActiveRecord);
                        }

                        break;

                    case "TEX_ANIME_END":
                        if (ActiveGroup.IsEnabled && ActiveGroup.ListRecord.Count > 0)
                        {
                            ListGroup.Add(ActiveGroup);
                        }

                        break;

                    default:
                        ActiveRecord.Read(ActiveStatement);
                        break;
                }
            }
        }

        private void LoadPicture(string PictureFolder, string PictureName)
        {
            string PicturePath = BrightSky2Content.GetTexturePath(PictureFolder, PictureName);
            if (DicPictureByName.ContainsKey(PictureName) || !File.Exists(PicturePath))
            {
                return;
            }

            FileStream PictureStream = File.OpenRead(PicturePath);
            DicPictureByName.Add(PictureName, Texture2D.FromStream(Device, PictureStream));
            PictureStream.Close();
        }

        private void CreateCanvases()
        {
            foreach (GridTextureGroup ActiveGroup in ListGroup)
            {
                foreach (GridTextureRecord ActiveRecord in ActiveGroup.ListRecord)
                {
                    string CanvasName = ActiveRecord.DestinationName;
                    if (!DicCanvasByName.ContainsKey(CanvasName))
                    {
                        Texture2D BasePicture = DicPictureByName[CanvasName];
                        RenderTarget2D NewCanvas = new RenderTarget2D(Device, BasePicture.Width, BasePicture.Height, false, SurfaceFormat.Color, DepthFormat.None, 0,
                            RenderTargetUsage.PreserveContents);
                        Color[] ArrayPixel = new Color[BasePicture.Width * BasePicture.Height];
                        BasePicture.GetData(ArrayPixel);
                        NewCanvas.SetData(ArrayPixel);
                        DicCanvasByName.Add(CanvasName, NewCanvas);
                        DicShownCanvasByName.Add(CanvasName, new RenderTarget2D(Device, BasePicture.Width, BasePicture.Height, true, SurfaceFormat.Color,
                            DepthFormat.None, 0, RenderTargetUsage.PreserveContents));
                    }

                    if (!ListTranslucentName.Contains(CanvasName)
                        && (ActiveRecord.DrawColor.A != byte.MaxValue || IsTranslucent(DicPictureByName[ActiveRecord.SourceName])))
                    {
                        ListTranslucentName.Add(CanvasName);
                    }
                }
            }
        }

        private static bool IsTranslucent(Texture2D Picture)
        {
            Color[] ArrayPixel = new Color[Picture.Width * Picture.Height];
            Picture.GetData(ArrayPixel);
            foreach (Color ActivePixel in ArrayPixel)
            {
                if (ActivePixel.A != byte.MaxValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The game blends every polygon by its picture's alpha: a material whose own picture is solid must blend once a drawn one brings alpha.
        /// </summary>
        public void SetMaterialBlends(ModelRoot Root)
        {
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                if (ActiveMaterial.Alpha == AlphaMode.OPAQUE && ListTranslucentName.Contains(GetPictureName(ActiveMaterial)))
                {
                    ActiveMaterial.Alpha = AlphaMode.BLEND;
                }
            }
        }

        /// <summary>
        /// Gives the drawn pictures to the materials of a model of the map that wear them.
        /// </summary>
        public void Dress(Animated3DModel MapModel, ModelRoot Root)
        {
            Dictionary<int, Texture2D> DicTexture = new Dictionary<int, Texture2D>();
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                RenderTarget2D ShownCanvas;
                if (DicShownCanvasByName.TryGetValue(GetPictureName(ActiveMaterial), out ShownCanvas))
                {
                    DicTexture.Add(ActiveMaterial.LogicalIndex, ShownCanvas);
                }
            }

            if (DicTexture.Count > 0)
            {
                MapModel.SetMaterialTextures(DicTexture);
            }
        }

        /// <summary>
        /// A picture the groups draw on, as the game's memory holds it.
        /// </summary>
        public Texture2D GetDrawnPicture(string PictureName)
        {
            return DicCanvasByName[PictureName];
        }

        public bool HasMovingPicture
        {
            get { return ListGroup.Count > 0; }
        }

        /// <summary>
        /// The drawn pictures by the materials of a character's model that wear them, ready to be shown.
        /// </summary>
        public Dictionary<int, Texture2D> GetMaterialTextures(CharacterModel Model)
        {
            Dictionary<int, Texture2D> DicTexture = new Dictionary<int, Texture2D>();
            foreach (KeyValuePair<string, RenderTarget2D> ActiveCanvas in DicShownCanvasByName)
            {
                foreach (int ActiveMaterial in Model.GetPictureMaterials(ActiveCanvas.Key))
                {
                    DicTexture[ActiveMaterial] = ActiveCanvas.Value;
                }
            }

            return DicTexture;
        }

        private static string GetPictureName(Material ActiveMaterial)
        {
            string MaterialName = ActiveMaterial.Name;
            int CodeStart = MaterialName.IndexOf(MaterialCodeSeparator);
            if (CodeStart < 0)
            {
                return MaterialName;
            }

            return MaterialName.Substring(0, CodeStart);
        }

        /// <summary>
        /// A tick of the groups.
        /// </summary>
        public void Step()
        {
            if (ListGroup.Count == 0)
            {
                return;
            }

            ListShownRecord.Clear();
            foreach (GridTextureGroup ActiveGroup in ListGroup)
            {
                ActiveGroup.AddShownRecords(ListShownRecord);
            }

            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            string BoundName = string.Empty;
            foreach (GridTextureRecord ActiveRecord in ListShownRecord)
            {
                if (ActiveRecord.DestinationName != BoundName)
                {
                    BoundName = ActiveRecord.DestinationName;
                    SetTarget(DicCanvasByName[BoundName]);
                }

                DrawRecord(ActiveRecord);
                ActiveRecord.Advance();
            }

            Device.BlendState = PremultipliedCopy;
            Device.SamplerStates[0] = SamplerState.PointClamp;
            foreach (KeyValuePair<string, RenderTarget2D> ActiveCanvas in DicCanvasByName)
            {
                SetTarget(DicShownCanvasByName[ActiveCanvas.Key]);
                Effect.Texture = ActiveCanvas.Value;
                DrawQuad(Vector2.Zero, Vector2.One, Vector2.Zero, new Vector2(ActiveCanvas.Value.Width, ActiveCanvas.Value.Height), Color.White);
            }

            Device.SetRenderTarget(null);
        }

        private void SetTarget(RenderTarget2D Target)
        {
            Device.SetRenderTarget(Target);
            Effect.Projection = Matrix.CreateOrthographicOffCenter(0f, Target.Width, Target.Height, 0f, 0f, 1f);
        }

        /// <summary>
        /// A record's rectangle, cut where its scroll stands, its four pieces drawn crosswise so that it wraps round.
        /// </summary>
        private void DrawRecord(GridTextureRecord Record)
        {
            Device.BlendState = GetBlend(Record.BlendMode);
            Device.SamplerStates[0] = SamplerState.PointClamp;
            if (Record.IsSmooth)
            {
                Device.SamplerStates[0] = SamplerState.LinearClamp;
            }

            Effect.Texture = GetSource(Record);
            Vector2 PictureSize = new Vector2(Effect.Texture.Width, Effect.Texture.Height);
            Vector2 Offset = Record.GetOffset();
            Vector2 SourceStart = new Vector2(Record.SourceArea.Left, Record.SourceArea.Top) / PictureSize;
            Vector2 SourceEnd = new Vector2(Record.SourceArea.Right, Record.SourceArea.Bottom) / PictureSize;
            Vector2 Start = new Vector2(Record.DestinationArea.Left, Record.DestinationArea.Top);
            Vector2 End = new Vector2(Record.DestinationArea.Right, Record.DestinationArea.Bottom);
            Vector2 Split = Start + Offset;
            Vector2 SourceSplit = SourceEnd - Offset * (SourceEnd - SourceStart) / (End - Start);

            DrawQuad(SourceStart, SourceSplit, Split, End, Record.DrawColor);
            DrawQuad(new Vector2(SourceStart.X, SourceSplit.Y), new Vector2(SourceSplit.X, SourceEnd.Y), new Vector2(Split.X, Start.Y),
                new Vector2(End.X, Split.Y), Record.DrawColor);
            DrawQuad(new Vector2(SourceSplit.X, SourceStart.Y), new Vector2(SourceEnd.X, SourceSplit.Y), new Vector2(Start.X, Split.Y),
                new Vector2(Split.X, End.Y), Record.DrawColor);
            DrawQuad(SourceSplit, SourceEnd, Start, Split, Record.DrawColor);
        }

        private static BlendState GetBlend(int BlendMode)
        {
            switch (BlendMode)
            {
                case GridTextureRecord.BlendMixed:
                    return MixedBlend;

                case GridTextureRecord.BlendAdded:
                    return AddedBlend;

                case GridTextureRecord.BlendSubtracted:
                    return SubtractedBlend;

                default:
                    return BlendState.Opaque;
            }
        }

        /// <summary>
        /// A picture that is drawn on is read as it now stands, unless it is drawn on itself.
        /// </summary>
        private Texture2D GetSource(GridTextureRecord Record)
        {
            if (Record.SourceName != Record.DestinationName && DicCanvasByName.ContainsKey(Record.SourceName))
            {
                return DicCanvasByName[Record.SourceName];
            }

            return DicPictureByName[Record.SourceName];
        }

        private void DrawQuad(Vector2 SourceStart, Vector2 SourceEnd, Vector2 Start, Vector2 End, Color DrawColor)
        {
            if (End.X <= Start.X || End.Y <= Start.Y)
            {
                return;
            }

            SetVertex(0, Start.X, Start.Y, SourceStart.X, SourceStart.Y, DrawColor);
            SetVertex(1, End.X, Start.Y, SourceEnd.X, SourceStart.Y, DrawColor);
            SetVertex(2, Start.X, End.Y, SourceStart.X, SourceEnd.Y, DrawColor);
            SetVertex(3, Start.X, End.Y, SourceStart.X, SourceEnd.Y, DrawColor);
            SetVertex(4, End.X, Start.Y, SourceEnd.X, SourceStart.Y, DrawColor);
            SetVertex(5, End.X, End.Y, SourceEnd.X, SourceEnd.Y, DrawColor);
            Effect.CurrentTechnique.Passes[0].Apply();
            Device.DrawUserPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, ArrayVertex, 0, VertexCountPerQuad / 3);
        }

        private void SetVertex(int Vertex, float X, float Y, float U, float V, Color DrawColor)
        {
            ArrayVertex[Vertex] = new VertexPositionColorTexture(new Vector3(X, Y, 0f), DrawColor, new Vector2(U, V));
        }

        public void Dispose()
        {
            foreach (Texture2D ActivePicture in DicPictureByName.Values)
            {
                ActivePicture.Dispose();
            }

            foreach (RenderTarget2D ActiveCanvas in DicCanvasByName.Values)
            {
                ActiveCanvas.Dispose();
            }

            foreach (RenderTarget2D ActiveCanvas in DicShownCanvasByName.Values)
            {
                ActiveCanvas.Dispose();
            }

            Effect.Dispose();
        }
    }
}
