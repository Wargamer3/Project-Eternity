using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Rendering
{
    internal sealed class EffectModelPlayback
    {
        private readonly EffectModelData Model;
        private readonly PlaybackNode[] ArrayNode;
        private readonly List<PlaybackNode> ListNodeInParentOrder;
        private readonly List<EffectNodeTrack>[] ArrayAnimationTracks;
        private readonly int DefaultAnimationIndex;

        public readonly List<Drawable> ListDrawable;
        public bool HasBillboards { get; private set; }

        public EffectModelPlayback(EffectModelData Model, VisualEffectAnimation Definition)
        {
            ListNodeInParentOrder = new List<PlaybackNode>();
            ListDrawable = new List<Drawable>();
            this.Model = Model;
            DefaultAnimationIndex = Definition.DefaultAnimationIndex;
            ArrayNode = new PlaybackNode[Model.Nodes.Count];
            ArrayAnimationTracks = new List<EffectNodeTrack>[Definition.Animations.Count];
            for (int A = 0; A < ArrayAnimationTracks.Length; A++)
            {
                ArrayAnimationTracks[A] = new List<EffectNodeTrack>();
            }
            for (int N = 0; N < ArrayNode.Length; N++)
            {
                ArrayNode[N] = new PlaybackNode(Model.Nodes[N]);
            }
            for (int N = 0; N < ArrayNode.Length; N++)
            {
                PlaybackNode Node = ArrayNode[N];
                if (Node.Source.Parent >= 0)
                {
                    Node.Parent = ArrayNode[Node.Source.Parent];
                    Node.Parent.ListChild.Add(Node);
                }
            }

            Dictionary<string, string> DicBillboardMode = new Dictionary<string, string>();
            foreach (VisualEffectAnimation.EffectBillboard Billboard in Definition.Billboards)
            {
                DicBillboardMode.Add(Billboard.Node, Billboard.Mode);
            }
            if (Model.RootNodes != null)
            {
                foreach (int Root in Model.RootNodes)
                {
                    ArrayNode[Root].IsVisible = true;
                }
            }
            foreach (PlaybackNode Node in ArrayNode)
            {
                if (Node.Source.Name != null && DicBillboardMode.TryGetValue(Node.Source.Name, out string Mode))
                {
                    Node.BillboardMode = Mode;
                    Node.AnimatesTransform = true;
                    HasBillboards = true;
                }
                if (Node.Parent == null)
                {
                    Node.IsVisible |= Model.RootNodes == null;
                    AddNodeInParentOrder(Node);
                }
            }
            foreach (EffectNodeTrack Track in Model.Tracks)
            {
                ArrayAnimationTracks[Track.Animation].Add(Track);
                if (Track.Property != "weights")
                {
                    ArrayNode[Track.Node].AnimatesTransform = true;
                }
            }

            foreach (EffectEmitter Emitter in Model.ListEmitter)
            {
                if (Emitter.TemplateNode >= 0)
                {
                    ArrayNode[Emitter.TemplateNode].Emitter = Emitter;
                }
                for (int P = 0; P < Emitter.ListParticle.Count; P++)
                {
                    EffectParticle Particle = Emitter.ListParticle[P];
                    ArrayNode[Particle.Node].Emitter = Emitter;
                    if (P < Emitter.ParticleCount)
                    {
                        ArrayNode[Particle.Node].Particle = Particle;
                    }
                }
            }

            foreach (PlaybackNode Node in ListNodeInParentOrder)
            {
                if (Node.Parent != null)
                {
                    Node.IsVisible = Node.Parent.IsVisible;
                    if (Node.Emitter == null)
                    {
                        Node.Emitter = Node.Parent.Emitter;
                        Node.Particle = Node.Parent.Particle;
                    }
                    Node.BillboardRoot = Node.Parent.BillboardRoot;
                }
                if (Node.BillboardMode != null)
                {
                    Node.BillboardRoot = Node;
                }
                if (!Node.IsVisible || Node.Source.Mesh < 0)
                {
                    continue;
                }
                if (Node.Emitter != null && Node.Emitter.TemplateNode >= 0 && ArrayNode[Node.Emitter.TemplateNode] == Node && Node.Emitter.ParticleCount > 0)
                {
                    continue;
                }
                AddDrawable(Node, Node.Source.Skin);
            }

            foreach (EffectEmitter Emitter in Model.ListEmitter)
            {
                if (Emitter.TemplateNode >= 0 && Emitter.ParticleCount > 0)
                {
                    AddParticles(Emitter, Definition.Animations[DefaultAnimationIndex].Duration);
                }
            }
        }

        private void AddNodeInParentOrder(PlaybackNode Node)
        {
            ListNodeInParentOrder.Add(Node);
            foreach (PlaybackNode Child in Node.ListChild)
            {
                AddNodeInParentOrder(Child);
            }
        }

        private void AddDrawable(PlaybackNode Node, int SkinIndex)
        {
            EffectMesh Mesh = Model.Meshes[Node.Source.Mesh];
            if (Node.BaseWeights == null)
            {
                Node.BaseWeights = Mesh.Weights;
            }
            EffectSkin Skin = null;
            if (SkinIndex >= 0)
            {
                Skin = Model.Skins[SkinIndex];
            }
            ListDrawable.Add(new Drawable(Node, Mesh, Skin, ArrayNode));
        }

        private void AddParticles(EffectEmitter Emitter, float Duration)
        {
            PlaybackNode Template = ArrayNode[Emitter.TemplateNode];
            Random ParticleRandom = new Random(Emitter.Seed);
            float Lifetime = Duration * 0.65f;
            for (int I = 0; I < Emitter.ParticleCount; I++)
            {
#if WINDOWS_UAP
                float SpawnTime = Duration * 0.35f * Convert.ToSingle(ParticleRandom.NextDouble());
                float Horizontal = Emitter.TravelDistance * (Convert.ToSingle(ParticleRandom.NextDouble()) - 0.5f);
#else
                float SpawnTime = Duration * 0.35f * ParticleRandom.NextSingle();
                float Horizontal = Emitter.TravelDistance * (ParticleRandom.NextSingle() - 0.5f);
#endif
                PlaybackNode Node = new PlaybackNode(Template.Source)
                {
                    BaseWeights = Model.Meshes[Template.Source.Mesh].Weights,
                    Emitter = Emitter,
                    Particle = new EffectParticle { SpawnTime = SpawnTime, Lifetime = Lifetime },
                    Travel = new Vector3(Horizontal, Emitter.TravelDistance, 0)
                };
                ListNodeInParentOrder.Add(Node);
                AddDrawable(Node, -1);
            }
        }

        public void SetFrame(int AnimationIndex, float Time, bool FaceCamera, Quaternion ViewRotation)
        {
            Matrix4x4 Facing = Matrix4x4.Identity;
            Matrix4x4 VerticalFacing = Matrix4x4.Identity;
            if (FaceCamera)
            {
                Facing = Matrix4x4.CreateFromQuaternion(Quaternion.Conjugate(ViewRotation));
                VerticalFacing = Facing;
                VerticalFacing.M12 = VerticalFacing.M21 = VerticalFacing.M23 = VerticalFacing.M32 = 0;
                VerticalFacing.M22 = 1;
            }

            foreach (PlaybackNode Node in ListNodeInParentOrder)
            {
                Node.Scale = Node.BaseScale;
                Node.Rotation = Node.BaseRotation;
                Node.Translation = Node.BaseMatrix.Translation;
                Node.Weights = Node.BaseWeights;
            }
            if (AnimationIndex >= 0)
            {
                foreach (EffectNodeTrack Track in ArrayAnimationTracks[AnimationIndex])
                {
                    SampleTrack(ArrayNode[Track.Node], Track, Time);
                }
            }
            foreach (PlaybackNode Node in ListNodeInParentOrder)
            {
                Matrix4x4 Local = Node.BaseMatrix;
                if (Node.AnimatesTransform)
                {
                    Matrix4x4 Basis = Matrix4x4.Identity;
                    if (FaceCamera && Node.BillboardMode != null)
                    {
                        Basis = Facing;
                        if (Node.BillboardMode == "verticalProjected")
                        {
                            Basis = VerticalFacing;
                        }
                    }
                    Local = Matrix4x4.CreateScale(Node.Scale) * Matrix4x4.CreateFromQuaternion(Node.Rotation) * Basis * Matrix4x4.CreateTranslation(Node.Translation);
                }
                if (Node.Travel != Vector3.Zero && AnimationIndex == DefaultAnimationIndex && Node.Particle.Lifetime > 0)
                {
                    Local.Translation += Node.Travel * Math.Clamp((Time - Node.Particle.SpawnTime) / Node.Particle.Lifetime, 0, 1);
                }

                Node.World = Local;
                if (Node.Parent != null)
                {
                    Node.World *= Node.Parent.World;
                }
            }
            foreach (Drawable Drawable in ListDrawable)
            {
                Drawable.UpdateTransform();
            }
        }

        private static void SampleTrack(PlaybackNode Node, EffectNodeTrack Track, float Time)
        {
            int Previous = Array.BinarySearch(Track.Times, Time);
            int Next = Previous;
            float Amount = 0;
            if (Previous < 0)
            {
                Next = Math.Min(~Previous, Track.Times.Length - 1);
                Previous = Math.Max(~Previous - 1, 0);
                if (Track.Linear && Previous != Next)
                {
                    Amount = (Time - Track.Times[Previous]) / (Track.Times[Next] - Track.Times[Previous]);
                }
            }
            float[] ArrayStart = Track.Values[Previous];
            float[] ArrayEnd = Track.Values[Next];
            switch (Track.Property)
            {
                case "translation":
                    Node.Translation = Vector3.Lerp(ReadVector(ArrayStart), ReadVector(ArrayEnd), Amount);
                    break;

                case "scale":
                    Node.Scale = Vector3.Lerp(ReadVector(ArrayStart), ReadVector(ArrayEnd), Amount);
                    break;

                case "rotation":
                    Node.Rotation = Quaternion.Slerp(ReadRotation(ArrayStart), ReadRotation(ArrayEnd), Amount);
                    break;

                case "weights":
                    Node.Weights = ArrayStart;
                    if (Amount > 0)
                    {
                        if (Node.ArrayWeightSample == null)
                        {
                            Node.ArrayWeightSample = new float[ArrayStart.Length];
                        }
                        for (int S = 0; S < ArrayStart.Length; S++)
                        {
                            Node.ArrayWeightSample[S] = ArrayStart[S] + (ArrayEnd[S] - ArrayStart[S]) * Amount;
                        }
                        Node.Weights = Node.ArrayWeightSample;
                    }
                    break;
            }
        }

        private static Vector3 ReadVector(float[] ArrayValue)
        {
            return new Vector3(ArrayValue[0], ArrayValue[1], ArrayValue[2]);
        }

        private static Quaternion ReadRotation(float[] ArrayValue)
        {
            return new Quaternion(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3]);
        }

        private static Matrix4x4 ReadMatrix(float[] ArrayValue)
        {
            return new Matrix4x4(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3], ArrayValue[4], ArrayValue[5], ArrayValue[6], ArrayValue[7], ArrayValue[8], ArrayValue[9], ArrayValue[10], ArrayValue[11], ArrayValue[12], ArrayValue[13], ArrayValue[14], ArrayValue[15]);
        }

        internal sealed class PlaybackNode
        {
            public readonly EffectNode Source;
            public readonly Matrix4x4 BaseMatrix;
            public readonly Vector3 BaseScale;
            public readonly Quaternion BaseRotation;
            public readonly List<PlaybackNode> ListChild;
            public float[] BaseWeights;
            public bool AnimatesTransform;
            public bool IsVisible;
            public PlaybackNode Parent;
            public PlaybackNode BillboardRoot;
            public string BillboardMode;
            public EffectEmitter Emitter;
            public EffectParticle Particle;
            public Vector3 Travel;
            public Vector3 Scale;
            public Quaternion Rotation;
            public Vector3 Translation;
            public float[] Weights;
            public float[] ArrayWeightSample;
            public Matrix4x4 World;

            public PlaybackNode(EffectNode Source)
            {
                ListChild = new List<PlaybackNode>();
                this.Source = Source;
                BaseMatrix = ReadMatrix(Source.Matrix);
                Matrix4x4.Decompose(BaseMatrix, out BaseScale, out BaseRotation, out _);
                if (Source.Scale != null && Source.Rotation != null)
                {
                    BaseScale = ReadVector(Source.Scale);
                    BaseRotation = ReadRotation(Source.Rotation);
                    BaseMatrix = Matrix4x4.CreateScale(BaseScale) * Matrix4x4.CreateFromQuaternion(BaseRotation) * Matrix4x4.CreateTranslation(BaseMatrix.Translation);
                }
                if (Source.Weights != null && Source.Weights.Length > 0)
                {
                    BaseWeights = Source.Weights;
                }
            }
        }

        internal sealed class Drawable
        {
            private readonly PlaybackNode Node;
            private readonly PlaybackNode[] ArrayJoint;
            private readonly Matrix4x4[] ArrayInverseBind;
            private readonly Matrix4x4[] ArrayJointWorld;
            private readonly RigidTransform Rigid;
            private readonly SkinnedTransform Skin;

            public readonly EffectMesh Mesh;
            public readonly IGeometryTransform Transform;
            public EffectEmitter Emitter => Node.Emitter;
            public EffectParticle Particle => Node.Particle;
            public bool HasBillboard => Node.BillboardRoot != null;

            public Vector3 BillboardOrigin => Node.BillboardRoot.World.Translation;

            public Drawable(PlaybackNode Node, EffectMesh Mesh, EffectSkin Binding, PlaybackNode[] ArrayNode)
            {
                this.Node = Node;
                this.Mesh = Mesh;
                if (Binding == null)
                {
                    Rigid = new RigidTransform();
                    Transform = Rigid;
                }
                else
                {
                    ArrayJoint = new PlaybackNode[Binding.Joints.Length];
                    ArrayInverseBind = new Matrix4x4[ArrayJoint.Length];
                    ArrayJointWorld = new Matrix4x4[ArrayJoint.Length];
                    for (int J = 0; J < ArrayJoint.Length; J++)
                    {
                        ArrayJoint[J] = ArrayNode[Binding.Joints[J]];
                        ArrayInverseBind[J] = ReadMatrix(Binding.BindMatrices[J]);
                    }
                    Skin = new SkinnedTransform();
                    Transform = Skin;
                }
            }

            public void UpdateTransform()
            {
                SparseWeight8 Weights = default;
                if (Node.Weights != null)
                {
                    Weights = SparseWeight8.Create(Node.Weights);
                }
                if (Rigid != null)
                {
                    Rigid.Update(Node.World);
                    Rigid.Update(Weights, false);
                }
                else
                {
                    for (int J = 0; J < ArrayJoint.Length; J++)
                    {
                        ArrayJointWorld[J] = ArrayJoint[J].World;
                    }
                    Skin.Update(ArrayInverseBind, ArrayJointWorld);
                    Skin.Update(Weights, false);
                }
            }
        }
    }
}
