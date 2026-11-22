using ProjectEternity.Core.Graphics;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Numerics;

namespace ProjectEternity.Core.Rendering
{
    // Geometry and animation data shared by the effect editor and player.
    public sealed class EffectModelData
    {
        public List<EffectNode> Nodes;
        public List<EffectMesh> Meshes;
        public List<EffectNodeTrack> Tracks;
        public List<EffectSkin> Skins;
        public List<EffectEmitter> ListEmitter;
        public int[] RootNodes;
        public string ImportMetadata;

        public EffectModelData()
        {
            Nodes = new List<EffectNode>();
            Meshes = new List<EffectMesh>();
            Tracks = new List<EffectNodeTrack>();
            Skins = new List<EffectSkin>();
            ListEmitter = new List<EffectEmitter>();
        }

        internal void Validate(VisualEffectAnimation Definition)
        {
            if (Nodes == null || Meshes == null || Tracks == null || Skins == null)
            {
                throw new InvalidDataException("Native scene collections are missing.");
            }

            ValidateEmitters();
            ValidateRoots();
            ValidateNodes();
            ValidateSkins();
            ValidateMaterials(Definition);
            ValidateMeshes(Definition);
            ValidateTracks(Definition);
        }

        private void ValidateEmitters()
        {
            for (int E = 0; E < ListEmitter.Count; E++)
            {
                EffectEmitter Emitter = ListEmitter[E];
                if (Emitter.ParticleCount < 0)
                {
                    throw new InvalidDataException("Particle count must be nonnegative.");
                }

                if (!FloatingPoint.IsFinite(Emitter.TravelDistance) || !FloatingPoint.IsFinite(Emitter.FadeInPercent) || !FloatingPoint.IsFinite(Emitter.FadeOutStartPercent)
                    || !FloatingPoint.IsFinite(Emitter.StartOpacityPercent)
                    || !FloatingPoint.IsFinite(Emitter.PeakOpacityPercent) || !FloatingPoint.IsFinite(Emitter.EndOpacityPercent))
                {
                    throw new InvalidDataException("Invalid emitter settings.");
                }

                if (Emitter.TemplateNode >= 0)
                {
                    if (Emitter.TemplateNode >= Nodes.Count || Nodes[Emitter.TemplateNode].Mesh < 0)
                    {
                        throw new InvalidDataException("An emitter needs a source mesh.");
                    }
                }
                else if (Emitter.ParticleCount > Emitter.ListParticle.Count)
                {
                    throw new InvalidDataException("Particle count exceeds the available imported motion tracks.");
                }

                for (int P = 0; P < Emitter.ListParticle.Count; P++)
                {
                    EffectParticle Particle = Emitter.ListParticle[P];
                    if (Particle.Node < 0 || Particle.Node >= Nodes.Count || Particle.ListSample.Count == 0)
                    {
                        throw new InvalidDataException("Invalid particle motion.");
                    }
                }
            }
        }

        private void ValidateRoots()
        {
            if (RootNodes == null)
            {
                return;
            }

            for (int R = 0; R < RootNodes.Length; R++)
            {
                int Root = RootNodes[R];
                if (Root < 0 || Root >= Nodes.Count)
                {
                    throw new InvalidDataException("Invalid effect scene root.");
                }
            }
        }

