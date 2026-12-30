using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using Texture = Microsoft.Xna.Framework.Graphics.Texture;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A layer of an effect: what it draws, when, and the curves of its place, turn, size and colour. Its time is the number of frames since the effect appeared in the scene.
    /// </summary>
    public sealed class StageVfxLayer
    {
        // Warp: its picture is pushed around by another one. Glass: it shows a picture, or the scene, bent. Streak: a spark. Screen: a colour over the screen.
        // Blur: the screen blurred from a point. Lamp: it only lights the characters. Aura: the outline of the one who carries the effect. Ice: a picture seen through another one.
        // Trail: the ribbon that the one who carries the effect leaves behind. Masked: a picture that another one, that moves its own way, cuts out.
        // Filter: it changes the colours of the finished picture.
        public enum Kinds { Plain, Warp, WarpByAlpha, Glass, Streak, Screen, Blur, Lamp, PlaceLamp, Aura, Ice, Trail, Masked, Filter }

        private readonly float Start;
        // 0 when it never ends.
        private readonly float Life;
        private readonly StageVfxView.Facings Facing;
        private readonly StageVfxView.Facings CopyFacing;
        private readonly string TurnOrder;
        private readonly StageVfxCurve Place;
        private readonly StageVfxCurve Turn;
        private readonly StageVfxCurve Size;
        private readonly StageVfxCurve Color;
        // It goes on when the layer starts over; null for a colour that doesn't hesitate.
        private readonly StageVfxCurve Blink;
        // A move that both pictures have before their own; null when there is none.
        private readonly StageVfxPicturePlace BasePlace;
        private readonly StageVfxPicturePlace PicturePlace;
        private readonly StageVfxPicturePlace PushPlace;
        private readonly StageVfxCurve Push;
        private readonly StageVfxCurve PushSize;
        private readonly StageVfxCurve PushMove;
        private readonly StageVfxCurve BendSize;
        private readonly StageVfxCurve BendNormal;
        private readonly StageVfxCurve Center;
        private readonly StageVfxCurve Strength;
        private readonly StageVfxCurve Reach;
        private readonly StageVfxCurve Fade;
        private readonly StageVfxCurve Filter;
        // The lamps that light the place too: the others only light who is there.
        public readonly bool IsOnPlace;
        // The edge of the beam of a lamp of the place, then one over how soft it is.
        public readonly Vector4 BeamEdge;
        private readonly float StreakWidth;
        // The curves of the layer start with each copy.
        private readonly bool IsEachWhole;
        private readonly List<StageVfxCopy> ListCopy;
        // The fog of the scene covers what belongs to the place; what the magic makes shines through it.
        public readonly bool IsInFog;
        // What the layer gives birth to begins again after that time, and was already there before the start. 0 when each one is born once.
        private readonly float Again;

        // What it gives birth to stays where it was born, whatever becomes of what carries the effect: its places are those of the scene.
        private readonly bool IsInScene;
        // The way of a ribbon; null for the other kinds.
        private readonly StageVfxTrail Trail;

        // An animated drawing has the vertices of each of its pictures one after the other, as many for each.
        private readonly StageVfxVertex[] ArrayModelVertex;
        private readonly int PictureCount;
        private readonly int PictureVertexCount;
        // How many pictures go by in a frame.
        private readonly float PictureSpeed;
        private readonly int ModelIndexCount;

        public readonly Kinds Kind;
        // From the first layer drawn to the last.
        public readonly int Order;
        public readonly BlendState Blending;
        public readonly RasterizerState Side;
        public readonly bool IsHiddenByScene;
        // How much closer to the camera it counts as, to be drawn over what it touches.
        public readonly float Nearer;
        public readonly Texture ColorPicture;
        public readonly Texture PushPicture;
        // What a glass shows; null for the scene itself.
        public readonly Texture SeenPicture;
        // The colours of the light in the ice.
        public readonly Texture PrismPicture;
        public readonly SamplerState ColorWrap;
        public readonly SamplerState PushWrap;
        public readonly SamplerState SeenWrap;
        // How much a blur shows in the middle, where its ring is, and how much it shows there. The ring is at 0 for a blur that is the same everywhere.
        public readonly Vector4 Ring;
        public readonly bool IsBlurFromPlace;
        // How it thins out near what is behind it: how suddenly, how much for each metre, how much further it counts what is behind. Nothing when the first one is 0.
        public readonly Vector4 SoftEdge;
        // How its colour goes from an inner one to an outer one where it turns away from the camera, and these colours.
        public readonly bool IsTurned;
        public readonly Vector4 Turned;
        public readonly Vector4 TurnedInnerColor;
        public readonly Vector4 TurnedOuterColor;
        // How far the noise pushes the ice inside, how deep it is, how suddenly it whitens where it turns away, and how much of its colour is left.
        public readonly Vector4 IceShape;
        public readonly Vector4 IceContrast;
        // How much of the ice is seen over its prism.
        public readonly Vector4 IceMix;
        public readonly Vector4 AuraRim;
        public readonly Vector4 AuraInnerColor;
        public readonly Vector4 AuraOuterColor;
        public readonly float AuraSwell;
        // How an aura draws the one who carries it; null for the other kinds.
        public readonly StageVfxCoat Coat;
        // It stands on the screen, that is 1280 wide and 720 high for it, and not in the scene.
        public readonly bool IsOnScreen;

        public readonly StageVfxVertex[] ArrayVertex;
        public readonly int[] ArrayIndex;
        // The copies the graphics card places itself; null when their points are placed here.
        public readonly StageVfxFlock Flock;
        // What was filled for the frame.
        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }

        public bool IsEmpty
        {
            get
            {
                if (Flock != null)
                {
                    return Flock.MemberCount == 0;
                }

                return TriangleCount == 0;
            }
        }

        public StageVfxLayer(MeshPrimitive Triangles, string FolderPath, StagePictures Pictures)
        {
            JsonNode Settings = Triangles.Material.Extras["Layer"];
            Kind = Enum.Parse<Kinds>(Settings["Kind"].GetValue<string>());
            Order = Settings["Order"].GetValue<int>();
            Start = Settings["Start"].GetValue<float>();
            Life = Settings["Life"].GetValue<float>();
            Facing = Enum.Parse<StageVfxView.Facings>(Settings["Facing"].GetValue<string>());
            TurnOrder = Settings["Turns"].GetValue<string>();
            Place = StageVfxCurve.Read(Settings, "Place", 3);
            Turn = StageVfxCurve.Read(Settings, "Turn", 3);
            Size = StageVfxCurve.Read(Settings, "Size", 3);
            Color = StageVfxCurve.Read(Settings, "Colour", 4);
            Blink = StageVfxCurve.Read(Settings, "Blink", 4);
            Push = StageVfxCurve.Read(Settings, "Push", 1);
            PushSize = StageVfxCurve.Read(Settings, "PushSize", 2);
            PushMove = StageVfxCurve.Read(Settings, "PushMove", 3);
            BendSize = StageVfxCurve.Read(Settings, "BendSize", 1);
            BendNormal = StageVfxCurve.Read(Settings, "BendNormal", 1);
            Center = StageVfxCurve.Read(Settings, "Centre", 2);
            Strength = StageVfxCurve.Read(Settings, "Strength", 1);
            Reach = StageVfxCurve.Read(Settings, "Reach", 1);
            Fade = StageVfxCurve.Read(Settings, "Fade", 1);
            Filter = StageVfxCurve.Read(Settings, "Filter", 3);
            IsOnPlace = ReadNumber(Settings, "IsOnPlace") > 0;
            BeamEdge = ReadVector(Settings, "Beam");
            StreakWidth = ReadNumber(Settings, "Width");
            IsEachWhole = ReadNumber(Settings, "IsEachWhole") > 0;
            if (Settings["BaseUv"] != null)
            {
                BasePlace = new StageVfxPicturePlace(Settings["BaseUv"]);
            }

            if (Settings["Uv"] != null)
            {
                PicturePlace = new StageVfxPicturePlace(Settings["Uv"]);
            }

            if (Settings["PushUv"] != null)
            {
                PushPlace = new StageVfxPicturePlace(Settings["PushUv"]);
            }

            if (Settings["CopyFacing"] != null)
            {
                CopyFacing = Enum.Parse<StageVfxView.Facings>(Settings["CopyFacing"].GetValue<string>());
            }

            Blending = ReadBlending(Settings["Blend"]);
            IsOnScreen = Settings["IsOnScreen"] != null;
            Side = ReadSide(ReadNumber(Settings, "Side"));
            IsHiddenByScene = ReadNumber(Settings, "IsHidden") > 0;
            Nearer = ReadNumber(Settings, "Nearer");
            Ring = ReadVector(Settings, "Ring");
            IsBlurFromPlace = ReadNumber(Settings, "IsFromPlace") > 0;
            SoftEdge = ReadVector(Settings, "Soft");
            // Nothing changes its colour with these ones.
            Turned = new Vector4(1, 1, 0, 0);
            TurnedInnerColor = Vector4.One;
            TurnedOuterColor = Vector4.One;
            IsTurned = Settings["Turned"] != null;
            if (IsTurned)
            {
                Turned = ReadVector(Settings, "Turned");
                TurnedInnerColor = ReadVector(Settings, "TurnedInner");
                TurnedOuterColor = ReadVector(Settings, "TurnedOuter");
            }

            IceShape = ReadVector(Settings, "IceShape");
            IceContrast = ReadVector(Settings, "IceContrast");
            IceMix = ReadVector(Settings, "IceMix");
            AuraRim = ReadVector(Settings, "Rim");
            AuraInnerColor = ReadVector(Settings, "Inner");
            AuraOuterColor = ReadVector(Settings, "Outer");
            AuraSwell = ReadNumber(Settings, "Swell");

            JsonNode Textures = Triangles.Material.Extras["Textures"];
            ColorPicture = ReadPicture(Textures, "Color", FolderPath, Pictures);
            PushPicture = ReadPicture(Textures, "Push", FolderPath, Pictures);
            SeenPicture = ReadPicture(Textures, "Seen", FolderPath, Pictures);
            PrismPicture = ReadPicture(Textures, "Prism", FolderPath, Pictures);
            if (ColorPicture == null)
            {
                ColorPicture = Pictures.GetPlainPicture("Color");
            }

            if (Kind == Kinds.Aura)
            {
                Coat = new StageVfxCoat(Settings, ReadPicture(Textures, "Surroundings", FolderPath, Pictures));
            }

            ColorWrap = SamplerState.LinearWrap;
            PushWrap = SamplerState.LinearWrap;
            SeenWrap = SamplerState.LinearWrap;
            if (Settings["Wraps"] != null)
            {
                ColorWrap = ReadWrap(Settings["Wraps"], 0);
                PushWrap = ReadWrap(Settings["Wraps"], 2);
            }

            if (Settings["SeenWraps"] != null)
            {
                SeenWrap = ReadWrap(Settings["SeenWraps"], 0);
            }

            if (Settings["Trail"] != null)
            {
                Trail = new StageVfxTrail(Settings["Trail"]);
            }

            IsInScene = Settings["IsInScene"] != null;
            IsInFog = Settings["IsInFog"] != null;
            if (Settings["Again"] != null)
            {
                Again = Settings["Again"].GetValue<float>();
            }

            ListCopy = new List<StageVfxCopy>();
            int CopyCount = 1;
            if (Settings["Copies"] != null)
            {
                foreach (JsonNode CopySettings in Settings["Copies"].AsArray())
                {
                    ListCopy.Add(new StageVfxCopy(CopySettings));
                }

                CopyCount = GetMostCopies();
            }

            PictureCount = 1;
            if (Settings["Pictures"] != null)
            {
                PictureCount = Settings["Pictures"].GetValue<int>();
                PictureSpeed = Settings["PictureSpeed"].GetValue<float>();
            }

            ArrayModelVertex = ReadVertices(Triangles);
            PictureVertexCount = ArrayModelVertex.Length / PictureCount;
            uint[] ArrayModelIndex = new List<uint>(Triangles.GetIndices()).ToArray();
            ModelIndexCount = ArrayModelIndex.Length;
            if (Kind == Kinds.Ice)
            {
                Flock = new StageVfxFlock(ColorPicture.GraphicsDevice, ArrayModelVertex, ArrayModelIndex, CopyCount);
                return;
            }

            ArrayVertex = new StageVfxVertex[PictureVertexCount * CopyCount];
            ArrayIndex = new int[ModelIndexCount * CopyCount];
            for (int I = 0; I < ArrayIndex.Length; I++)
            {
                ArrayIndex[I] = Convert.ToInt32(ArrayModelIndex[I % ModelIndexCount]) + I / ModelIndexCount * PictureVertexCount;
            }
        }

        private static float ReadNumber(JsonNode Settings, string Name)
        {
            if (Settings[Name] == null)
            {
                return 0;
            }

            return Settings[Name].GetValue<float>();
        }

        private static Vector4 ReadVector(JsonNode Settings, string Name)
        {
            if (Settings[Name] == null)
            {
                return Vector4.Zero;
            }

            float[] ArrayNumber = StageVfxCurve.ReadNumbers(Settings[Name]);
            Array.Resize(ref ArrayNumber, 4);
            return new Vector4(ArrayNumber[0], ArrayNumber[1], ArrayNumber[2], ArrayNumber[3]);
        }

        private static BlendState ReadBlending(JsonNode Blend)
        {
            if (Blend == null)
            {
                return StageVfxPainter.Over;
            }

            switch (Blend.GetValue<string>())
            {
                case "Add":
                    return StageVfxPainter.Added;

                case "Subtract":
                    return StageVfxPainter.Subtracted;

                case "SubtractOver":
                    return StageVfxPainter.SubtractedOver;

                default:
                    return StageVfxPainter.Over;
            }
        }

        private static RasterizerState ReadSide(float SideNumber)
        {
            switch (SideNumber)
            {
                case 1:
                    return RasterizerState.CullClockwise;

                case 2:
                    return RasterizerState.CullCounterClockwise;

                default:
                    return RasterizerState.CullNone;
            }
        }

        private static Texture ReadPicture(JsonNode Textures, string Role, string FolderPath, StagePictures Pictures)
        {
            if (Textures[Role] == null)
            {
                return null;
            }

            return Pictures.Read(Path.Combine(FolderPath, Textures[Role].GetValue<string>()));
        }

        private static SamplerState ReadWrap(JsonNode Wraps, int FirstIndex)
        {
            if (Wraps.AsArray().Count <= FirstIndex)
            {
                return SamplerState.LinearWrap;
            }

            string Across = Wraps[FirstIndex].GetValue<string>();
            string Down = Wraps[FirstIndex + 1].GetValue<string>();
            if (Across == "Clamp" && Down == "Clamp")
            {
                return SamplerState.LinearClamp;
            }

            if (Across == "Clamp")
            {
                return StageVfxPainter.ClampedAcross;
            }

            if (Down == "Clamp")
            {
                return StageVfxPainter.ClampedDown;
            }

            return SamplerState.LinearWrap;
        }

        private static StageVfxVertex[] ReadVertices(MeshPrimitive Triangles)
        {
            IList<System.Numerics.Vector3> ListPosition = Triangles.GetVertexAccessor("POSITION").AsVector3Array();
            IList<System.Numerics.Vector3> ListNormal = Triangles.GetVertexAccessor("NORMAL").AsVector3Array();
            IList<System.Numerics.Vector4> ListColor = Triangles.GetVertexAccessor("COLOR_0").AsVector4Array();
            IList<System.Numerics.Vector2> ListUv = Triangles.GetVertexAccessor("TEXCOORD_0").AsVector2Array();
            StageVfxVertex[] ArrayVertex = new StageVfxVertex[ListPosition.Count];
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                ArrayVertex[V].Position = new Vector3(ListPosition[V].X, ListPosition[V].Y, ListPosition[V].Z);
                ArrayVertex[V].Normal = new Vector3(ListNormal[V].X, ListNormal[V].Y, ListNormal[V].Z);
                ArrayVertex[V].Color = new Vector4(ListColor[V].X, ListColor[V].Y, ListColor[V].Z, ListColor[V].W);
                ArrayVertex[V].Uv = new Vector4(ListUv[V].X, ListUv[V].Y, 0, 0);
            }

            return ArrayVertex;
        }

        // How many copies are alive together at the most.
        private int GetMostCopies()
        {
            int MostCopies = 1;
            foreach (StageVfxCopy FirstCopy in ListCopy)
            {
                int CopyCount = 0;
                foreach (StageVfxCopy OtherCopy in ListCopy)
                {
                    if (IsAlive(OtherCopy, FirstCopy.Start))
                    {
                        CopyCount++;
                    }
                }

                MostCopies = Math.Max(MostCopies, CopyCount);
            }

            return MostCopies;
        }

        private bool IsAlive(StageVfxCopy Copy, float EffectTime)
        {
            float CopyLife = Copy.Life;
            if (CopyLife <= 0)
            {
                CopyLife = Life;
            }

            float Age = GetAge(Copy, EffectTime);
            return Age >= 0 && (CopyLife <= 0 || Age < CopyLife);
        }

        private float GetAge(StageVfxCopy Copy, float EffectTime)
        {
            float Age = EffectTime - Copy.Start;
            if (Again > 0)
            {
                Age -= (float)Math.Floor(Age / Again) * Again;
            }

            return Age;
        }

        /// <summary>
        /// The time of the curves of the layer. False when it is not there at that time.
        /// </summary>
        public bool TryGetTime(float EffectTime, out float LayerTime)
        {
            LayerTime = EffectTime - Start;
            if (LayerTime < 0)
            {
                return false;
            }

            // What it gave birth to can live longer than the layer.
            return Life <= 0 || LayerTime < Life || ListCopy.Count > 0;
        }

        public Vector4 GetColor(float EffectTime, float LayerTime)
        {
            Vector4 LayerColor = Color.GetValue(LayerTime);
            if (Blink != null)
            {
                LayerColor *= Blink.GetValue(EffectTime - Start);
            }

            return LayerColor;
        }

        /// <summary>
        /// Places the triangles in the scene for a frame: one time, or one for each copy that is alive.
        /// </summary>
        public void Fill(StageVfxView View, float EffectTime, float LayerTime, Matrix EffectWorld, float Opacity)
        {
            VertexCount = 0;
            TriangleCount = 0;
            if (Flock != null)
            {
                Flock.Clear();
            }

            if (Trail != null)
            {
                AddTrail(View.CameraPosition, EffectTime, LayerTime, Opacity);
                return;
            }

            if (ListCopy.Count == 0)
            {
                ReadPicturePlaces(LayerTime);
                AddModel(GetWorld(View, LayerTime, EffectWorld), GetColor(EffectTime, LayerTime) * new Vector4(1, 1, 1, Opacity), GetPicture(0, LayerTime));
                return;
            }

            if (!IsEachWhole)
            {
                ReadPicturePlaces(LayerTime);
            }

            foreach (StageVfxCopy Copy in ListCopy)
            {
                if (IsAlive(Copy, EffectTime))
                {
                    AddCopy(Copy, View, EffectTime, LayerTime, EffectWorld, Opacity);
                }
            }
        }

        // The points of the ribbon are already in the scene, whatever becomes of what carries the effect.
        private void AddTrail(Vector3 CameraPosition, float EffectTime, float LayerTime, float Opacity)
        {
            if (!Trail.Read(EffectTime - Start))
            {
                return;
            }

            ReadPicturePlaces(LayerTime);
            AddModel(Matrix.Identity, GetColor(EffectTime, LayerTime) * new Vector4(1, 1, 1, Opacity), 0);
            for (int V = 0; V < VertexCount; V++)
            {
                ArrayVertex[V].Position = Trail.Bend(ArrayVertex[V].Position, CameraPosition);
            }
        }

        private void AddCopy(StageVfxCopy Copy, StageVfxView View, float EffectTime, float LayerTime, Matrix EffectWorld, float Opacity)
        {
            float Age = GetAge(Copy, EffectTime);
            float CurveTime = LayerTime;
            if (IsEachWhole)
            {
                CurveTime = Age;
                ReadPicturePlaces(Age);
                if (PicturePlace != null)
                {
                    PicturePlace.Add(Copy.AddedPicturePlace, Copy.AddedPictureSize);
                }
            }

            Vector4 CopyColor = GetColor(EffectTime, CurveTime) * new Vector4(1, 1, 1, Opacity);
            if (Copy.Color != null)
            {
                CopyColor *= Copy.Color.GetValue(Age);
            }

            // Nobody sees it.
            if (CopyColor.W <= 0)
            {
                return;
            }

            Matrix CarrierWorld = EffectWorld;
            if (IsInScene)
            {
                CarrierWorld = Matrix.Identity;
            }
            else if (Copy.HasCarrier)
            {
                CarrierWorld = Copy.Carrier;
            }

            int Picture = GetPicture(Copy.FirstPicture, Age);
            Matrix LayerWorld = GetWorld(View, Facing, TurnOrder, Place, Turn, Size, Copy.GetAddedPlace(Age), Copy.AddedTurn, Copy.AddedSize, CurveTime, CarrierWorld);
            if (Kind == Kinds.Streak)
            {
                AddModel(GetStreakWorld(View, Copy, Age, LayerWorld), CopyColor, Picture);
            }
            else if (Copy.Place != null)
            {
                AddModel(GetWorld(View, CopyFacing, "ZXY", Copy.Place, Copy.Turn, Copy.Size, Vector3.Zero, Vector3.Zero, Vector3.Zero, Age, LayerWorld), CopyColor, Picture);
            }
            else
            {
                AddModel(LayerWorld, CopyColor, Picture);
            }
        }

        // The picture of an animated drawing at that time; it begins again after the last one.
        private int GetPicture(float FirstPicture, float Time)
        {
            int Picture = (int)Math.Floor(FirstPicture + Time * PictureSpeed) % PictureCount;
            if (Picture < 0)
            {
                Picture += PictureCount;
            }

            return Picture;
        }

        private void ReadPicturePlaces(float CurveTime)
        {
            if (BasePlace != null)
            {
                BasePlace.Read(CurveTime);
            }

            if (PicturePlace != null)
            {
                PicturePlace.Read(CurveTime);
            }

            if (PushPlace != null)
            {
                PushPlace.Read(CurveTime);
            }
        }

        private void AddModel(Matrix World, Vector4 ModelColor, int Picture)
        {
            Matrix NormalWorld = World;
            // Uneven sizes lean the slopes the other way. The layers that don't look at them keep what is faster.
            if ((IsTurned || Kind == Kinds.Ice) && World.Determinant() != 0)
            {
                NormalWorld = Matrix.Transpose(Matrix.Invert(World));
            }

            if (Flock != null)
            {
                AddMember(World, NormalWorld, ModelColor);
                return;
            }

            int FirstVertex = Picture * PictureVertexCount;
            for (int V = 0; V < PictureVertexCount; V++)
            {
                StageVfxVertex ModelVertex = ArrayModelVertex[FirstVertex + V];
                Vector2 Uv = new Vector2(ModelVertex.Uv.X, ModelVertex.Uv.Y);
                Vector2 PushUv = Vector2.Zero;
                if (BasePlace != null)
                {
                    Vector2 BaseUv = BasePlace.Move(Uv);
                    Uv = PicturePlace.Move(BaseUv);
                    PushUv = PushPlace.Move(BaseUv);
                }
                else
                {
                    if (PicturePlace != null)
                    {
                        Uv = PicturePlace.Move(Uv);
                    }

                    if (PushPlace != null)
                    {
                        PushUv = PushPlace.Move(Uv);
                    }
                }

                ModelVertex.Position = Vector3.Transform(ModelVertex.Position, World);
                ModelVertex.Normal = Vector3.TransformNormal(ModelVertex.Normal, NormalWorld);
                ModelVertex.Color *= ModelColor;
                ModelVertex.Uv = new Vector4(Uv, PushUv.X, PushUv.Y);
                ArrayVertex[VertexCount + V] = ModelVertex;
            }

            VertexCount += PictureVertexCount;
            TriangleCount += ModelIndexCount / 3;
        }

        private void AddMember(Matrix World, Matrix NormalWorld, Vector4 ModelColor)
        {
            Vector2 PictureStart = Vector2.Zero;
            Vector2 PictureAcross = Vector2.UnitX;
            Vector2 PictureDown = Vector2.UnitY;
            if (PicturePlace != null)
            {
                PictureStart = PicturePlace.Move(Vector2.Zero);
                PictureAcross = PicturePlace.Move(Vector2.UnitX) - PictureStart;
                PictureDown = PicturePlace.Move(Vector2.UnitY) - PictureStart;
            }

            Flock.Add(new StageVfxMember(World, NormalWorld, ModelColor, PictureStart, PictureAcross, PictureDown));
        }

        public void Dispose()
        {
            if (Flock != null)
            {
                Flock.Dispose();
            }
        }

        /// <summary>
        /// Where the layer stands in the scene.
        /// </summary>
        public Matrix GetWorld(StageVfxView View, float LayerTime, Matrix EffectWorld)
        {
            return GetWorld(View, Facing, TurnOrder, Place, Turn, Size, Vector3.Zero, Vector3.Zero, Vector3.Zero, LayerTime, EffectWorld);
        }

        // What turns to the camera takes the place and the size of what carries it, not its turn.
        private static Matrix GetWorld(StageVfxView View, StageVfxView.Facings Facing, string TurnOrder, StageVfxCurve Place, StageVfxCurve Turn, StageVfxCurve Size,
            Vector3 AddedPlace, Vector3 AddedTurn, Vector3 AddedSize, float Time, Matrix CarrierWorld)
        {
            Matrix World = Matrix.Identity;
            Vector3 Position = Vector3.Zero;
            if (Size != null)
            {
                World = Matrix.CreateScale(Size.GetVector(Time) + AddedSize);
            }

            if (Turn != null)
            {
                World *= GetTurn(TurnOrder, Turn.GetVector(Time) + AddedTurn);
            }

            if (Place != null)
            {
                Position = Place.GetVector(Time) + AddedPlace;
            }

            if (Facing == StageVfxView.Facings.None)
            {
                World.Translation = Position;
                return World * CarrierWorld;
            }

            if (Facing == StageVfxView.Facings.OnCamera)
            {
                World.Translation = Position;
                return World * View.CameraWorld;
            }

            Position = Vector3.Transform(Position, CarrierWorld);
            Matrix CarrierScale = Matrix.CreateScale(CarrierWorld.Right.Length(), CarrierWorld.Up.Length(), CarrierWorld.Backward.Length());
            if (Facing == StageVfxView.Facings.OwnAxis)
            {
                // Only its height keeps its own turn.
                Vector3 Axis = Vector3.TransformNormal(Vector3.TransformNormal(Vector3.Up, World), CarrierWorld);
                Vector3 OwnSize = Vector3.One;
                if (Size != null)
                {
                    OwnSize = Size.GetVector(Time) + AddedSize;
                }

                World = Matrix.CreateScale(OwnSize) * CarrierScale * View.GetTurnAround(Axis, Position);
                World.Translation = Position;
                return World;
            }

            // What the lens makes doesn't grow with what carries it.
            if (Facing != StageVfxView.Facings.Lens)
            {
                World *= CarrierScale;
            }

            World *= View.GetTurn(Facing, Position);
            World.Translation = Position;
            return World;
        }

        private static Matrix GetTurn(string TurnOrder, Vector3 Angles)
        {
            Matrix WholeTurn = Matrix.Identity;
            foreach (char Axis in TurnOrder)
            {
                switch (Axis)
                {
                    case 'X':
                        WholeTurn *= Matrix.CreateRotationX(Angles.X);
                        break;

                    case 'Y':
                        WholeTurn *= Matrix.CreateRotationY(Angles.Y);
                        break;

                    default:
                        WholeTurn *= Matrix.CreateRotationZ(Angles.Z);
                        break;
                }
            }

            return WholeTurn;
        }

        // From the tail of the spark to its head, its width turned to the camera.
        private Matrix GetStreakWorld(StageVfxView View, StageVfxCopy Copy, float Age, Matrix LayerWorld)
        {
            Vector3 Head = Vector3.Transform(Copy.Place.GetVector(Age), LayerWorld);
            Vector3 Tail = Vector3.Transform(Copy.Tail.GetVector(Age), LayerWorld);
            Vector3 Across = Vector3.Cross(Head - Tail, View.CameraPosition - Head);
            if (Across.LengthSquared() > 0)
            {
                Across = Vector3.Normalize(Across) * Math.Max(StreakWidth * LayerWorld.Right.Length(), View.GetPixelSize(Head));
            }

            Matrix World = Matrix.Identity;
            World.Right = Head - Tail;
            World.Up = Across;
            World.Translation = Tail;
            return World;
        }

        public Vector4 GetPush(float LayerTime)
        {
            return new Vector4(Push.GetValue(LayerTime).X, 0, 0, 0);
        }

        public Vector4 GetPushSize(float LayerTime)
        {
            return PushSize.GetValue(LayerTime);
        }

        public Vector4 GetPushMove(float LayerTime)
        {
            return PushMove.GetValue(LayerTime);
        }

        /// <summary>
        /// How much a glass bends along its normal and how big it shows what is behind it, for the shader.
        /// </summary>
        public Vector2 GetBend(float LayerTime)
        {
            return new Vector2(BendNormal.GetValue(LayerTime).X, BendSize.GetValue(LayerTime).X);
        }

        /// <summary>
        /// The point of the screen a blur starts from, from 0 to 1.
        /// </summary>
        public Vector2 GetCenter(float LayerTime)
        {
            Vector4 CenterValue = Center.GetValue(LayerTime);
            return new Vector2(CenterValue.X, CenterValue.Y);
        }

        public float GetStrength(float LayerTime)
        {
            return Strength.GetValue(LayerTime).X;
        }

        public float GetReach(float LayerTime)
        {
            return Reach.GetValue(LayerTime).X;
        }

        /// <summary>
        /// How fast a light fades with the distance, before it stops at its reach.
        /// </summary>
        public float GetFade(float LayerTime)
        {
            return Fade.GetValue(LayerTime).X;
        }

        /// <summary>
        /// What a filter does to the finished picture: how much of its colours goes away, then the light and the contrast it adds.
        /// </summary>
        public Vector3 GetFilter(float LayerTime)
        {
            return Filter.GetVector(LayerTime);
        }

        /// <summary>
        /// How the picture of an aura is moved: its place and size, then its turn.
        /// </summary>
        public Vector2 MoveUv(float LayerTime, Vector2 Uv)
        {
            PicturePlace.Read(LayerTime);
            return PicturePlace.Move(Uv);
        }

        /// <summary>
        /// The same for the picture that pushes the one of an aura, or that is seen in its glass.
        /// </summary>
        public Vector2 MovePushUv(float LayerTime, Vector2 Uv)
        {
            PushPlace.Read(LayerTime);
            return PushPlace.Move(MoveUv(LayerTime, Uv));
        }
    }
}
