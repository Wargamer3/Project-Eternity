using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class GroundContactMask
    {
        public const int Resolution = 128;
        public readonly float[] ArrayPressure;
        readonly Vector3[] ArraySurface;
        public Vector3 Center;
        public Vector3 Forward;
        public Vector3 Up;
        public float Span;

        public GroundContactMask()
        {
            ArrayPressure = new float[Resolution * Resolution];
            ArraySurface = new Vector3[Resolution * Resolution];
        }


        public Vector3 Surface(float X, float Y)
        {
            float U = (X / Span + 0.5f) * (Resolution - 1);
            float V = (Y / Span + 0.5f) * (Resolution - 1);
            if (U < 1 || V < 1 || U >= Resolution - 2 || V >= Resolution - 2)
            {
                return Vector3.Zero;
            }
            int Column = Convert.ToInt32(Math.Floor(U));
            int Row = Convert.ToInt32(Math.Floor(V));
            int Pixel = Row * Resolution + Column;
            Vector3 Lower = Vector3.Lerp(ArraySurface[Pixel], ArraySurface[Pixel + 1], U - Column);
            Vector3 Upper = Vector3.Lerp(ArraySurface[Pixel + Resolution], ArraySurface[Pixel + Resolution + 1], U - Column);
            return Vector3.Lerp(Lower, Upper, V - Row);
        }

        internal void SoftenPressure(int Passes)
        {
            float[] ArrayBlur = new float[ArrayPressure.Length];
            for (int P = 0; P < Passes; P++)
            {
                for (int R = 1; R < Resolution - 1; R++)
                {
                    for (int C = 1; C < Resolution - 1; C++)
                    {
                        int Pixel = R * Resolution + C;
                        ArrayBlur[Pixel] = (
                            ArrayPressure[Pixel] * 4 + ArrayPressure[Pixel - 1] + ArrayPressure[Pixel + 1] + ArrayPressure[Pixel - Resolution] + ArrayPressure[Pixel + Resolution]) / 8f;
                    }
                }
                Array.Copy(ArrayBlur, ArrayPressure, ArrayBlur.Length);
            }
        }

        internal void PrepareSurface(float RimStrength)
        {
            float[] ArrayHeight = new float[ArrayPressure.Length];
            for (int R = 4; R < Resolution - 4; R++)
            {
                for (int C = 4; C < Resolution - 4; C++)
                {
                    int Pixel = R * Resolution + C;
                    float Pressure = ArrayPressure[Pixel];
                    float Around = ArrayPressure[Pixel - 4] + ArrayPressure[Pixel + 4] + ArrayPressure[Pixel - Resolution * 4] + ArrayPressure[Pixel + Resolution * 4];
                    ArrayHeight[Pixel] = -Pressure + Math.Max(0f, Around * 0.25f - Pressure) * RimStrength;
                }
            }
            float GradientScale = (Resolution - 1) / (2f * Span);
            for (int R = 1; R < Resolution - 1; R++)
            {
                for (int C = 1; C < Resolution - 1; C++)
                {
                    int Pixel = R * Resolution + C;
                    ArraySurface[Pixel] = new Vector3(ArrayHeight[Pixel], (ArrayHeight[Pixel + 1] - ArrayHeight[Pixel - 1]) * GradientScale, (ArrayHeight[Pixel + Resolution] - ArrayHeight[Pixel - Resolution]) * GradientScale);
                }
            }
        }
        internal static void Rasterize(Vector3 A, Vector3 B, Vector3 C, Vector3 Center, float Span, float[] ArraySurface)
        {
            int Size = GroundContactMask.Resolution;
            Vector2 EdgeB = new Vector2(B.X - A.X, B.Y - A.Y);
            Vector2 EdgeC = new Vector2(C.X - A.X, C.Y - A.Y);
            float Area = EdgeB.X * EdgeC.Y - EdgeB.Y * EdgeC.X;
            if (Math.Abs(Area) < 0.000001f)
            {
                return;
            }
            float PixelScale = (Size - 1) / Span;
            int FirstColumn = Math.Max(0, Convert.ToInt32(Math.Floor((Math.Min(A.X, Math.Min(B.X, C.X)) - Center.X + Span * 0.5f) * PixelScale)));
            int LastColumn = Math.Min(Size - 1, Convert.ToInt32(Math.Ceiling((Math.Max(A.X, Math.Max(B.X, C.X)) - Center.X + Span * 0.5f) * PixelScale)));
            int FirstRow = Math.Max(0, Convert.ToInt32(Math.Floor((Math.Min(A.Y, Math.Min(B.Y, C.Y)) - Center.Y + Span * 0.5f) * PixelScale)));
            int LastRow = Math.Min(Size - 1, Convert.ToInt32(Math.Ceiling((Math.Max(A.Y, Math.Max(B.Y, C.Y)) - Center.Y + Span * 0.5f) * PixelScale)));
            for (int R = FirstRow; R <= LastRow; R++)
            {
                for (int I = FirstColumn; I <= LastColumn; I++)
                {
                    float X = Center.X + (I / Convert.ToSingle(Size - 1) - 0.5f) * Span - A.X;
                    float Y = Center.Y + (R / Convert.ToSingle(Size - 1) - 0.5f) * Span - A.Y;
                    float U = (X * EdgeC.Y - Y * EdgeC.X) / Area;
                    float V = (EdgeB.X * Y - EdgeB.Y * X) / Area;
                    if (U >= 0 && V >= 0 && U + V <= 1)
                    {
                        int Pixel = R * Size + I;
                        ArraySurface[Pixel] = Math.Min(ArraySurface[Pixel], A.Z + (B.Z - A.Z) * U + (C.Z - A.Z) * V);
                    }
                }
            }
        }
    }

    // Orthographic software capture avoids changing render targets while a character loads.
    // The nearest sole surface supplies the contact shape, including separated heels.
    public sealed class FootprintSoles
    {
        static readonly Dictionary<string, FootprintSoles> DicModels;
        public GroundContactMask Left;
        public GroundContactMask Right;

        static FootprintSoles()
        {
            DicModels = new Dictionary<string, FootprintSoles>(StringComparer.OrdinalIgnoreCase);
        }


        // A body read in the background loads its soles on the same worker, so the game thread finds them here.
        public static FootprintSoles Load(string Path)
        {
            FootprintSoles Soles;
            lock (DicModels)
            {
                if (DicModels.TryGetValue(Path, out Soles))
                {
                    return Soles;
                }
            }
            ModelRoot Root = ModelRoot.Load(Path);
            Soles = new FootprintSoles();
            Soles.Left = Capture(Root, "Left");
            Soles.Right = Capture(Root, "Right");
            lock (DicModels)
            {
                DicModels[Path] = Soles;
            }
            return Soles;
        }

        static Node Bone(ModelRoot Root, string Name)
        {
            foreach (Node Joint in Root.LogicalNodes)
            {
                if (Joint.Name == Name || (!string.IsNullOrEmpty(Joint.Name) && Joint.Name.EndsWith(":" + Name, StringComparison.Ordinal)))
                {
                    return Joint;
                }
            }
            return null;
        }

        static GroundContactMask Capture(ModelRoot Root, string Side)
        {
            Node Foot = Bone(Root, Side + "Foot");
            Node Toe = Bone(Root, Side + "ToeBase");
            Node Head = Bone(Root, "Head");
            Node Hips = Bone(Root, "Hips");
            if (Foot == null || Toe == null || Head == null || Hips == null)
            {
                return null;
            }
            Vector3 Direction = Head.WorldMatrix.Translation - Hips.WorldMatrix.Translation;
            Vector3 Up = Vector3.UnitY * Math.Sign(Direction.Y);
            if (Math.Abs(Direction.Z) > Math.Abs(Direction.Y) && Math.Abs(Direction.Z) > Math.Abs(Direction.X))
            {
                Up = Vector3.UnitZ * Math.Sign(Direction.Z);
            }
            else if (Math.Abs(Direction.X) > Math.Abs(Direction.Y))
            {
                Up = Vector3.UnitX * Math.Sign(Direction.X);
            }
            Vector3 Forward = Toe.WorldMatrix.Translation - Foot.WorldMatrix.Translation;
            Forward = Vector3.Normalize(Forward - Up * Vector3.Dot(Forward, Up));
            Vector3 Right = Vector3.Normalize(Vector3.Cross(Forward, Up));
            List<Vector3> ListTriangles = new List<Vector3>();
            Vector3 Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (Node MeshNode in Root.LogicalNodes)
            {
                if (MeshNode.Mesh == null || MeshNode.Skin == null)
                {
                    continue;
                }
                List<bool> ListFootJoints = new List<bool>();
                foreach (Node Joint in MeshNode.Skin.Joints)
                {
                    bool IsFoot = false;
                    Node Parent = Joint;
                    while (Parent != null)
                    {
                        if (Parent == Foot)
                        {
                            IsFoot = true;
                            break;
                        }
                        Parent = Parent.VisualParent;
                    }
                    ListFootJoints.Add(IsFoot);
                }
                foreach (MeshPrimitive Primitive in MeshNode.Mesh.Primitives)
                {
                    Accessor Positions = Primitive.GetVertexAccessor("POSITION");
                    Accessor Joints = Primitive.GetVertexAccessor("JOINTS_0");
                    Accessor Weights = Primitive.GetVertexAccessor("WEIGHTS_0");
                    Accessor Indices = Primitive.IndexAccessor;
                    if (Positions == null || Joints == null || Weights == null || Indices == null || Primitive.DrawPrimitiveType != PrimitiveType.TRIANGLES)
                    {
                        continue;
                    }
                    IList<Vector3> ListPositions = Positions.AsVector3Array();
                    IList<Vector4> ListJoints = Joints.AsVector4Array();
                    IList<Vector4> ListWeights = Weights.AsVector4Array();
                    IList<uint> ListIndices = Indices.AsIndicesArray();
                    for (int I = 0; I + 2 < ListIndices.Count; I += 3)
                    {
                        List<Vector3> ListPoints = new List<Vector3>(3);
                        for (int C = 0; C < 3; C++)
                        {
                            int Vertex = Convert.ToInt32(ListIndices[I + C]);
                            Vector4 Joint = ListJoints[Vertex];
                            Vector4 Weight = ListWeights[Vertex];
                            float FootWeight = JointWeight(ListFootJoints, Joint.X, Weight.X) + JointWeight(ListFootJoints, Joint.Y, Weight.Y);
                            FootWeight += JointWeight(ListFootJoints, Joint.Z, Weight.Z) + JointWeight(ListFootJoints, Joint.W, Weight.W);
                            if (FootWeight < 0.45f)
                            {
                                break;
                            }
                            Vector3 Position = ListPositions[Vertex];
                            Vector3 Point = SkinPoint(Position, MeshNode.Skin, Joint.X, Weight.X) + SkinPoint(Position, MeshNode.Skin, Joint.Y, Weight.Y);
                            Point += SkinPoint(Position, MeshNode.Skin, Joint.Z, Weight.Z) + SkinPoint(Position, MeshNode.Skin, Joint.W, Weight.W);
                            ListPoints.Add(new Vector3(Vector3.Dot(Point, Right), Vector3.Dot(Point, Forward), Vector3.Dot(Point, Up)));
                        }
                        if (ListPoints.Count == 3)
                        {
                            foreach (Vector3 Point in ListPoints)
                            {
                                Minimum = Vector3.Min(Minimum, Point);
                                Maximum = Vector3.Max(Maximum, Point);
                                ListTriangles.Add(Point);
                            }
                        }
                    }
                }
            }
            if (ListTriangles.Count == 0)
            {
                return null;
            }
            GroundContactMask Sole = new GroundContactMask();
            Sole.Span = Math.Max(Maximum.X - Minimum.X, Maximum.Y - Minimum.Y) * 1.15f;
            Vector3 Center = (Minimum + Maximum) * 0.5f;
            Matrix4x4 Inverse;
            Matrix4x4.Invert(Foot.WorldMatrix, out Inverse);
            Sole.Center = Vector3.Transform(Right * Center.X + Forward * Center.Y + Up * Minimum.Z, Inverse);
            Sole.Forward = Vector3.TransformNormal(Forward, Inverse);
            Sole.Up = Vector3.Normalize(Vector3.TransformNormal(Up, Inverse));
            float[] ArraySurface = new float[GroundContactMask.Resolution * GroundContactMask.Resolution];
            Array.Fill(ArraySurface, float.MaxValue);
            for (int T = 0; T < ListTriangles.Count; T += 3)
            {
                GroundContactMask.Rasterize(ListTriangles[T], ListTriangles[T + 1], ListTriangles[T + 2], Center, Sole.Span, ArraySurface);
            }
            for (int S = 0; S < ArraySurface.Length; S++)
            {
                if (ArraySurface[S] <= Minimum.Z + Sole.Span * 0.13f)
                {
                    float Rise = ArraySurface[S] - Minimum.Z;
                    Sole.ArrayPressure[S] = Math.Max(0f, 1f - Rise / (Sole.Span * 0.08f));
                }
            }
            Sole.SoftenPressure(4);
            Sole.PrepareSurface(.8f);
            return Sole;
        }

        static float JointWeight(List<bool> ListFootJoints, float Joint, float Weight)
        {
            if (Weight > 0 && ListFootJoints[Convert.ToInt32(Joint)])
            {
                return Weight;
            }
            return 0f;
        }

        static Vector3 SkinPoint(Vector3 Point, Skin Skin, float Joint, float Weight)
        {
            if (Weight <= 0f)
            {
                return Vector3.Zero;
            }
            int Index = Convert.ToInt32(Joint);
            Matrix4x4 Transform = Skin.InverseBindMatrices[Index] * Skin.Joints[Index].WorldMatrix;
            return Vector3.Transform(Point, Transform) * Weight;
        }

    }
}