        private void ValidateNodes()
        {
            for (int N = 0; N < Nodes.Count; N++)
            {
                EffectNode Node = Nodes[N];
                if (Node == null || Node.Matrix == null || Node.Matrix.Length != 16 || !Finite(Node.Matrix))
                {
                    throw new InvalidDataException("Invalid effect node transform.");
                }

                if (Node.Parent < -1 || Node.Parent >= Nodes.Count || Node.Parent == N)
                {
                    throw new InvalidDataException("Invalid effect node parent.");
                }

                if (Node.Mesh < -1 || Node.Mesh >= Meshes.Count)
                {
                    throw new InvalidDataException("Invalid effect node mesh.");
                }

                if (Node.Skin < -1 || Node.Skin >= Skins.Count)
                {
                    throw new InvalidDataException("Invalid effect skin reference.");
                }

                if (Node.Scale != null && (Node.Scale.Length != 3 || !Finite(Node.Scale)))
                {
                    throw new InvalidDataException("Invalid node scale.");
                }

                if (Node.Rotation != null && (Node.Rotation.Length != 4 || !Finite(Node.Rotation)))
                {
                    throw new InvalidDataException("Invalid node rotation.");
                }

                HashSet<int> Seen = new HashSet<int>();
                int Parent = N;
                while (Parent >= 0)
                {
                    if (!Seen.Add(Parent))
                    {
                        throw new InvalidDataException("Effect hierarchy contains a cycle.");
                    }

                    Parent = Nodes[Parent].Parent;
                    if (Parent < -1 || Parent >= Nodes.Count)
                    {
                        throw new InvalidDataException("Invalid effect node parent.");
                    }
                }

                if (Node.Weights != null && !Finite(Node.Weights))
                {
                    throw new InvalidDataException("Invalid effect node weights.");
                }
            }
        }

        private void ValidateSkins()
        {
            for (int S = 0; S < Skins.Count; S++)
            {
                EffectSkin Skin = Skins[S];
                if (Skin == null || Skin.Joints == null || Skin.BindMatrices == null || Skin.BindMatrices.Length != Skin.Joints.Length)
                {
                    throw new InvalidDataException("Invalid effect skin binding.");
                }

                for (int J = 0; J < Skin.Joints.Length; J++)
                {
                    int Joint = Skin.Joints[J];
                    float[] ArrayBind = Skin.BindMatrices[J];
                    if (Joint < 0 || Joint >= Nodes.Count || ArrayBind == null || ArrayBind.Length != 16 || !Finite(ArrayBind))
                    {
                        throw new InvalidDataException("Invalid effect skin binding.");
                    }
                }
            }
        }

        private static void ValidateMaterials(VisualEffectAnimation Definition)
        {
            for (int M = 0; M < Definition.Materials.Count; M++)
            {
                VisualEffectAnimation.EffectMaterial Material = Definition.Materials[M];
                if (Material.Image < -1 || Material.Image >= Definition.ImageBytes.Count)
                {
                    throw new InvalidDataException("Invalid effect image reference.");
                }

                // Opacity can sit outside 0..1. Playback keeps the stored value.
                if (!FloatingPoint.IsFinite(Material.Opacity) || !FloatingPoint.IsFinite(Material.SelfIllumination))
                {
                    throw new InvalidDataException("Invalid effect material opacity or illumination.");
                }

                float[] ArrayColorAndUv = new float[]
                {
                    Material.BaseColor.X, Material.BaseColor.Y, Material.BaseColor.Z, Material.BaseColor.W,
                    Material.UvOffset.X, Material.UvOffset.Y, Material.UvScale.X, Material.UvScale.Y, Material.UvRotation
                };
                if (!Finite(ArrayColorAndUv))
                {
                    throw new InvalidDataException("Invalid effect material color or UV transform.");
                }
            }
        }

