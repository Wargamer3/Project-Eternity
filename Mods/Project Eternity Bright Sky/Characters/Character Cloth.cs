using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CCloth: a piece of cloth a character wears (Toan's turban tail and poncho, Goro's mantle, Ungaga's cloths), which the export describes in
    /// the extras "dcCloth" of the node whose mesh it stands for. A grid of points hangs by its first column from the node. Each tick
    /// (CCloth::Step) every point is pulled toward its rest place on the node and carried by a share of the node's movement, four passes keep the
    /// grid's lengths, the boxes push the points out, then gravity, the wind, the damping and the floor make the speeds. The points are in the world.
    /// </summary>
    public class CharacterCloth
    {
        private const string ClothName = "dcCloth";
        private const string BaseColorChannel = "BaseColor";
        private const int LargestSize = 16;

        /// <summary>
        /// Past this distance in one tick the cloth moves with the node, without swinging.
        /// </summary>
        private const float CarriedDistance = 10f;
        private const int LengthPasses = 4;
        private const float FirstColumnPull = 0.3f;
        private const float ColumnPullRange = 0.2f;
        private const float RowPull = 0.5f;
        private const float EdgeOnDamping = 0.6f;
        private const float FloorDamping = 0.4f;
        private const float NoFriction = -1f;

        public readonly string NodeName;
        public readonly int MaterialIndex;
        public readonly bool IsAlphaTested;
        public readonly List<CharacterClothBox> ListBox;
        public Texture2D ClothTexture;

        /// <summary>
        /// The mesh as the export has it: each vertex's point on the grid and its place on the picture, and the triangles.
        /// </summary>
        public readonly int[] ArrayGridPoint;
        public readonly Vector2[] ArrayTexturePosition;
        public readonly short[] ArrayTriangleVertex;

        private readonly int RowCount;
        private readonly int ColumnCount;
        private readonly float NormalScale;
        private readonly float WindEffect;
        private readonly Vector3 Follow;
        private readonly Vector3 Stiffness;
        private readonly Vector3 Gravity;
        private readonly Vector3 Anchor;
        private readonly Vector3[,] ArrayHome;
        private readonly float[,] ArrayRowLength;
        private readonly float[,] ArrayColumnLength;
        private readonly Vector3[,] ArrayPoint;
        private readonly Vector3[,] ArrayLastPoint;
        private readonly Vector3[,] ArrayWorldHome;
        private readonly Vector3[,] ArraySpeed;
        private readonly Vector3[,] ArrayNormal;
        private Vector3 LastAnchor;

        private CharacterCloth(Node ClothNode, JsonObject Definition, MeshPrimitive Surface, int[] ArrayGridPoint)
        {
            NodeName = ClothNode.Name;
            MaterialIndex = Surface.Material.LogicalIndex;
            IsAlphaTested = Surface.Material.Alpha != AlphaMode.OPAQUE;
            this.ArrayGridPoint = ArrayGridPoint;
            ClothTexture = null;
            RowCount = GetInteger(Definition["gridRows"]);
            ColumnCount = GetInteger(Definition["gridColumns"]);
            NormalScale = GetNumber(Definition["normalScale"]);
            WindEffect = GetNumber(Definition["windEffect"]);
            Follow = GetVector(Definition["follow"]);
            Stiffness = GetVector(Definition["stiffness"]);
            Gravity = GetVector(Definition["gravity"]);
            ListBox = new List<CharacterClothBox>();
            JsonArray ArrayBox = Definition["bounds"] as JsonArray;
            if (ArrayBox != null)
            {
                foreach (JsonNode ActiveBox in ArrayBox)
                {
                    ListBox.Add(new CharacterClothBox(ActiveBox["node"].GetValue<string>(), GetVector(ActiveBox["up"]), GetVector(ActiveBox["from"]),
                        GetVector(ActiveBox["to"]), GetVector(ActiveBox["extent"]), GetNumber(ActiveBox["friction"])));
                }
            }

            IList<System.Numerics.Vector2> ListTexturePosition = Surface.GetVertexAccessor("TEXCOORD_0").AsVector2Array();
            ArrayTexturePosition = new Vector2[ArrayGridPoint.Length];
            for (int V = 0; V < ArrayTexturePosition.Length; ++V)
            {
                ArrayTexturePosition[V] = new Vector2(ListTexturePosition[V].X, ListTexturePosition[V].Y);
            }

            IList<uint> ListTriangleVertex = Surface.IndexAccessor.AsIndicesArray();
            ArrayTriangleVertex = new short[ListTriangleVertex.Count];
            for (int I = 0; I < ArrayTriangleVertex.Length; ++I)
            {
                ArrayTriangleVertex[I] = (short)ListTriangleVertex[I];
            }

            ArrayHome = new Vector3[RowCount, ColumnCount];
            ArrayRowLength = new float[RowCount, ColumnCount];
            ArrayColumnLength = new float[RowCount, ColumnCount];
            ArrayPoint = new Vector3[RowCount, ColumnCount];
            ArrayLastPoint = new Vector3[RowCount, ColumnCount];
            ArrayWorldHome = new Vector3[RowCount, ColumnCount];
            ArraySpeed = new Vector3[RowCount, ColumnCount];
            ArrayNormal = new Vector3[RowCount, ColumnCount];
            LastAnchor = Vector3.Zero;

            JsonArray ArrayHomeValue = (JsonArray)Definition["home"];
            for (int R = 0; R < RowCount; ++R)
            {
                for (int C = 0; C < ColumnCount; ++C)
                {
                    int Value = (R * ColumnCount + C) * 3;
                    ArrayHome[R, C] = new Vector3(GetNumber(ArrayHomeValue[Value]), GetNumber(ArrayHomeValue[Value + 1]), GetNumber(ArrayHomeValue[Value + 2]));
                }
            }

            Anchor = GetAnchor();
            ReadLengths();
        }

        /// <summary>
        /// The cloths of a model, in the file's order. One without its whole description is left as the still mesh it stands for.
        /// </summary>
        public static List<CharacterCloth> Load(GraphicsDevice g, ModelRoot Root)
        {
            List<CharacterCloth> ListCloth = new List<CharacterCloth>();
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                CharacterCloth NewCloth = Read(ActiveNode);
                if (NewCloth == null)
                {
                    continue;
                }

                Material ClothMaterial = ActiveNode.Mesh.Primitives[0].Material;
                MaterialChannel? BaseColor = ClothMaterial.FindChannel(BaseColorChannel);
                if (!BaseColor.HasValue || BaseColor.Value.Texture == null || BaseColor.Value.Texture.PrimaryImage == null)
                {
                    continue;
                }

                GltfImage ClothImage = new GltfImage(g, BaseColor.Value.Texture.PrimaryImage.Content.Content.ToArray(), ClothMaterial.Name,
                    GltfImage.ColorProcessings.Straight, 0f);
                NewCloth.ClothTexture = ClothImage.Texture;
                ListCloth.Add(NewCloth);
            }

            return ListCloth;
        }

        /// <summary>
        /// Whether a model wears any.
        /// </summary>
        public static bool HasCloths(ModelRoot Root)
        {
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (Read(ActiveNode) != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The cloth a node stands for, its picture not loaded, or null for a node that is none.
        /// </summary>
        public static CharacterCloth Read(Node ClothNode)
        {
            JsonObject Extras = ClothNode.Extras as JsonObject;
            if (Extras == null || ClothNode.Mesh == null || ClothNode.Mesh.Primitives.Count != 1)
            {
                return null;
            }

            JsonObject Definition = Extras[ClothName] as JsonObject;
            MeshPrimitive Surface = ClothNode.Mesh.Primitives[0];
            int[] ArrayGridPoint = GetGridPoints(Definition, Surface);
            if (ArrayGridPoint == null)
            {
                return null;
            }

            return new CharacterCloth(ClothNode, Definition, Surface, ArrayGridPoint);
        }

        /// <summary>
        /// The grid point of each vertex of the mesh, or null when the description lacks one.
        /// </summary>
        private static int[] GetGridPoints(JsonObject Definition, MeshPrimitive Surface)
        {
            if (Definition == null || Surface.Material == null || Surface.IndexAccessor == null || Surface.GetVertexAccessor("TEXCOORD_0") == null)
            {
                return null;
            }

            int Rows = GetInteger(Definition["gridRows"]);
            int Columns = GetInteger(Definition["gridColumns"]);
            JsonArray ArrayHomeValue = Definition["home"] as JsonArray;
            JsonArray ArraySurface = Definition["primitives"] as JsonArray;
            if (Rows < 2 || Columns < 2 || Rows > LargestSize || Columns > LargestSize || ArrayHomeValue == null || ArrayHomeValue.Count != Rows * Columns * 3
                || ArraySurface == null || ArraySurface.Count != 1)
            {
                return null;
            }

            JsonArray ArrayPointValue = ArraySurface[0] as JsonArray;
            if (ArrayPointValue == null || ArrayPointValue.Count != Surface.GetVertexAccessor("POSITION").Count)
            {
                return null;
            }

            int[] ArrayGridPoint = new int[ArrayPointValue.Count];
            for (int V = 0; V < ArrayGridPoint.Length; ++V)
            {
                ArrayGridPoint[V] = GetInteger(ArrayPointValue[V]);
                if (ArrayGridPoint[V] < 0 || ArrayGridPoint[V] >= Rows * Columns)
                {
                    return null;
                }
            }

            return ArrayGridPoint;
        }

        private static int GetInteger(JsonNode Value)
        {
            if (Value == null)
            {
                return 0;
            }

            return Value.GetValue<int>();
        }

        private static float GetNumber(JsonNode Value)
        {
            if (Value == null)
            {
                return 0f;
            }

            return Value.GetValue<float>();
        }

        private static Vector3 GetVector(JsonNode Value)
        {
            return new Vector3(GetNumber(Value[0]), GetNumber(Value[1]), GetNumber(Value[2]));
        }

        /// <summary>
        /// CCloth::Initialize: the point whose movement the cloth follows, the middle of the first row's first places, as many as there are rows.
        /// </summary>
        private Vector3 GetAnchor()
        {
            Vector3 Sum = Vector3.Zero;
            for (int P = 0; P < RowCount && P < ColumnCount; ++P)
            {
                Sum += ArrayHome[0, P];
            }

            return Sum / RowCount;
        }

        /// <summary>
        /// CCloth::Initialize: each point's length to the row before it (the next one for the first two rows) and to the next column (the one
        /// before for the last).
        /// </summary>
        private void ReadLengths()
        {
            for (int R = 0; R < RowCount; ++R)
            {
                int OtherRow = R + 1;
                if (R > 1 || R + 1 >= RowCount)
                {
                    OtherRow = R - 1;
                }

                for (int C = 0; C < ColumnCount; ++C)
                {
                    int OtherColumn = C + 1;
                    if (OtherColumn >= ColumnCount)
                    {
                        OtherColumn = C - 1;
                    }

                    ArrayRowLength[R, C] = Vector3.Distance(ArrayHome[R, C], ArrayHome[OtherRow, C]);
                    ArrayColumnLength[R, C] = Vector3.Distance(ArrayHome[R, C], ArrayHome[R, OtherColumn]);
                }
            }
        }

        public Vector3 GetPoint(int GridPoint)
        {
            return ArrayPoint[GridPoint / ColumnCount, GridPoint % ColumnCount];
        }

        public Vector3 GetNormal(int GridPoint)
        {
            return ArrayNormal[GridPoint / ColumnCount, GridPoint % ColumnCount];
        }

        /// <summary>
        /// Goes on from the same cloth of another model of the character.
        /// </summary>
        public void Take(CharacterCloth Other)
        {
            if (Other.RowCount != RowCount || Other.ColumnCount != ColumnCount)
            {
                return;
            }

            Array.Copy(Other.ArrayPoint, ArrayPoint, ArrayPoint.Length);
            Array.Copy(Other.ArrayLastPoint, ArrayLastPoint, ArrayLastPoint.Length);
            Array.Copy(Other.ArraySpeed, ArraySpeed, ArraySpeed.Length);
            Array.Copy(Other.ArrayNormal, ArrayNormal, ArrayNormal.Length);
            LastAnchor = Other.LastAnchor;
        }

        /// <summary>
        /// CCloth::Clear: every point at rest on the node.
        /// </summary>
        public void Clear(Matrix NodeWorld)
        {
            LastAnchor = Vector3.Transform(Anchor, NodeWorld);
            for (int R = 0; R < RowCount; ++R)
            {
                for (int C = 0; C < ColumnCount; ++C)
                {
                    ArraySpeed[R, C] = Vector3.Zero;
                    ArrayPoint[R, C] = Vector3.Transform(ArrayHome[R, C], NodeWorld);
                    ArrayLastPoint[R, C] = ArrayPoint[R, C];
                    ArrayWorldHome[R, C] = ArrayPoint[R, C];
                }
            }

            UpdateNormals();
        }

        /// <summary>
        /// CCloth::Step: one tick on the node's world matrix, the boxes already placed. Wind is the wind's force this tick.
        /// </summary>
        public void Step(Matrix NodeWorld, Vector3 Wind, bool HasFloor, float FloorHeight)
        {
            Vector3 NewAnchor = Vector3.Transform(Anchor, NodeWorld);
            Vector3 Movement = NewAnchor - LastAnchor;
            LastAnchor = NewAnchor;
            bool IsCarried = Movement.Length() > CarriedDistance;
            if (IsCarried)
            {
                for (int R = 0; R < RowCount; ++R)
                {
                    for (int C = 0; C < ColumnCount; ++C)
                    {
                        ArrayPoint[R, C] += Movement;
                    }
                }
            }
            else
            {
                PullToNode(NodeWorld, Movement * Follow);
                KeepLengths();
            }

            for (int R = 0; R < RowCount; ++R)
            {
                for (int C = 0; C < ColumnCount; ++C)
                {
                    float Friction = PushOut(R, C);
                    StepSpeed(R, C, Friction, Wind * WindEffect, IsCarried, HasFloor, FloorHeight);
                }
            }

            UpdateNormals();
        }

        /// <summary>
        /// Every point moves by its speed and by a pull: the node's movement and a spring toward its rest place. The speed keeps minus the pull,
        /// which the movement of the tick then gives back.
        /// </summary>
        private void PullToNode(Matrix NodeWorld, Vector3 Movement)
        {
            for (int R = 0; R < RowCount; ++R)
            {
                for (int C = 0; C < ColumnCount; ++C)
                {
                    ArrayWorldHome[R, C] = Vector3.Transform(ArrayHome[R, C], NodeWorld);
                    Vector3 Pull = Movement + (ArrayWorldHome[R, C] - ArrayPoint[R, C]) * Stiffness;
                    ArrayPoint[R, C] += ArraySpeed[R, C] + Pull;
                    ArraySpeed[R, C] = -Pull;
                }
            }
        }

        private void KeepLengths()
        {
            for (int P = 0; P < LengthPasses; ++P)
            {
                for (int C = 0; C < ColumnCount - 1; ++C)
                {
                    float ColumnPull = FirstColumnPull + ColumnPullRange * C / ColumnCount;
                    for (int R = 0; R < RowCount; ++R)
                    {
                        if (R > 1)
                        {
                            Bind(ref ArrayPoint[R, C], ref ArrayPoint[R - 2, C], 2f * ArrayRowLength[R, C], RowPull);
                        }

                        Bind(ref ArrayPoint[R, C], ref ArrayPoint[R, C + 1], ArrayColumnLength[R, C], ColumnPull);
                    }
                }

                for (int R = 0; R < RowCount; ++R)
                {
                    ArrayPoint[R, 0] = ArrayWorldHome[R, 0];
                }
            }
        }

        /// <summary>
        /// StretchBind2: both points go toward their length apart, the first by FirstShare of what is over or missing, the second by the rest.
        /// </summary>
        private static void Bind(ref Vector3 First, ref Vector3 Second, float Length, float FirstShare)
        {
            Vector3 Difference = First - Second;
            float Distance = Difference.Length();
            if (Distance <= 0f)
            {
                return;
            }

            Vector3 Slack = Difference * (1f - Length / Distance);
            First -= Slack * FirstShare;
            Second += Slack * (1f - FirstShare);
        }

        /// <summary>
        /// The boxes the point is in put it at the middle of the places each gives it. The friction is theirs, or NoFriction. The first column stays.
        /// </summary>
        private float PushOut(int Row, int Column)
        {
            if (Column == 0)
            {
                return NoFriction;
            }

            int HitCount = 0;
            float FrictionSum = 0f;
            Vector3 PointSum = Vector3.Zero;
            foreach (CharacterClothBox ActiveBox in ListBox)
            {
                Vector3 PushedPoint;
                if (ActiveBox.PushOut(ArrayPoint[Row, Column], out PushedPoint))
                {
                    ++HitCount;
                    PointSum += PushedPoint;
                    FrictionSum += ActiveBox.Friction;
                }
            }

            if (HitCount == 0)
            {
                return NoFriction;
            }

            ArrayPoint[Row, Column] = PointSum / HitCount;
            return FrictionSum / HitCount;
        }

        /// <summary>
        /// The speed takes the tick's movement, gravity and the wind by how much the cloth faces its movement, which also damps it.
        /// </summary>
        private void StepSpeed(int Row, int Column, float Friction, Vector3 Wind, bool IsCarried, bool HasFloor, float FloorHeight)
        {
            Vector3 Speed = ArraySpeed[Row, Column] + Gravity + ArrayPoint[Row, Column] - ArrayLastPoint[Row, Column];
            ArrayLastPoint[Row, Column] = ArrayPoint[Row, Column];
            if (IsCarried)
            {
                ArraySpeed[Row, Column] = Vector3.Zero;
                return;
            }

            float Facing = Math.Abs(Vector3.Dot(GetUnit(Speed), ArrayNormal[Row, Column]));
            Speed = (Speed + Wind * Facing) * Math.Min(EdgeOnDamping + 1f - Facing, 1f);
            if (Friction > 0f)
            {
                Speed *= Friction;
            }

            if (HasFloor && ArrayPoint[Row, Column].Y <= FloorHeight)
            {
                ArrayPoint[Row, Column].Y = FloorHeight;
                Speed.X *= FloorDamping;
                Speed.Z *= FloorDamping;
            }

            ArraySpeed[Row, Column] = Speed;
        }

        private void UpdateNormals()
        {
            for (int R = 0; R < RowCount; ++R)
            {
                for (int C = 0; C < ColumnCount; ++C)
                {
                    Vector3 Point = ArrayPoint[R, C];
                    Vector3 NextRow = ArrayPoint[Math.Min(R + 1, RowCount - 1), C] - Point;
                    Vector3 PreviousRow = ArrayPoint[Math.Max(R - 1, 0), C] - Point;
                    Vector3 PreviousColumn = ArrayPoint[R, Math.Max(C - 1, 0)] - Point;
                    Vector3 NextColumn = ArrayPoint[R, Math.Min(C + 1, ColumnCount - 1)] - Point;
                    Vector3 Sum = Vector3.Cross(NextColumn, NextRow) + Vector3.Cross(PreviousRow, NextColumn) + Vector3.Cross(PreviousColumn, PreviousRow)
                        + Vector3.Cross(NextRow, PreviousColumn);
                    ArrayNormal[R, C] = GetUnit(Sum * NormalScale);
                }
            }
        }

        private static Vector3 GetUnit(Vector3 Value)
        {
            float Length = Value.Length();
            if (Length <= 0f)
            {
                return Vector3.Zero;
            }

            return Value / Length;
        }
    }
}
