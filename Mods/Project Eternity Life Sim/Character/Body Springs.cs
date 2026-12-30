using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hair, skirt, and chest chains lag behind the body. Positions are kept in world space
    // so a jump, stop, or turn moves the anchor while the chain catches up.
    public class BodySprings
    {
        const float MaxStep = 0.05f;
        const float SnapDistance = 48f;
        // Map motion is in 32-unit tiles. The chains keep that fraction, or a step throws them through the body.
        const float Tile = 32f;
        const int Passes = 4;
        // How far a shape may be pushed before the colliders near it are gathered again, in world units.
        const float NearRoom = 4f;
        const string WeightTip = "\u9318";
        const string Chest = "\u80F8";
        const string ChestAdjust = "\u304A\u3063\u3071\u3044";

        // A cloak, or a long ribbon: its weight wins over the pose it was made in, so it hangs straight down whatever way the back leans.
        const string Cloak = "Cloak_";

        static readonly Regex Skirt;
        static readonly Regex UpperCloth;

        public Microsoft.Xna.Framework.Matrix World = Microsoft.Xna.Framework.Matrix.Identity;
        public float Seconds;
        public string SourcePath;
        // How hard the air pushes back what hangs when the body moves, for each unit of speed. 0 leaves the air still, so the cloth only follows the body.
        public float AirDrag;
        // How fast the air itself goes, in world units per second.
        public Vector3 Wind;
        // The fastest the air is felt, in world units per second: about the speed of a run, so that a long fall does not turn the cloth over.
        const float FastestAir = 7f * 32f;
        // The share of the change of speed the air takes up each second, so that a step or a stop does not jerk the cloth.
        const float AirFollow = 5f;
        Vector3 AirSpeed;

        bool Built;
        bool HasLastWorld;
        Matrix4x4 LastWorld = Matrix4x4.Identity;
        Chain[] Chains;
        Collider[] Colliders;
        Collider[][] Shapes;
        WorldCollider[] Obstacles;
        // The shapes of each bone that hangs, as this step finds them. Null for a bone without any.
        WorldProxy[][] ArrayProxiesByBone;
        // False for a bone whose pose has no clear turn: nothing pushes it.
        bool[] ArrayCanPush;
        // The colliders each shape of a bone can ever touch: neither those of the bone itself nor those its mask leaves out. Null for a bone without any shape.
        int[][][] ArrayTouchableByBone;
        // Those near the shape being pushed.
        int[] ArrayNear;
        readonly List<WorldCollider> ListFurnitureObstacles;
        readonly List<Structure> ListNearbyStructures;
        public int FurnitureColliderCount
        {
            get
            {
                return ListFurnitureObstacles.Count;
            }
        }
        public int FurnitureContactCount { get; private set; }
        int[] ParentOf;
        bool[] Posed;
        // Where the last step left each bone it moved, in the model. A collider on such a bone goes with the cloth, so that what lies over the cloth stays over it.
        Matrix4x4[] ArrayMovedModel;
        bool[] ArrayMoved;

        public int BodyColliderCount
        {
            get
            {
                return Colliders.Length;
            }
        }

        static BodySprings()
        {
            Skirt = new Regex("^Q_\\d+_\\d+$", RegexOptions.CultureInvariant);
            UpperCloth = new Regex("^WT_\\d+_\\d+$", RegexOptions.CultureInvariant);
        }


        public BodySprings()
        {
            Chains = Array.Empty<Chain>();
            Colliders = Array.Empty<Collider>();
            Shapes = Array.Empty<Collider[]>();
            Obstacles = Array.Empty<WorldCollider>();
            ArrayProxiesByBone = Array.Empty<WorldProxy[]>();
            ArrayCanPush = Array.Empty<bool>();
            ListFurnitureObstacles = new List<WorldCollider>();
            ListNearbyStructures = new List<Structure>();
            ParentOf = Array.Empty<int>();
            Posed = Array.Empty<bool>();
            ArrayMovedModel = Array.Empty<Matrix4x4>();
            ArrayMoved = Array.Empty<bool>();
        }


        public void GatherFurniture(PlayerCharacter Owner)
        {
            ListFurnitureObstacles.Clear();
            FurnitureContactCount = 0;
            MapInfo Map = Owner.SharedMapContex.CurrentMapInfo;
            if (Map == null)
            {
                return;
            }
            foreach (FurnitureItem LooseFurniture in Map.LooseFurniture)
            {
                AddFurniture(Owner, Map, LooseFurniture);
            }
            ListNearbyStructures.Clear();
            if (Map.Structures != null)
            {
                Xna.Vector2 Origin = StructureWorld.OriginOf(Map);
                float X = Origin.X + Owner.Position.X;
                float Y = Origin.Y + Owner.Position.Y;
                Map.Structures.Overlapping(X - 48f, Y - 48f, X + 48f, Y + 48f, ListNearbyStructures);
                foreach (Structure NearbyStructure in ListNearbyStructures)
                {
                    foreach (FurnitureItem StructureFurniture in NearbyStructure.Furniture)
                    {
                        AddFurniture(Owner, Map, StructureFurniture);
                    }
                }
            }
        }

        void AddFurniture(PlayerCharacter Owner, MapInfo Map, FurnitureItem Furniture)
        {
            bool Chair = !string.IsNullOrEmpty(Furniture.Interaction) && Furniture.Interaction.StartsWith("Chair", StringComparison.Ordinal);
            bool Bed = FurnitureUse.IsBed(Furniture) && Furniture.Interaction != "Tent";
            if (!Chair && !Bed)
            {
                return;
            }
            Xna.Vector3 Point = ChunkOrigin.PieceToChunk(Map, Furniture, Furniture.Position);
            float Reach = 32f + MathF.Max(Furniture.Width, Furniture.Length);
            if (Xna.Vector3.DistanceSquared(Point, Owner.Position) > Reach * Reach)
            {
                return;
            }
            Xna.Vector3 Origin = ChunkOrigin.ModelWorld(Point, ChunkOrigin.Near(Map));
            Matrix4x4 Transform = Matrix4x4.CreateRotationY(-Furniture.Angle) * Matrix4x4.CreateTranslation(Origin.X, Origin.Y, Origin.Z);
            float Width = Furniture.Width;
            float Length = Furniture.Length;
            float Height = Furniture.Height;
            if (Chair)
            {
                AddFurnitureBox(Transform, new Vector3(0f, Height * .41f, 0f), new Vector3(Width * .48f, Height * .03f, Length * .46f));
                AddFurnitureBox(Transform, new Vector3(0f, Height * .72f, -Length * .41f), new Vector3(Width * .48f, Height * .28f, Length * .045f));
                for (int X = -1; X <= 1; X += 2)
                {
                    for (int Z = -1; Z <= 1; Z += 2)
                    {
                        AddFurnitureBox(Transform, new Vector3(X * Width * .42f, Height * .20f, Z * Length * .39f), new Vector3(Width * .045f, Height * .20f, Length * .045f));
                    }
                }
            }
            else
            {
                float Surface = BedMotion.SurfaceHeight(Furniture);
                AddFurnitureBox(Transform, new Vector3(0f, Surface * .5f, 0f), new Vector3(Width * .48f, Surface * .5f, Length * .46f));
                AddFurnitureBox(Transform, new Vector3(0f, Height * .5f, -Length * .47f), new Vector3(Width * .48f, Height * .5f, Length * .025f));
            }
        }

        void AddFurnitureBox(Matrix4x4 Transform, Vector3 Center, Vector3 Half)
        {
            WorldCollider Box = new WorldCollider();
            Box.Kind = 2;
            Box.Bone = -1;
            Box.Half = Half;
            Box.ToWorld = Matrix4x4.CreateTranslation(Center) * Transform;
            Box.Valid = Matrix4x4.Invert(Box.ToWorld, out Box.Inverse);
            MeasureBox(ref Box);
            ListFurnitureObstacles.Add(Box);
        }

        public int GetClothColliderCount()
        {
            int Count = 0;
            foreach (Collider[] ArrayShapes in Shapes)
            {
                if (ArrayShapes != null)
                {
                    Count += ArrayShapes.Length;
                }
            }
            return Count;
        }

        public bool Apply(ArmatureInstance Armature)
        {
            if (Armature == null)
            {
                return false;
            }

            if (!Built)
            {
                Build(Armature);
                Built = true;
            }

            if (Chains.Length == 0)
            {
                return false;
            }

            return Step(Armature, ToNumerics(World), Seconds);
        }

        // The clip poses the skeleton. This moves the spring bones, and the skinned shader draws the mesh.
        public void Pose(GltfModel Model)
        {
            if (Model == null)
            {
                return;
            }

            ArmatureInstance Armature = Model.Armature;
            if (Armature == null)
            {
                return;
            }

            if (Model.ActiveAnimationName == null)
            {
                Armature.SetPoseTransforms();
            }

            Apply(Armature);
        }

        // Follows the speed of the body, before CarryWithTheBody forgets where it was.
        void FeelTheAir(Matrix4x4 WorldMatrix, float StepSeconds)
        {
            if (AirDrag <= 0f || !HasLastWorld || StepSeconds <= 0.000001f)
            {
                return;
            }

            Vector3 Moved = WorldMatrix.Translation - LastWorld.Translation;
            if (Moved.Length() > SnapDistance)
            {
                // The body was put somewhere else: it did not cross the air between the two places.
                return;
            }

            Vector3 Speed = Moved / StepSeconds - Wind;
            if (Speed.Length() > FastestAir)
            {
                Speed = Vector3.Normalize(Speed) * FastestAir;
            }

            AirSpeed = Vector3.Lerp(AirSpeed, Speed, Math.Min(1f, StepSeconds * AirFollow));
        }

        void CarryWithTheBody(Matrix4x4 WorldMatrix)
        {
            if (!HasLastWorld || !Matrix4x4.Invert(LastWorld, out Matrix4x4 InverseLast))
            {
                LastWorld = WorldMatrix;
                HasLastWorld = true;
                return;
            }

            Matrix4x4 Delta = InverseLast * WorldMatrix;
            float Follow = 1f - 1f / Tile;
            for (int C = 0; C < Chains.Length; C++)
            {
                Chain Strand = Chains[C];
                if (!Strand.Ready)
                {
                    continue;
                }

                for (int B = 0; B < Strand.Bones.Length; B++)
                {
                    Strand.Current[B] = Vector3.Lerp(Strand.Current[B], Vector3.Transform(Strand.Current[B], Delta), Follow);
                    Strand.Previous[B] = Vector3.Lerp(Strand.Previous[B], Vector3.Transform(Strand.Previous[B], Delta), Follow);
                }
            }

            LastWorld = WorldMatrix;
        }

        static Matrix4x4 ToNumerics(Microsoft.Xna.Framework.Matrix World)
        {
            return new Matrix4x4(World.M11, World.M12, World.M13, World.M14, World.M21, World.M22, World.M23, World.M24, World.M31, World.M32, World.M33, World.M34, World.M41, World.M42, World.M43, World.M44);
        }

        void Build(ArmatureInstance Armature)
        {
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            int Count = ListNodes.Count;
            Dictionary<NodeInstance, int> DicIndexOf = new Dictionary<NodeInstance, int>(Count);
            List<int>[] ArrayChildren = new List<int>[Count];
            ParentOf = new int[Count];
            Posed = new bool[Count];
            ArrayMovedModel = new Matrix4x4[Count];
            ArrayMoved = new bool[Count];
            for (int N = 0; N < Count; N++)
            {
                DicIndexOf[ListNodes[N]] = N;
                ArrayChildren[N] = new List<int>();
                ParentOf[N] = -1;
            }
        
        
            for (int N = 0; N < Count; N++)
            {
                NodeInstance Parent = ListNodes[N].VisualParent;
                if (Parent != null && DicIndexOf.TryGetValue(Parent, out int ParentIndex))
                {
                    ParentOf[N] = ParentIndex;
                    ArrayChildren[ParentIndex].Add(N);
                }
            }
        
        
            bool[] ArrayDynamic = new bool[Count];
            for (int D = 0; D < Count; D++)
            {
                ArrayDynamic[D] = IsNamedDynamic(ListNodes[D].Name);
            }
        
        
            for (int N = Count - 1; N >= 0; N--)
            {
                string Name = ListNodes[N].Name;
                if (ArrayDynamic[N] || string.IsNullOrEmpty(Name) || !Name.StartsWith("Ctr_", StringComparison.Ordinal))
                {
                    continue;
                }
        
        
                List<int> ListKids = ArrayChildren[N];
                for (int K = 0; K < ListKids.Count; K++)
                {
                    if (ArrayDynamic[ListKids[K]])
                    {
                        ArrayDynamic[N] = true;
                        break;
                    }
                }
            }
        
        
            List<Chain> ListFound = new List<Chain>();
            for (int D = 0; D < Count; D++)
            {
                if (!ArrayDynamic[D])
                {
                    continue;
                }
        
        
                int Parent = ParentOf[D];
                if (Parent >= 0 && ArrayDynamic[Parent])
                {
                    continue;
                }
        
        
                int[] ArrayBones = LongestStrand(D, ArrayDynamic, ArrayChildren);
                if (ArrayBones.Length == 0 || string.IsNullOrEmpty(ListNodes[ArrayBones[0]].Name))
                {
                    continue;
                }
        
        
                Tune(ListNodes[ArrayBones[0]].Name, out float Stiffness, out float Damping, out float Gravity);
                ListFound.Add(new Chain(Parent, ArrayBones, Stiffness, Damping, Gravity, !ListNodes[ArrayBones[0]].Name.Contains(Chest)));
            }
        
        
            Chains = ListFound.ToArray();
            Colliders = LoadColliders(ListNodes);
            Obstacles = new WorldCollider[Colliders.Length];
            ArrayProxiesByBone = new WorldProxy[Shapes.Length][];
            ArrayCanPush = new bool[Shapes.Length];
            ArrayTouchableByBone = new int[Shapes.Length][][];
            ArrayNear = new int[Colliders.Length];
            foreach (Chain Strand in Chains)
            {
                foreach (int Bone in Strand.Bones)
                {
                    if (Bone < Shapes.Length && Shapes[Bone] != null)
                    {
                        ArrayProxiesByBone[Bone] = new WorldProxy[Shapes[Bone].Length];
                        ArrayTouchableByBone[Bone] = new int[Shapes[Bone].Length][];
                        for (int S = 0; S < Shapes[Bone].Length; S++)
                        {
                            ArrayTouchableByBone[Bone][S] = GetTouchable(Bone, Shapes[Bone][S]);
                        }
                    }
                }
            }
        }

        bool Step(ArmatureInstance Armature, Matrix4x4 WorldMatrix, float StepSeconds)
        {
            if (!Matrix4x4.Invert(WorldMatrix, out Matrix4x4 Inverse))
            {
                return false;
            }

            if (StepSeconds < 0f)
            {
                StepSeconds = 0f;
            }
            else if (StepSeconds > MaxStep)
            {
                StepSeconds = MaxStep;
            }

            FeelTheAir(WorldMatrix, StepSeconds);
            CarryWithTheBody(WorldMatrix);

            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            PlaceObstacles(ListNodes, WorldMatrix);
            PlaceProxies(ListNodes, WorldMatrix);
            bool Write = false;
            for (int C = 0; C < Chains.Length; C++)
            {
                Chain Strand = Chains[C];
                Vector3 ParentModel;
                if (Strand.Parent >= 0)
                {
                    ParentModel = ListNodes[Strand.Parent].ModelMatrix.Translation;
                }
                else
                {
                    ParentModel = ListNodes[Strand.Bones[0]].ModelMatrix.Translation;
                }
                Vector3 Anchor = Vector3.Transform(ParentModel, WorldMatrix);
                for (int B = 0; B < Strand.Bones.Length; B++)
                {
                    Vector3 Model = ListNodes[Strand.Bones[B]].ModelMatrix.Translation;
                    Strand.ModelPose[B] = Model;
                    Strand.WorldPose[B] = Vector3.Transform(Model, WorldMatrix);
                }

                bool Reset = !Strand.Ready || Vector3.Distance(Anchor, Strand.LastAnchor) > SnapDistance;
                if (Reset || StepSeconds <= 0.000001f)
                {
                    if (Reset)
                    {
                        for (int B = 0; B < Strand.Bones.Length; B++)
                        {
                            Strand.Current[B] = Strand.WorldPose[B];
                            Strand.Previous[B] = Strand.WorldPose[B];
                            ArrayMoved[Strand.Bones[B]] = false;
                        }

                        Strand.LastAnchor = Anchor;
                        Strand.Ready = true;
                    }

                    Strand.Live = false;
                    continue;
                }

                float StepScale = StepSeconds * StepSeconds;
                for (int B = 0; B < Strand.Bones.Length; B++)
                {
                    Vector3 Offset = Strand.WorldPose[B] - Strand.Current[B];
                    Vector3 Accel = new Vector3(0f, -Strand.Gravity, 0f) + Offset * Strand.Stiffness;
                    if (Strand.FeelsAir)
                    {
                        Accel -= AirSpeed * AirDrag;
                    }

                    Vector3 Next = Strand.Current[B] + (Strand.Current[B] - Strand.Previous[B]) * Strand.Damping + Accel * StepScale;
                    Strand.Previous[B] = Strand.Current[B];
                    Strand.Current[B] = Next;
                }

                for (int P = 0; P < Passes; P++)
                {
                    float RootLength = Vector3.Distance(Strand.WorldPose[0], Anchor);
                    Strand.Current[0] = KeepLength(Anchor, Strand.Current[0], RootLength);
                    for (int B = 1; B < Strand.Bones.Length; B++)
                    {
                        float Length = Vector3.Distance(Strand.WorldPose[B], Strand.WorldPose[B - 1]);
                        Strand.Current[B] = KeepLength(Strand.Current[B - 1], Strand.Current[B], Length);
                    }

                    for (int B = 0; B < Strand.Bones.Length; B++)
                    {
                        PushOut(ref Strand.Current[B], Strand.WorldPose[B], Strand.Bones[B]);
                    }
                }

                bool Finite = true;
                for (int B = 0; B < Strand.Bones.Length; B++)
                {
                    Vector3 Point = Strand.Current[B];
                    if (!float.IsFinite(Point.X) || !float.IsFinite(Point.Y) || !float.IsFinite(Point.Z))
                    {
                        Finite = false;
                        break;
                    }
                }

                if (!Finite)
                {
                    for (int B = 0; B < Strand.Bones.Length; B++)
                    {
                        Strand.Current[B] = Strand.WorldPose[B];
                        Strand.Previous[B] = Strand.WorldPose[B];
                    }

                    Strand.LastAnchor = Anchor;
                    Strand.Live = false;
                    continue;
                }

                Strand.LastAnchor = Anchor;
                Strand.AnchorModel = ParentModel;
                Strand.Live = true;
                Write = true;
            }

            if (!Write)
            {
                return false;
            }

            Array.Clear(Posed, 0, Posed.Length);
            for (int C = 0; C < Chains.Length; C++)
            {
                Chain Strand = Chains[C];
                if (!Strand.Live)
                {
                    continue;
                }

                WriteStrand(Armature, ListNodes, Strand, Inverse);
                Strand.Live = false;
            }

            for (int P = 0; P < Posed.Length; P++)
            {
                int Parent = ParentOf[P];
                if (Parent < 0 || !Posed[Parent] || Posed[P])
                {
                    continue;
                }

                NodeInstance Bone = ListNodes[P];
                if (!string.IsNullOrEmpty(Bone.Name))
                {
                    Bone.LocalMatrix = Bone.LocalMatrix;
                }

                Posed[P] = true;
            }

            return true;
        }

        void WriteStrand(ArmatureInstance Armature, IReadOnlyList<NodeInstance> Nodes, Chain Strand, Matrix4x4 Inverse)
        {
            Vector3 PreviousModel = Strand.AnchorModel;
            Vector3 PreviousSim = Strand.AnchorModel;
            for (int B = 0; B < Strand.Bones.Length; B++)
            {
                int Node = Strand.Bones[B];
                Vector3 SimModel = Vector3.Transform(Strand.Current[B], Inverse);
                if (!Matrix4x4.Decompose(Nodes[Node].ModelMatrix, out Vector3 Scale, out Quaternion Rotation, out _))
                {
                    PreviousModel = Strand.ModelPose[B];
                    PreviousSim = SimModel;
                    continue;
                }

                Quaternion Swing = FromTo(Strand.ModelPose[B] - PreviousModel, SimModel - PreviousSim);
                Quaternion Turned = Quaternion.Normalize(Swing * Rotation);
                Matrix4x4 PosedMatrix = Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Turned) * Matrix4x4.CreateTranslation(SimModel);
                if (!string.IsNullOrEmpty(Nodes[Node].Name))
                {
                    Nodes[Node].ModelMatrix = PosedMatrix;
                    Posed[Node] = true;
                    ArrayMovedModel[Node] = PosedMatrix;
                    ArrayMoved[Node] = true;
                }

                PreviousModel = Strand.ModelPose[B];
                PreviousSim = SimModel;
            }
        }

        static int[] LongestStrand(int Root, bool[] Dynamic, List<int>[] Children)
        {
            List<int> ListBones = new List<int>();
            int Current = Root;
            while (Current >= 0)
            {
                ListBones.Add(Current);
                int Next = -1;
                int Best = 0;
                List<int> ListKids = Children[Current];
                for (int K = 0; K < ListKids.Count; K++)
                {
                    int Child = ListKids[K];
                    if (!Dynamic[Child])
                    {
                        continue;
                    }
        
        
                    int Reach = 1 + Depth(Child, Dynamic, Children);
                    if (Reach > Best)
                    {
                        Best = Reach;
                        Next = Child;
                    }
                }
        
        
                Current = Next;
            }
        
        
            return ListBones.ToArray();
        }

        static int Depth(int Node, bool[] Dynamic, List<int>[] Children)
        {
            int Best = 0;
            List<int> ListKids = Children[Node];
            for (int K = 0; K < ListKids.Count; K++)
            {
                int Child = ListKids[K];
                if (!Dynamic[Child])
                {
                    continue;
                }

                int Reach = 1 + Depth(Child, Dynamic, Children);
                if (Reach > Best)
                {
                    Best = Reach;
                }
            }

            return Best;
        }

        static bool IsNamedDynamic(string Name)
        {
            if (string.IsNullOrEmpty(Name) || Name.Contains("_dummy_") || Name.Contains("_shadow_"))
            {
                return false;
            }

            if (Name.EndsWith(WeightTip, StringComparison.Ordinal) || Skirt.IsMatch(Name) || UpperCloth.IsMatch(Name) || Name.StartsWith("Cape_", StringComparison.Ordinal)
                || Name.StartsWith(Cloak, StringComparison.Ordinal))
            {
                return true;
            }

            return Name.Contains(Chest) && !Name.Contains(ChestAdjust);
        }

        static void Tune(string Name, out float Stiffness, out float Damping, out float Gravity)
        {
            if (Name.StartsWith("Q_", StringComparison.Ordinal) || Name.StartsWith("WT_", StringComparison.Ordinal) || Name.StartsWith("Cape_", StringComparison.Ordinal))
            {
                Stiffness = 90f;
                Damping = 0.82f;
                Gravity = 30f;
            }
            else if (Name.StartsWith(Cloak, StringComparison.Ordinal))
            {
                Stiffness = 6f;
                Damping = 0.92f;
                Gravity = 300f;
            }
            else if (Name.Contains(Chest))
            {
                Stiffness = 90f;
                Damping = 0.72f;
                Gravity = 25f;
            }
            else
            {
                Stiffness = 70f;
                Damping = 0.9f;
                Gravity = 40f;
            }
        }

        static Vector3 KeepLength(Vector3 From, Vector3 To, float Length)
        {
            if (Length <= 0.00001f)
            {
                return From;
            }

            Vector3 Offset = To - From;
            float Current = Offset.Length();
            if (Current <= 0.00001f)
            {
                return From;
            }

            return From + Offset * (Length / Current);
        }

        static Quaternion FromTo(Vector3 From, Vector3 To)
        {
            if (From.LengthSquared() <= 0.0000001f || To.LengthSquared() <= 0.0000001f)
            {
                return Quaternion.Identity;
            }

            Vector3 A = Vector3.Normalize(From);
            Vector3 B = Vector3.Normalize(To);
            float Dot = Vector3.Dot(A, B);
            if (Dot > 0.9999f)
            {
                return Quaternion.Identity;
            }

            if (Dot < -0.9999f)
            {
                Vector3 Axis = Vector3.Cross(Vector3.UnitX, A);
                if (Axis.LengthSquared() < 0.000001f)
                {
                    Axis = Vector3.Cross(Vector3.UnitY, A);
                }

                return Quaternion.CreateFromAxisAngle(Vector3.Normalize(Axis), MathF.PI);
            }

            Vector3 Cross = Vector3.Cross(A, B);
            return Quaternion.Normalize(new Quaternion(Cross, 1f + Dot));
        }

        Collider[] LoadColliders(IReadOnlyList<NodeInstance> Nodes)
        {
            string Json = BodyColliderText.Load(SourcePath);
            if (Json.Length == 0)
            {
                return Array.Empty<Collider>();
            }
        
        
            Dictionary<string, int> DicNames = new Dictionary<string, int>(Nodes.Count, StringComparer.Ordinal);
            for (int N = 0; N < Nodes.Count; N++)
            {
                string Name = Nodes[N].Name;
                if (!string.IsNullOrEmpty(Name) && !DicNames.ContainsKey(Name))
                {
                    DicNames.Add(Name, N);
                }
            }
        
        
            List<Collider> ListFound = new List<Collider>();
            List<Collider>[] ArrayOwned = new List<Collider>[Nodes.Count];
            try
            {
                using JsonDocument Document = JsonDocument.Parse(Json);
                if (Document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    return Array.Empty<Collider>();
                }
        
        
                foreach (JsonElement ColliderEntry in Document.RootElement.EnumerateArray())
                {
                    if (!ColliderEntry.TryGetProperty("bone", out JsonElement BoneName) || BoneName.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }
        
        
                    string ColliderBone = BoneName.GetString();
                    if (!DicNames.TryGetValue(ColliderBone, out int Bone))
                    {
                        continue;
                    }
        
        
                    string Shape;
                    if (ColliderEntry.TryGetProperty("shape", out JsonElement ShapeName) && ShapeName.ValueKind == JsonValueKind.String)
                    {
                        Shape = ShapeName.GetString();
                    }
                    else
                    {
                        Shape = "sphere";
                    }
                    Collider ShapeCollider = new Collider
                    {
                        Bone = Bone,
                        Mode = ReadByte(ColliderEntry, "mode"),
                        Group = ReadByte(ColliderEntry, "group"),
                        Mask = (ushort)ReadInt(ColliderEntry, "mask"),
                        Kind = ShapeKind(Shape),
                        Center = ReadVector(ColliderEntry, "center"),
                        Axis = ReadVector(ColliderEntry, "axis"),
                        Radius = ReadFloat(ColliderEntry, "radius"),
                        HalfLength = ReadFloat(ColliderEntry, "height") * 0.5f,
                        Half = ReadVector(ColliderEntry, "half"),
                        Rotation = ReadRotation(ColliderEntry),
                        ProjectInside = ColliderEntry.TryGetProperty("project_inside", out JsonElement Projection) && Projection.ValueKind == JsonValueKind.True,
                    };
                    if (ShapeCollider.Axis.LengthSquared() > 0.00000001f)
                    {
                        ShapeCollider.Axis = Vector3.Normalize(ShapeCollider.Axis);
                    }
                    else
                    {
                        ShapeCollider.Axis = Vector3.UnitY;
                    }
        
        
                    if (ShapeCollider.Kind == 2)
                    {
                        if (ShapeCollider.Half.X <= 0f && ShapeCollider.Half.Y <= 0f && ShapeCollider.Half.Z <= 0f)
                        {
                            continue;
                        }
                    }
                    else if (ShapeCollider.Radius <= 0f)
                    {
                        continue;
                    }
        
        
                    if (ShapeCollider.Mode == 0)
                    {
                        ListFound.Add(ShapeCollider);
                    }
                    else
                    {
                        if (ArrayOwned[Bone] == null)
                        {
                            ArrayOwned[Bone] = new List<Collider>();
                        }
        
        
                        ArrayOwned[Bone].Add(ShapeCollider);
                    }
                }
            }
            catch (JsonException)
            {
                Shapes = Array.Empty<Collider[]>();
                return Array.Empty<Collider>();
            }
        
        
            Shapes = new Collider[Nodes.Count][];
            for (int N = 0; N < Nodes.Count; N++)
            {
                if (ArrayOwned[N] != null)
                {
                    Shapes[N] = ArrayOwned[N].ToArray();
                }
            }
        
        
            return ListFound.ToArray();
        }

        void PlaceObstacles(IReadOnlyList<NodeInstance> Nodes, Matrix4x4 WorldMatrix)
        {
            for (int C = 0; C < Colliders.Length; C++)
            {
                Collider Shape = Colliders[C];
                Matrix4x4 Bone = Nodes[Shape.Bone].ModelMatrix;
                if (ArrayMoved[Shape.Bone])
                {
                    Bone = ArrayMovedModel[Shape.Bone];
                }
                float Scale = ScaleOf(Bone) * ScaleOf(WorldMatrix);
                Vector3 Center = Vector3.Transform(Vector3.Transform(Shape.Center, Bone), WorldMatrix);
                WorldCollider Placed = new WorldCollider
                {
                    Kind = Shape.Kind,
                    Bone = Shape.Bone,
                    Group = Shape.Group,
                    Mask = Shape.Mask,
                    Radius = Shape.Radius * Scale,
                };
                if (Shape.Kind == 1)
                {
                    Vector3 Axis = Vector3.TransformNormal(Vector3.TransformNormal(Shape.Axis, Bone), WorldMatrix);
                    float Length = Axis.Length();
                    if (Length > 0.00000001f)
                    {
                        Axis = Axis / Length;
                    }
                    else
                    {
                        Axis = Vector3.UnitY;
                    }
                    float Half = Shape.HalfLength * Scale;
                    Placed.A = Center - Axis * Half;
                    Placed.B = Center + Axis * Half;
                    Placed.Middle = Center;
                    Placed.Reach = Half + Placed.Radius;
                }
                else if (Shape.Kind == 2)
                {
                    Matrix4x4 Rigid = Matrix4x4.CreateFromQuaternion(Shape.Rotation) * Matrix4x4.CreateTranslation(Shape.Center);
                    Placed.ToWorld = Rigid * Bone * WorldMatrix;
                    Placed.Valid = Matrix4x4.Invert(Placed.ToWorld, out Placed.Inverse);
                    Placed.Half = Shape.Half;
                    MeasureBox(ref Placed);
                }
                else
                {
                    Placed.A = Center;
                    Placed.Middle = Center;
                    Placed.Reach = Placed.Radius;
                }
        
        
                Obstacles[C] = Placed;
            }
        }

        // What the bones hang with, as this step finds it: the clip does not move them again before the step ends.
        void PlaceProxies(IReadOnlyList<NodeInstance> Nodes, Matrix4x4 WorldMatrix)
        {
            Quaternion WorldRotation;
            bool HasWorldRotation = Matrix4x4.Decompose(WorldMatrix, out _, out WorldRotation, out _);
            float WorldScale = ScaleOf(WorldMatrix);
            for (int B = 0; B < ArrayProxiesByBone.Length; B++)
            {
                WorldProxy[] ArrayPlaced = ArrayProxiesByBone[B];
                if (ArrayPlaced == null)
                {
                    continue;
                }

                Matrix4x4 BoneMatrix = Nodes[B].ModelMatrix;
                Quaternion BoneRotation;
                ArrayCanPush[B] = Matrix4x4.Decompose(BoneMatrix, out _, out BoneRotation, out _) && HasWorldRotation;
                if (!ArrayCanPush[B])
                {
                    continue;
                }

                float Scale = ScaleOf(BoneMatrix) * WorldScale;
                for (int P = 0; P < ArrayPlaced.Length; P++)
                {
                    ArrayPlaced[P] = PlaceProxy(Shapes[B][P], BoneMatrix, WorldMatrix, WorldRotation * BoneRotation, Scale);
                }
            }
        }

        static WorldProxy PlaceProxy(Collider Shape, Matrix4x4 BoneMatrix, Matrix4x4 WorldMatrix, Quaternion Rotation, float Scale)
        {
            WorldProxy Placed = new WorldProxy();
            Placed.Kind = Shape.Kind;
            Placed.Group = Shape.Group;
            Placed.Mask = Shape.Mask;
            Placed.ProjectInside = Shape.ProjectInside;
            Placed.Offset = Vector3.TransformNormal(Vector3.TransformNormal(Shape.Center, BoneMatrix), WorldMatrix);
            Placed.Orient = Quaternion.Normalize(Rotation * Shape.Rotation);
            Placed.Half = Shape.Half * Scale;
            Placed.Radius = Shape.Radius * Scale;
            Placed.Axis = Vector3.TransformNormal(Vector3.TransformNormal(Shape.Axis, BoneMatrix), WorldMatrix);
            if (Placed.Axis.LengthSquared() > 0.00000001f)
            {
                Placed.Axis = Vector3.Normalize(Placed.Axis);
            }

            Placed.Farthest = Placed.Radius;
            if (Placed.Kind == 1)
            {
                Placed.ReachAlong = Shape.HalfLength * Scale;
                Placed.Farthest = Placed.Radius + Placed.ReachAlong;
            }
            else if (Placed.Kind == 2)
            {
                Placed.Farthest = Placed.Half.Length();
            }

            return Placed;
        }

        void PushOut(ref Vector3 Point, Vector3 Pose, int Bone)
        {
            if (Bone < 0 || Bone >= ArrayProxiesByBone.Length || ArrayProxiesByBone[Bone] == null || !ArrayCanPush[Bone])
            {
                return;
            }

            WorldProxy[] ArrayOwned = ArrayProxiesByBone[Bone];
            for (int O = 0; O < ArrayOwned.Length; O++)
            {
                WorldProxy Proxy = ArrayOwned[O];
                int[] ArrayTouchable = ArrayTouchableByBone[Bone][O];
                Vector3 Sim = Point + Proxy.Offset;
                Vector3 PoseCenter = Pose + Proxy.Offset;
                int ProjectionPasses = 1;
                if (Proxy.ProjectInside)
                {
                    ProjectionPasses = 32;
                }
                Vector3 GatheredAt = Sim;
                int NearCount = GatherNear(ArrayTouchable, Sim, Proxy.Farthest);
                Vector3 PreviousPoint = Point;
                Vector3 PreviousSim = Sim;
                for (int P = 0; P < ProjectionPasses; P++)
                {
                    bool Moved = false;
                    for (int I = 0; I < NearCount; I++)
                    {
                        int Near = ArrayNear[I];
                        if (!MayTouch(Sim, Proxy.Farthest, Obstacles[Near]))
                        {
                            continue;
                        }
                        Vector3 Delta = Separate(Sim, PoseCenter, Proxy, Obstacles[Near], Proxy.ProjectInside);
                        if (Delta.LengthSquared() <= 0.00000001f)
                        {
                            continue;
                        }
                        Sim += Delta;
                        Point += Delta;
                        Moved = true;
                        if (Vector3.DistanceSquared(Sim, GatheredAt) > NearRoom * NearRoom)
                        {
                            // Others may be near now. Those after this one are still to come.
                            GatheredAt = Sim;
                            NearCount = GatherNear(ArrayTouchable, Sim, Proxy.Farthest);
                            I = 0;
                            while (I < NearCount && ArrayNear[I] <= Near)
                            {
                                I++;
                            }

                            I--;
                        }
                    }
                    foreach (WorldCollider Obstacle in ListFurnitureObstacles)
                    {
                        Vector3 Delta = Vector3.Zero;
                        if (MayTouch(Sim, Proxy.Farthest, Obstacle))
                        {
                            Delta = SeparateBox(Sim, PoseCenter, Proxy, Obstacle, true);
                        }

                        if (Delta.LengthSquared() > .00000001f)
                        {
                            Sim += Delta;
                            Point += Delta;
                            Moved = true;
                            FurnitureContactCount++;
                        }
                    }
                    if (Point == PreviousPoint && Sim == PreviousSim)
                    {
                        // Stuck between shapes that push it back and forth: every other pass would end here too.
                        break;
                    }

                    PreviousPoint = Point;
                    PreviousSim = Sim;
                    if (Moved && Vector3.DistanceSquared(Sim, GatheredAt) > NearRoom * NearRoom)
                    {
                        GatheredAt = Sim;
                        NearCount = GatherNear(ArrayTouchable, Sim, Proxy.Farthest);
                    }
                    if (!Moved)
                    {
                        break;
                    }
                }
            }
        }

        int[] GetTouchable(int Bone, in Collider Shape)
        {
            List<int> ListTouchable = new List<int>();
            for (int C = 0; C < Colliders.Length; C++)
            {
                if (Colliders[C].Bone != Bone && Hits(Shape.Group, Shape.Mask, Colliders[C].Group, Colliders[C].Mask))
                {
                    ListTouchable.Add(C);
                }
            }

            return ListTouchable.ToArray();
        }

        // Fills ArrayNear with the colliders a shape can touch until it is pushed farther than NearRoom, in their order, and gives their number.
        int GatherNear(int[] ArrayTouchable, Vector3 Sim, float Farthest)
        {
            int Count = 0;
            for (int T = 0; T < ArrayTouchable.Length; T++)
            {
                if (MayTouch(Sim, Farthest, Obstacles[ArrayTouchable[T]], NearRoom))
                {
                    ArrayNear[Count] = ArrayTouchable[T];
                    Count++;
                }
            }

            return Count;
        }

        static bool Hits(byte ProxyGroup, ushort ProxyMask, byte ObstacleGroup, ushort ObstacleMask)
        {
            int ProxyBit = 1 << (ProxyGroup & 15);
            int ObstacleBit = 1 << (ObstacleGroup & 15);
            return (ProxyMask & ObstacleBit) == 0 && (ObstacleMask & ProxyBit) == 0;
        }

        static Vector3 Separate(Vector3 Sim, Vector3 PoseCenter, in WorldProxy Proxy, in WorldCollider Obstacle, bool ProjectInside)
        {
            if (Obstacle.Kind == 2)
            {
                return SeparateBox(Sim, PoseCenter, Proxy, Obstacle, ProjectInside);
            }
            Vector3 Closest;
            if (Obstacle.Kind == 1)
            {
                Closest = ClosestOnSegment(Sim, Obstacle.A, Obstacle.B);
            }
            else
            {
                Closest = Obstacle.A;
            }
            Vector3 Out = Sim - Closest;
            float DistSq = Out.LengthSquared();
            Vector3 Direction;
            if (DistSq > 0.00000001f)
            {
                Direction = Out / MathF.Sqrt(DistSq);
            }
            else
            {
                Direction = PoseCenter - Closest;
            }
            if (Direction.LengthSquared() < 0.00000001f)
            {
                Direction = Vector3.UnitY;
                if (ProjectInside && Obstacle.Kind == 1)
                {
                    Direction = Vector3.Cross(Obstacle.B - Obstacle.A, Vector3.UnitX);
                    if (Direction.LengthSquared() < 0.00000001f)
                    {
                        Direction = Vector3.Cross(Obstacle.B - Obstacle.A, Vector3.UnitZ);
                    }
                    Direction = Vector3.Normalize(Direction);
                }
            }
            else
            {
                Direction = Vector3.Normalize(Direction);
            }

            float Reach = Obstacle.Radius + Support(Proxy, Direction);
            if (DistSq >= Reach * Reach)
            {
                return Vector3.Zero;
            }

            Vector3 PoseClosest;
            if (Obstacle.Kind == 1)
            {
                PoseClosest = ClosestOnSegment(PoseCenter, Obstacle.A, Obstacle.B);
            }
            else
            {
                PoseClosest = Obstacle.A;
            }
            if (!ProjectInside && (PoseCenter - PoseClosest).LengthSquared() < Obstacle.Radius * Obstacle.Radius)
            {
                return Vector3.Zero;
            }

            float Dist = MathF.Sqrt(DistSq);
            return Direction * (Reach - Dist);
        }

        static Vector3 SeparateBox(Vector3 Sim, Vector3 PoseCenter, in WorldProxy Proxy, in WorldCollider Obstacle, bool ProjectInside)
        {
            if (!Obstacle.Valid)
            {
                return Vector3.Zero;
            }
            Vector3 Local = Vector3.Transform(Sim, Obstacle.Inverse);
            Vector3 PoseLocal = Vector3.Transform(PoseCenter, Obstacle.Inverse);
            if (!ProjectInside && MathF.Abs(PoseLocal.X) < Obstacle.Half.X && MathF.Abs(PoseLocal.Y) < Obstacle.Half.Y && MathF.Abs(PoseLocal.Z) < Obstacle.Half.Z)
            {
                return Vector3.Zero;
            }
            Vector3 Padding;
            Padding.X = Support(Proxy, Obstacle.AxisX) / Obstacle.AxisLength.X;
            Padding.Y = Support(Proxy, Obstacle.AxisY) / Obstacle.AxisLength.Y;
            Padding.Z = Support(Proxy, Obstacle.AxisZ) / Obstacle.AxisLength.Z;
            Vector3 Depth = Obstacle.Half + Padding - Vector3.Abs(Local);
            if (Depth.X <= 0f || Depth.Y <= 0f || Depth.Z <= 0f)
            {
                return Vector3.Zero;
            }
            Vector3 Push = new Vector3(Depth.X, 0f, 0f);
            float Side = Local.X;
            if (Depth.Y < Depth.X && Depth.Y <= Depth.Z)
            {
                Push = new Vector3(0f, Depth.Y, 0f);
                Side = Local.Y;
            }
            else if (Depth.Z < Depth.X)
            {
                Push = new Vector3(0f, 0f, Depth.Z);
                Side = Local.Z;
            }
            if (Side < 0f)
            {
                Push = -Push;
            }
            return Vector3.TransformNormal(Push, Obstacle.ToWorld);
        }

        static float Support(in WorldProxy Proxy, Vector3 Direction)
        {
            if (Proxy.Kind == 2)
            {
                Vector3 Local = Vector3.Transform(Direction, Quaternion.Conjugate(Proxy.Orient));
                return Proxy.Half.X * MathF.Abs(Local.X) + Proxy.Half.Y * MathF.Abs(Local.Y) + Proxy.Half.Z * MathF.Abs(Local.Z);
            }

            if (Proxy.Kind == 1)
            {
                return Proxy.Radius + Proxy.ReachAlong * MathF.Abs(Vector3.Dot(Proxy.Axis, Direction));
            }

            return Proxy.Radius;
        }

        // What a box keeps until it is placed again: its middle, the way and the size of its axes, and how far its corners are at most.
        static void MeasureBox(ref WorldCollider Box)
        {
            Vector3 X = Vector3.TransformNormal(Vector3.UnitX, Box.ToWorld);
            Vector3 Y = Vector3.TransformNormal(Vector3.UnitY, Box.ToWorld);
            Vector3 Z = Vector3.TransformNormal(Vector3.UnitZ, Box.ToWorld);
            Box.AxisX = Vector3.Normalize(X);
            Box.AxisY = Vector3.Normalize(Y);
            Box.AxisZ = Vector3.Normalize(Z);
            Box.AxisLength = new Vector3(X.Length(), Y.Length(), Z.Length());
            Box.Middle = Box.ToWorld.Translation;
            Box.Reach = Vector3.Dot(Vector3.Abs(Box.Half), Box.AxisLength);
        }

        // False when the two are too far apart to touch, whichever way they are turned.
        static bool MayTouch(Vector3 Sim, float Farthest, in WorldCollider Obstacle)
        {
            return MayTouch(Sim, Farthest, Obstacle, 0f);
        }

        // The same for a shape that may still be pushed as far as Drift.
        static bool MayTouch(Vector3 Sim, float Farthest, in WorldCollider Obstacle, float Drift)
        {
            float Room = Farthest;
            if (Obstacle.Kind == 2)
            {
                // A box grows by the shape on each of its three axes.
                Room = Farthest * 3f;
            }

            // A little more than that, for the exact test to have the last word on what is close.
            float Reach = (Obstacle.Reach + Room) * 1.01f + 0.01f + Drift * 1.01f;
            return Vector3.DistanceSquared(Sim, Obstacle.Middle) <= Reach * Reach;
        }

        static Vector3 ClosestOnSegment(Vector3 Point, Vector3 A, Vector3 B)
        {
            Vector3 Segment = B - A;
            float LengthSq = Segment.LengthSquared();
            float Along = 0f;
            if (LengthSq > 0.00000001f)
            {
                Along = Vector3.Dot(Point - A, Segment) / LengthSq;
                if (Along < 0f)
                {
                    Along = 0f;
                }
                else if (Along > 1f)
                {
                    Along = 1f;
                }
            }

            return A + Segment * Along;
        }

        static float ScaleOf(Matrix4x4 Matrix)
        {
            float Length = MathF.Sqrt(Matrix.M11 * Matrix.M11 + Matrix.M12 * Matrix.M12 + Matrix.M13 * Matrix.M13);
            if (Length > 0.00000001f)
            {
                return Length;
            }
            else
            {
                return 1f;
            }
        }

        static byte ShapeKind(string Shape)
        {
            if (string.Equals(Shape, "capsule", StringComparison.Ordinal))
            {
                return 1;
            }

            if (string.Equals(Shape, "box", StringComparison.Ordinal))
            {
                return 2;
            }

            return 0;
        }

        static byte ReadByte(JsonElement Item, string Name)
        {
            int Value = ReadInt(Item, Name);
            if (Value < 0)
            {
                return 0;
            }

            if (Value > 255)
            {
                return (byte)255;
            }
            else
            {
                return (byte)Value;
            }
        }

        static int ReadInt(JsonElement Item, string Name)
        {
            if (!Item.TryGetProperty(Name, out JsonElement Value) || Value.ValueKind != JsonValueKind.Number)
            {
                return 0;
            }

            return Value.GetInt32();
        }

        static float ReadFloat(JsonElement Item, string Name)
        {
            if (!Item.TryGetProperty(Name, out JsonElement Value) || Value.ValueKind != JsonValueKind.Number)
            {
                return 0f;
            }

            return Value.GetSingle();
        }

        static Vector3 ReadVector(JsonElement Item, string Name)
        {
            if (!Item.TryGetProperty(Name, out JsonElement Value) || Value.ValueKind != JsonValueKind.Array || Value.GetArrayLength() < 3)
            {
                return Vector3.Zero;
            }

            return new Vector3(Value[0].GetSingle(), Value[1].GetSingle(), Value[2].GetSingle());
        }

        static Quaternion ReadRotation(JsonElement Item)
        {
            if (!Item.TryGetProperty("rotation", out JsonElement Value) || Value.ValueKind != JsonValueKind.Array || Value.GetArrayLength() < 4)
            {
                return Quaternion.Identity;
            }
        
        
            Quaternion Rotation = new Quaternion(Value[0].GetSingle(), Value[1].GetSingle(), Value[2].GetSingle(), Value[3].GetSingle());
            if (Rotation.LengthSquared() > 0.00000001f)
            {
                return Quaternion.Normalize(Rotation);
            }
            else
            {
                return Quaternion.Identity;
            }
        }

        struct Collider
        {
            public int Bone;
            public byte Kind;
            public byte Mode;
            public byte Group;
            public ushort Mask;
            public Vector3 Center;
            public Vector3 Axis;
            public float Radius;
            public float HalfLength;
            public Vector3 Half;
            public Quaternion Rotation;
            public bool ProjectInside;
        }

        struct WorldCollider
        {
            public byte Kind;
            public int Bone;
            public byte Group;
            public ushort Mask;
            public Vector3 A;
            public Vector3 B;
            public float Radius;
            public Vector3 Half;
            public Matrix4x4 ToWorld;
            public Matrix4x4 Inverse;
            public bool Valid;
            // Nothing of it is farther from its middle.
            public Vector3 Middle;
            public float Reach;
            // Of a box alone.
            public Vector3 AxisX;
            public Vector3 AxisY;
            public Vector3 AxisZ;
            public Vector3 AxisLength;
        }

        // A shape of the cloth in the world, but for the place of its bone, which moves within a step.
        struct WorldProxy
        {
            public byte Kind;
            public byte Group;
            public ushort Mask;
            public bool ProjectInside;
            public Vector3 Offset;
            public Quaternion Orient;
            public Vector3 Half;
            public float Radius;
            public float ReachAlong;
            public Vector3 Axis;
            // Nothing of it is farther from its middle.
            public float Farthest;
        }

        sealed class Chain
        {
            public readonly int Parent;
            public readonly int[] Bones;
            public readonly float Stiffness;
            public readonly float Damping;
            public readonly float Gravity;
            // Hair and clothes do, flesh does not.
            public readonly bool FeelsAir;
            public readonly Vector3[] ModelPose;
            public readonly Vector3[] WorldPose;
            public readonly Vector3[] Current;
            public readonly Vector3[] Previous;
            public Vector3 LastAnchor;
            public Vector3 AnchorModel;
            public bool Ready;
            public bool Live;

            public Chain(int Parent, int[] Bones, float Stiffness, float Damping, float Gravity, bool FeelsAir)
            {
                this.Parent = Parent;
                this.Bones = Bones;
                this.Stiffness = Stiffness;
                this.Damping = Damping;
                this.Gravity = Gravity;
                this.FeelsAir = FeelsAir;
                ModelPose = new Vector3[Bones.Length];
                WorldPose = new Vector3[Bones.Length];
                Current = new Vector3[Bones.Length];
                Previous = new Vector3[Bones.Length];
            }
        }
    }
}