        private void ValidateMeshes(VisualEffectAnimation Definition)
        {
            for (int M = 0; M < Meshes.Count; M++)
            {
                EffectMesh Mesh = Meshes[M];
                if (Mesh == null || Mesh.Primitives == null)
                {
                    throw new InvalidDataException("Missing effect mesh.");
                }

                if (Mesh.Weights != null && !Finite(Mesh.Weights))
                {
                    throw new InvalidDataException("Invalid effect mesh weights.");
                }

                for (int P = 0; P < Mesh.Primitives.Count; P++)
                {
                    EffectPrimitive Part = Mesh.Primitives[P];
                    if (Part == null || Part.Attributes == null || Part.Morphs == null || !Part.Attributes.ContainsKey("POSITION"))
                    {
                        throw new InvalidDataException("Missing effect positions.");
                    }

                    if (Part.Material < -1 || Part.Material >= Definition.Materials.Count)
                    {
                        throw new InvalidDataException("Invalid effect material reference.");
                    }

                    int Count = Part.Attributes["POSITION"].Values.Length / 3;
                    ValidateAttributes(Part.Attributes, Count);
                    for (int I = 0; I < Part.Morphs.Count; I++)
                    {
                        ValidateAttributes(Part.Morphs[I], Count);
                    }

                    if (Part.Attributes["POSITION"].Components != 3)
                    {
                        throw new InvalidDataException("Effect positions require three components.");
                    }

                    if (Part.Indices == null || Part.Indices.Length % 3 != 0)
                    {
                        throw new InvalidDataException("Invalid effect triangle index.");
                    }

                    for (int I = 0; I < Part.Indices.Length; I++)
                    {
                        int Vertex = Part.Indices[I];
                        if (Vertex < 0 || Vertex >= Count)
                        {
                            throw new InvalidDataException("Invalid effect triangle index.");
                        }
                    }
                }
            }
        }

        private void ValidateTracks(VisualEffectAnimation Definition)
        {
            for (int T = 0; T < Tracks.Count; T++)
            {
                EffectNodeTrack Track = Tracks[T];
                if (Track == null || Track.Animation < 0 || Track.Animation >= Definition.Animations.Count || Track.Node < 0 || Track.Node >= Nodes.Count)
                {
                    throw new InvalidDataException("Invalid effect animation reference.");
                }

                if (!Finite(Track.Times) || Track.Times.Length == 0 || Track.Values == null || Track.Values.Length != Track.Times.Length)
                {
                    throw new InvalidDataException("Invalid effect animation samples.");
                }

                int Width = TrackWidth(Track);
                if (Width <= 0)
                {
                    throw new InvalidDataException("Invalid effect animation values.");
                }

                for (int V = 0; V < Track.Values.Length; V++)
                {
                    float[] ArrayValue = Track.Values[V];
                    if (!Finite(ArrayValue) || ArrayValue.Length != Width)
                    {
                        throw new InvalidDataException("Invalid effect animation values.");
                    }
                }

                float Duration = Definition.Animations[Track.Animation].Duration;
                for (int S = 0; S < Track.Times.Length; S++)
                {
                    float Time = Track.Times[S];
                    if (Time < 0 || Time > Duration + 0.00001f || (S > 0 && Time <= Track.Times[S - 1]))
                    {
                        throw new InvalidDataException("Invalid effect animation time.");
                    }
                }
            }
        }

        private int TrackWidth(EffectNodeTrack Track)
        {
            if (Track.Property == "translation" || Track.Property == "scale")
            {
                return 3;
            }

            if (Track.Property == "rotation")
            {
                return 4;
            }

            if (Track.Property == "weights")
            {
                int MeshIndex = Nodes[Track.Node].Mesh;
                if (MeshIndex < 0)
                {
                    return -1;
                }

                return Meshes[MeshIndex].Primitives[0].Morphs.Count;
            }

            return -1;
        }

        private static void ValidateAttributes(Dictionary<string, EffectAttribute> Attributes, int Count)
        {
            if (Attributes == null)
            {
                throw new InvalidDataException("Missing effect attributes.");
            }

            foreach (EffectAttribute Attribute in Attributes.Values)
            {
                if (Attribute == null || Attribute.Components < 1 || Attribute.Components > 4 || !Finite(Attribute.Values) || Attribute.Values.Length != Count * Attribute.Components)
                {
                    throw new InvalidDataException("Invalid effect vertex attribute.");
                }
            }
        }

