using System;
using System.Collections.Generic;
using System.IO;
using SharpGLTF.Schema2;
using Matrix4x4 = System.Numerics.Matrix4x4;
using Quaternion = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace ProjectEternity.Core.Graphics.Importing
{
    /// <summary>
    /// Copies Mixamo FBX clips onto a glTF skeleton that uses the same bone names.
    /// A clip already stored in the glTF is left alone. Assimp splits each Mixamo bone into pivot nodes, and those pivots are folded back into the bone before the motion is applied.
    /// </summary>
    static class MixamoClips
    {
        public static void Add(ModelRoot Root, IReadOnlyList<string> Files, Action<int, int, string> Progress)
        {
            if (Root == null || Files == null || Files.Count == 0 || !HasHips(Root))
            {
                return;
            }

            List<string> ListStoredClip = new List<string>();
            List<string> ListClip = new List<string>();
            foreach (Animation StoredClip in Root.LogicalAnimations)
            {
                ListStoredClip.Add(StoredClip.Name);
                ListClip.Add(StoredClip.Name);
            }

            int Done = 0;
            foreach (string FilePath in Files)
            {
                Done++;
                string ClipName = Path.GetFileNameWithoutExtension(FilePath);
                if (Progress != null && !string.IsNullOrWhiteSpace(ClipName))
                {
                    Progress(Done, Files.Count, ClipName);
                }

                if (string.IsNullOrWhiteSpace(FilePath))
                {
                    throw new ArgumentException("Animation paths must not be empty.", nameof(Files));
                }

                if (!File.Exists(FilePath))
                {
                    throw new FileNotFoundException("The animation file was not found.", FilePath);
                }

                string Name = Path.GetFileNameWithoutExtension(FilePath);
                if (string.IsNullOrWhiteSpace(Name) || IsCovered(ListStoredClip, ListClip, Name))
                {
                    continue;
                }

                Import(Root, FilePath, Name);
                ListClip.Add(Name);
            }
        }

        static void Import(ModelRoot Root, string FilePath, string Name)
        {
            MixamoMotion Motion = ReadMotion(FilePath);
            Dictionary<string, MixamoBoneMotion> DicMotionByName = new Dictionary<string, MixamoBoneMotion>();
            foreach (MixamoBoneMotion MovedBone in Motion.ListBone)
            {
                DicMotionByName.Add(MovedBone.Name, MovedBone);
            }

            List<Node> ListBones = new List<Node>();
            foreach (Node Node in Root.LogicalNodes)
            {
                if (!string.IsNullOrEmpty(Node.Name) && DicMotionByName.ContainsKey(Node.Name))
                {
                    ListBones.Add(Node);
                }
            }

            if (ListBones.Count < MixamoMotion.FewestBones)
            {
                return;
            }

            Animation Clip = Root.CreateAnimation(Name);
            foreach (Node Bone in ListBones)
            {
                MixamoBoneMotion BoneMotion = DicMotionByName[Bone.Name];
                SharpGLTF.Transforms.AffineTransform Bind = Bone.LocalTransform.GetDecomposed();
                Dictionary<float, Quaternion> DicRotation = new Dictionary<float, Quaternion>();
                Dictionary<float, Vector3> DicPosition = new Dictionary<float, Vector3>();
                for (int F = 0; F <= Motion.LastFrame; F++)
                {
                    float Seconds = Motion.GetSeconds(F);
                    DicRotation[Seconds] = BoneMotion.GetRotation(Bind.Rotation, F, 0f);
                    if (BoneMotion.ArrayMove != null)
                    {
                        DicPosition[Seconds] = BoneMotion.GetPosition(Bind.Rotation, Bind.Translation, F, 0f);
                    }
                }

                Clip.CreateRotationChannel(Bone, DicRotation);
                if (DicPosition.Count > 0)
                {
                    Clip.CreateTranslationChannel(Bone, DicPosition);
                }
            }
        }

        // Reads how the bones of a file move away from their rest, which no body changes.
        public static MixamoMotion ReadMotion(string FilePath)
        {
            FbxModel.EnsureNative();
            using (Assimp.AssimpContext Context = new Assimp.AssimpContext())
            {
                Assimp.Scene Source = Context.ImportFile(FilePath, Assimp.PostProcessSteps.None);
                if (Source == null || Source.RootNode == null || Source.AnimationCount == 0)
                {
                    throw new InvalidDataException("\"" + FilePath + "\" has no animation.");
                }

                PoseTree Tree = PoseTree.Build(Source);
                Assimp.Animation SourceClip = Source.Animations[0];
                double Ticks = 30;
                if (SourceClip.TicksPerSecond > 0)
                {
                    Ticks = SourceClip.TicksPerSecond;
                }

                MixamoMotion Motion = new MixamoMotion(Ticks, Math.Max(1, (int)Math.Round(SourceClip.DurationInTicks)));
                Dictionary<string, Matrix4x4> DicRest = new Dictionary<string, Matrix4x4>();
                Tree.Locals(-1, DicRest);
                foreach (KeyValuePair<string, Matrix4x4> BoneRest in DicRest)
                {
                    Decompose(BoneRest.Value, out Quaternion RestRotation, out Vector3 RestPosition);
                    bool Moves = BoneRest.Key.EndsWith(":Hips", StringComparison.Ordinal) || BoneRest.Key == "Hips";
                    Motion.ListBone.Add(new MixamoBoneMotion(BoneRest.Key, RestRotation, RestPosition, Motion.LastFrame + 1, Moves));
                }

                Dictionary<string, Matrix4x4> DicPosed = new Dictionary<string, Matrix4x4>();
                for (int F = 0; F <= Motion.LastFrame; F++)
                {
                    Tree.Locals(Motion.GetSeconds(F), DicPosed);
                    foreach (MixamoBoneMotion MovedBone in Motion.ListBone)
                    {
                        Decompose(DicPosed[MovedBone.Name], out Quaternion PoseRotation, out Vector3 PosePosition);
                        MovedBone.ArrayTurn[F] = Quaternion.Inverse(MovedBone.RestRotation) * PoseRotation;
                        if (MovedBone.ArrayMove != null)
                        {
                            MovedBone.ArrayMove[F] = PosePosition - MovedBone.RestPosition;
                        }
                    }
                }

                return Motion;
            }
        }

        internal static bool HasHips(ModelRoot Root)
        {
            foreach (Node Node in Root.LogicalNodes)
            {
                if (Node.Name != null && (Node.Name == "mixamorig:Hips" || Node.Name.EndsWith(":Hips", StringComparison.Ordinal)))
                {
                    return true;
                }
            }

            return false;
        }

        // A clip the model stores covers the same motion loosely, so a stored idle keeps a supplied "Idle" out.
        // Supplied clips only keep out a clip of the same name, so a supplied "Crouch Idle 01" sorted first does not hide the plain "Idle".
        internal static bool IsCovered(List<string> ListStoredClip, List<string> ListClip, string ClipName)
        {
            foreach (string StoredClip in ListStoredClip)
            {
                if (SameMotion(ClipName, StoredClip))
                {
                    return true;
                }
            }

            foreach (string ActiveClip in ListClip)
            {
                if (string.Equals(ClipName, ActiveClip, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool SameMotion(string Wanted, string Name)
        {
            if (string.IsNullOrEmpty(Wanted) || string.IsNullOrEmpty(Name))
            {
                return false;
            }

            if (string.Equals(Wanted, Name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (Wanted.Equals("Idle", StringComparison.OrdinalIgnoreCase))
            {
                return Name.Contains("Idle", StringComparison.OrdinalIgnoreCase) && !Name.Contains("Walk", StringComparison.OrdinalIgnoreCase);
            }

            if (Wanted.Equals("Walking", StringComparison.OrdinalIgnoreCase) || Wanted.Equals("Walk", StringComparison.OrdinalIgnoreCase))
            {
                return Name.Contains("Walk", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        static void Decompose(Matrix4x4 Matrix, out Quaternion Rotation, out Vector3 Position)
        {
            Matrix4x4.Decompose(Matrix, out _, out Rotation, out Position);
            Rotation = Quaternion.Normalize(Rotation);
        }

        sealed class PoseTree
        {
            readonly Dictionary<string, PoseNode> Nodes;
            readonly List<PoseNode> Roots;

            double TicksPerSecond;

            public PoseTree()
            {
                Nodes = new Dictionary<string, PoseNode>();
                Roots = new List<PoseNode>();
            }


            public static PoseTree Build(Assimp.Scene Source)
            {
                PoseTree Tree = new PoseTree();
                Assimp.Animation Anim = Source.Animations[0];
                if (Anim.TicksPerSecond > 0)
                {
                    Tree.TicksPerSecond = Anim.TicksPerSecond;
                }
                else
                {
                    Tree.TicksPerSecond = 30;
                }
                Dictionary<string, Assimp.NodeAnimationChannel> DicChannels = new Dictionary<string, Assimp.NodeAnimationChannel>();
                foreach (Assimp.NodeAnimationChannel Channel in Anim.NodeAnimationChannels)
                {
                    if (!string.IsNullOrEmpty(Channel.NodeName) && !DicChannels.ContainsKey(Channel.NodeName))
                    {
                        DicChannels.Add(Channel.NodeName, Channel);
                    }
                }

                Tree.Add(null, Source.RootNode, DicChannels);
                return Tree;
            }

            public bool Has(string Name)
            {
                return Nodes.ContainsKey(Name);
            }

            public void Locals(float Seconds, Dictionary<string, Matrix4x4> Local)
            {
                Dictionary<PoseNode, Matrix4x4> DicWorlds = new Dictionary<PoseNode, Matrix4x4>();
                foreach (PoseNode Root in Roots)
                {
                    Walk(Root, Matrix4x4.Identity, Seconds, DicWorlds);
                }

                Local.Clear();
                foreach (KeyValuePair<string, PoseNode> Pair in Nodes)
                {
                    PoseNode Node = Pair.Value;
                    Matrix4x4 World = DicWorlds[Node];
                    Matrix4x4 Parent;
                    if (Node.BoneParent == null)
                    {
                        Parent = Matrix4x4.Identity;
                    }
                    else
                    {
                        Parent = DicWorlds[Node.BoneParent];
                    }
                    if (!Matrix4x4.Invert(Parent, out Matrix4x4 Inverse))
                    {
                        Inverse = Matrix4x4.Identity;
                    }

                    Local[Pair.Key] = World * Inverse;
                }
            }

            void Add(PoseNode Parent, Assimp.Node Source, Dictionary<string, Assimp.NodeAnimationChannel> Channels)
            {
                PoseNode Node = new PoseNode();
                Node.Name = Source.Name;
                if (Node.Name == null)
                {
                    Node.Name = string.Empty;
                }
                Node.Rest = ToNumerics(Source.Transform);
                Node.Parent = Parent;
                if (Channels.TryGetValue(Node.Name, out Assimp.NodeAnimationChannel Channel))
                {
                    Node.Channel = Channel;
                }

                if (Parent == null)
                {
                    Roots.Add(Node);
                }
                else
                {
                    Parent.Children.Add(Node);
                }

                bool Pivot = Node.Name.Contains("_$AssimpFbx$_", StringComparison.Ordinal);
                if (!Pivot && Node.Name.Length > 0)
                {
                    Nodes[Node.Name] = Node;
                    PoseNode Bone = Parent;
                    while (Bone != null && (Bone.Name.Length == 0 || Bone.Name.Contains("_$AssimpFbx$_", StringComparison.Ordinal)))
                    {
                        Bone = Bone.Parent;
                    }

                    Node.BoneParent = Bone;
                }

                foreach (Assimp.Node Child in Source.Children)
                {
                    Add(Node, Child, Channels);
                }
            }

            void Walk(PoseNode Node, Matrix4x4 Parent, float Seconds, Dictionary<PoseNode, Matrix4x4> Worlds)
            {
                Matrix4x4 Local = Node.Rest;
                if (Seconds >= 0f && Node.Channel != null)
                {
                    Local = Sample(Node.Channel, Seconds * TicksPerSecond);
                }

                Matrix4x4 World = Local * Parent;
                Worlds[Node] = World;
                foreach (PoseNode Child in Node.Children)
                {
                    Walk(Child, World, Seconds, Worlds);
                }
            }

            static Matrix4x4 Sample(Assimp.NodeAnimationChannel Channel, double Time)
            {
                Vector3 Position;
                if (Channel.PositionKeyCount > 0)
                {
                    Position = Lerp(Channel.PositionKeys, Time);
                }
                else
                {
                    Position = Vector3.Zero;
                }
                Vector3 Scale;
                if (Channel.ScalingKeyCount > 0)
                {
                    Scale = Lerp(Channel.ScalingKeys, Time);
                }
                else
                {
                    Scale = Vector3.One;
                }
                Quaternion Rotation = Quaternion.Identity;
                if (Channel.RotationKeyCount > 0)
                {
                    Assimp.Quaternion Value = Slerp(Channel.RotationKeys, Time);
                    Rotation = Quaternion.Normalize(new Quaternion(Value.X, Value.Y, Value.Z, Value.W));
                }

                return Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(Position);
            }

            static Vector3 Lerp(List<Assimp.VectorKey> Keys, double Time)
            {
                int Next = 0;
                int End = Keys.Count;
                while (Next < End)
                {
                    int Middle = (Next + End) / 2;
                    if (Keys[Middle].Time < Time)
                    {
                        Next = Middle + 1;
                    }
                    else
                    {
                        End = Middle;
                    }
                }

                if (Next == 0)
                {
                    return ToNumerics(Keys[0].Value);
                }

                if (Next == Keys.Count)
                {
                    return ToNumerics(Keys[Next - 1].Value);
                }

                return Vector3.Lerp(ToNumerics(Keys[Next - 1].Value), ToNumerics(Keys[Next].Value), GetShare(Keys[Next - 1].Time, Keys[Next].Time, Time));
            }

            static Assimp.Quaternion Slerp(List<Assimp.QuaternionKey> Keys, double Time)
            {
                int Next = 0;
                int End = Keys.Count;
                while (Next < End)
                {
                    int Middle = (Next + End) / 2;
                    if (Keys[Middle].Time < Time)
                    {
                        Next = Middle + 1;
                    }
                    else
                    {
                        End = Middle;
                    }
                }

                if (Next == 0)
                {
                    return Keys[0].Value;
                }

                if (Next == Keys.Count)
                {
                    return Keys[Next - 1].Value;
                }

                return Assimp.Quaternion.Slerp(Keys[Next - 1].Value, Keys[Next].Value, GetShare(Keys[Next - 1].Time, Keys[Next].Time, Time));
            }

            // How far Time is from Start to End, from 0 to 1.
            static float GetShare(double Start, double End, double Time)
            {
                if (End <= Start)
                {
                    return 0f;
                }

                return (float)((Time - Start) / (End - Start));
            }

            static Vector3 ToNumerics(Assimp.Vector3D Source)
            {
                return new Vector3(Source.X, Source.Y, Source.Z);
            }

            static Matrix4x4 ToNumerics(Assimp.Matrix4x4 Source)
            {
                return new Matrix4x4(Source.A1, Source.B1, Source.C1, Source.D1, Source.A2, Source.B2, Source.C2, Source.D2, Source.A3, Source.B3, Source.C3, Source.D3, Source.A4, Source.B4, Source.C4, Source.D4);
            }

            sealed class PoseNode
            {
                public string Name;
                public Matrix4x4 Rest;
                public PoseNode Parent;
                public PoseNode BoneParent;
                public Assimp.NodeAnimationChannel Channel;
                public readonly List<PoseNode> Children;

                public PoseNode()
                {
                    Children = new List<PoseNode>();
                }

            }
        }
    }
}