        private static bool Finite(float[] Values)
        {
            if (Values == null)
            {
                return false;
            }

            for (int V = 0; V < Values.Length; V++)
            {
                if (!FloatingPoint.IsFinite(Values[V]))
                {
                    return false;
                }
            }

            return true;
        }
    }

    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class EffectNode
    {
        public string Name { get; set; }
        public int Parent { get; set; } = -1;
        public int Mesh { get; set; } = -1;

        public EffectNode()
        {
            Matrix = new float[]
            {
                1f, 0f, 0f, 0f,
                0f, 1f, 0f, 0f,
                0f, 0f, 1f, 0f,
                0f, 0f, 0f, 1f
            };
        }


        [Browsable(false)]
        public float[] Matrix { get; set; }

        [Browsable(false)]
        public float[] Weights { get; set; }

        [Browsable(false)]
        public int Skin { get; set; } = -1;

        [Browsable(false)]
        public float[] Scale { get; set; }

        [Browsable(false)]
        public float[] Rotation { get; set; }

        [Browsable(false)]
        public string Metadata { get; set; }

        public float X
        {
            get
            {
                return Matrix[12];
            }

            set
            {
                Matrix[12] = value;
            }
        }

        public float Y
        {
            get
            {
                return Matrix[13];
            }

            set
            {
                Matrix[13] = value;
            }
        }

        public float Z
        {
            get
            {
                return Matrix[14];
            }

            set
            {
                Matrix[14] = value;
            }
        }

        public float ScaleX
        {
            get
            {
                if (Scale == null)
                {
                    return 1;
                }

                return Scale[0];
            }
            set
            {
                EnsureScale();
                Scale[0] = value;
            }
        }

        public float ScaleY
        {
            get
            {
                if (Scale == null)
                {
                    return 1;
                }

                return Scale[1];
            }
            set
            {
                EnsureScale();
                Scale[1] = value;
            }
        }

        public float ScaleZ
        {
            get
            {
                if (Scale == null)
                {
                    return 1;
                }

                return Scale[2];
            }
            set
            {
                EnsureScale();
                Scale[2] = value;
            }
        }

        private void EnsureScale()
        {
            if (Scale != null)
            {
                return;
            }

            Matrix4x4 Transform = new Matrix4x4(Matrix[0], Matrix[1], Matrix[2], Matrix[3], Matrix[4], Matrix[5], Matrix[6], Matrix[7], Matrix[8], Matrix[9], Matrix[10], Matrix[11], Matrix[12], Matrix[13], Matrix[14], Matrix[15]);
            Vector3 ScaleVector;
            Quaternion RotationQuaternion;
            if (!Matrix4x4.Decompose(Transform, out ScaleVector, out RotationQuaternion, out _))
            {
                throw new InvalidOperationException("This matrix cannot be edited as scale and rotation.");
            }

            Scale = new float[] { ScaleVector.X, ScaleVector.Y, ScaleVector.Z };
            Rotation = new float[] { RotationQuaternion.X, RotationQuaternion.Y, RotationQuaternion.Z, RotationQuaternion.W };
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public sealed class EffectMesh
    {
        public string Name { get; set; }
        public float[] Weights { get; set; }
        public List<EffectPrimitive> Primitives { get; set; }

        public EffectMesh()
        {
            Primitives = new List<EffectPrimitive>();
        }

    }

    public sealed class EffectSkin
    {
        public string Name { get; set; }
        public int[] Joints { get; set; }
        public float[][] BindMatrices { get; set; }
    }

    public sealed class EffectPrimitive
    {
        public int Material { get; set; } = -1;
        public int[] Indices { get; set; }
        public Dictionary<string, EffectAttribute> Attributes { get; set; }
        public List<Dictionary<string, EffectAttribute>> Morphs { get; set; }

        public EffectPrimitive()
        {
            Attributes = new Dictionary<string, EffectAttribute>();
            Morphs = new List<Dictionary<string, EffectAttribute>>();
        }

    }

    public sealed class EffectAttribute
    {
        public int Components { get; set; }
        public float[] Values { get; set; }
    }

    public sealed class EffectNodeTrack
    {
        public int Animation { get; set; }
        public int Node { get; set; }
        public string Property { get; set; }
        public bool Linear { get; set; } = true;
        public float[] Times { get; set; }
        public float[][] Values { get; set; }
    }
}
