using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.Core.Rendering
{
    internal static class EffectModelBinary
    {
        internal static EffectModelData Read(BinaryReader Reader)
        {
            EffectModelData Model = new EffectModelData();
            int NodeCount = Reader.ReadInt32();
            for (int I = 0; I < NodeCount; I++)
            {
                EffectNode Node = new EffectNode();
                Node.Name = ReadString(Reader);
                Node.Parent = Reader.ReadInt32();
                Node.Mesh = Reader.ReadInt32();
                Node.Matrix = ReadFloats(Reader);
                Node.Weights = ReadFloats(Reader);
                Node.Skin = Reader.ReadInt32();
                Node.Scale = ReadFloats(Reader);
                Node.Rotation = ReadFloats(Reader);
                Node.Metadata = ReadString(Reader);
                Model.Nodes.Add(Node);
            }

            int MeshCount = Reader.ReadInt32();
            for (int I = 0; I < MeshCount; I++)
            {
                EffectMesh Mesh = new EffectMesh();
                Mesh.Name = ReadString(Reader);
                Mesh.Weights = ReadFloats(Reader);
                int PrimitiveCount = Reader.ReadInt32();
                for (int P = 0; P < PrimitiveCount; P++)
                {
                    EffectPrimitive Primitive = new EffectPrimitive();
                    Primitive.Material = Reader.ReadInt32();
                    Primitive.Indices = ReadInts(Reader);
                    Primitive.Attributes = ReadAttributes(Reader);
                    int MorphCount = Reader.ReadInt32();
                    for (int M = 0; M < MorphCount; M++)
                    {
                        Primitive.Morphs.Add(ReadAttributes(Reader));
                    }
                    Mesh.Primitives.Add(Primitive);
                }
                Model.Meshes.Add(Mesh);
            }

            int TrackCount = Reader.ReadInt32();
            for (int I = 0; I < TrackCount; I++)
            {
                EffectNodeTrack Track = new EffectNodeTrack();
                Track.Animation = Reader.ReadInt32();
                Track.Node = Reader.ReadInt32();
                Track.Property = ReadString(Reader);
                Track.Linear = Reader.ReadBoolean();
                Track.Times = ReadFloats(Reader);
                Track.Values = ReadFloatArrays(Reader);
                Model.Tracks.Add(Track);
            }

            int SkinCount = Reader.ReadInt32();
            for (int I = 0; I < SkinCount; I++)
            {
                EffectSkin Skin = new EffectSkin();
                Skin.Name = ReadString(Reader);
                Skin.Joints = ReadInts(Reader);
                Skin.BindMatrices = ReadFloatArrays(Reader);
                Model.Skins.Add(Skin);
            }

            int EmitterCount = Reader.ReadInt32();
            for (int I = 0; I < EmitterCount; I++)
            {
                EffectEmitter Emitter = new EffectEmitter();
                Emitter.Name = ReadString(Reader);
                Emitter.ParticleCount = Reader.ReadInt32();
                Emitter.Seed = Reader.ReadInt32();
                Emitter.ImportedSeed = Reader.ReadInt32();
                Emitter.TemplateNode = Reader.ReadInt32();
                Emitter.TravelDistance = Reader.ReadSingle();
                Emitter.StartOpacityPercent = Reader.ReadSingle();
                Emitter.PeakOpacityPercent = Reader.ReadSingle();
                Emitter.EndOpacityPercent = Reader.ReadSingle();
                Emitter.FadeInPercent = Reader.ReadSingle();
                Emitter.FadeOutStartPercent = Reader.ReadSingle();
                int ParticleCount = Reader.ReadInt32();
                for (int P = 0; P < ParticleCount; P++)
                {
                    EffectParticle Particle = new EffectParticle();
                    Particle.Node = Reader.ReadInt32();
                    int SampleCount = Reader.ReadInt32();
                    for (int S = 0; S < SampleCount; S++)
                    {
                        EffectParticleSample Sample = new EffectParticleSample();
                        Sample.Time = Reader.ReadSingle();
                        Sample.Age = Reader.ReadSingle();
                        Sample.Lifetime = Reader.ReadSingle();
                        Particle.ListSample.Add(Sample);
                    }
                    Emitter.ListParticle.Add(Particle);
                }
                Model.ListEmitter.Add(Emitter);
            }

            Model.RootNodes = ReadInts(Reader);
            Model.ImportMetadata = ReadString(Reader);
            return Model;
        }

        internal static void Write(BinaryWriter Writer, EffectModelData Model)
        {
            Writer.Write(Model.Nodes.Count);
            foreach (EffectNode Node in Model.Nodes)
            {
                WriteString(Writer, Node.Name);
                Writer.Write(Node.Parent);
                Writer.Write(Node.Mesh);
                WriteFloats(Writer, Node.Matrix);
                WriteFloats(Writer, Node.Weights);
                Writer.Write(Node.Skin);
                WriteFloats(Writer, Node.Scale);
                WriteFloats(Writer, Node.Rotation);
                WriteString(Writer, Node.Metadata);
            }

            Writer.Write(Model.Meshes.Count);
            foreach (EffectMesh Mesh in Model.Meshes)
            {
                WriteString(Writer, Mesh.Name);
                WriteFloats(Writer, Mesh.Weights);
                Writer.Write(Mesh.Primitives.Count);
                foreach (EffectPrimitive Primitive in Mesh.Primitives)
                {
                    Writer.Write(Primitive.Material);
                    WriteInts(Writer, Primitive.Indices);
                    WriteAttributes(Writer, Primitive.Attributes);
                    Writer.Write(Primitive.Morphs.Count);
                    foreach (Dictionary<string, EffectAttribute> DicMorph in Primitive.Morphs)
                    {
                        WriteAttributes(Writer, DicMorph);
                    }
                }
            }

            Writer.Write(Model.Tracks.Count);
            foreach (EffectNodeTrack Track in Model.Tracks)
            {
                Writer.Write(Track.Animation);
                Writer.Write(Track.Node);
                WriteString(Writer, Track.Property);
                Writer.Write(Track.Linear);
                WriteFloats(Writer, Track.Times);
                WriteFloatArrays(Writer, Track.Values);
            }

            Writer.Write(Model.Skins.Count);
            foreach (EffectSkin Skin in Model.Skins)
            {
                WriteString(Writer, Skin.Name);
                WriteInts(Writer, Skin.Joints);
                WriteFloatArrays(Writer, Skin.BindMatrices);
            }

            Writer.Write(Model.ListEmitter.Count);
            foreach (EffectEmitter Emitter in Model.ListEmitter)
            {
                WriteString(Writer, Emitter.Name);
                Writer.Write(Emitter.ParticleCount);
                Writer.Write(Emitter.Seed);
                Writer.Write(Emitter.ImportedSeed);
                Writer.Write(Emitter.TemplateNode);
                Writer.Write(Emitter.TravelDistance);
                Writer.Write(Emitter.StartOpacityPercent);
                Writer.Write(Emitter.PeakOpacityPercent);
                Writer.Write(Emitter.EndOpacityPercent);
                Writer.Write(Emitter.FadeInPercent);
                Writer.Write(Emitter.FadeOutStartPercent);
                Writer.Write(Emitter.ListParticle.Count);
                foreach (EffectParticle Particle in Emitter.ListParticle)
                {
                    Writer.Write(Particle.Node);
                    Writer.Write(Particle.ListSample.Count);
                    foreach (EffectParticleSample Sample in Particle.ListSample)
                    {
                        Writer.Write(Sample.Time);
                        Writer.Write(Sample.Age);
                        Writer.Write(Sample.Lifetime);
                    }
                }
            }

            WriteInts(Writer, Model.RootNodes);
            WriteString(Writer, Model.ImportMetadata);
        }

        private static Dictionary<string, EffectAttribute> ReadAttributes(BinaryReader Reader)
        {
            Dictionary<string, EffectAttribute> DicAttributes = new Dictionary<string, EffectAttribute>();
            int Count = Reader.ReadInt32();
            for (int I = 0; I < Count; I++)
            {
                string Name = Reader.ReadString();
                EffectAttribute Attribute = new EffectAttribute();
                Attribute.Components = Reader.ReadInt32();
                Attribute.Values = ReadFloats(Reader);
                DicAttributes.Add(Name, Attribute);
            }
            return DicAttributes;
        }

        private static void WriteAttributes(BinaryWriter Writer, Dictionary<string, EffectAttribute> Attributes)
        {
            Writer.Write(Attributes.Count);
            foreach (KeyValuePair<string, EffectAttribute> Entry in Attributes)
            {
                Writer.Write(Entry.Key);
                Writer.Write(Entry.Value.Components);
                WriteFloats(Writer, Entry.Value.Values);
            }
        }

        private static string ReadString(BinaryReader Reader)
        {
            if (Reader.ReadBoolean())
            {
                return Reader.ReadString();
            }
            return null;
        }

        private static void WriteString(BinaryWriter Writer, string Value)
        {
            Writer.Write(Value != null);
            if (Value != null)
            {
                Writer.Write(Value);
            }
        }

        private static int[] ReadInts(BinaryReader Reader)
        {
            if (!Reader.ReadBoolean())
            {
                return null;
            }
            int Count = Reader.ReadInt32();
            int[] ArrayValues = new int[Count];
            for (int V = 0; V < Count; V++)
            {
                ArrayValues[V] = Reader.ReadInt32();
            }
            return ArrayValues;
        }

        private static void WriteInts(BinaryWriter Writer, int[] Values)
        {
            Writer.Write(Values != null);
            if (Values != null)
            {
                Writer.Write(Values.Length);
                foreach (int Value in Values)
                {
                    Writer.Write(Value);
                }
            }
        }

        private static float[] ReadFloats(BinaryReader Reader)
        {
            if (!Reader.ReadBoolean())
            {
                return null;
            }
            int Count = Reader.ReadInt32();
            float[] ArrayValues = new float[Count];
            for (int V = 0; V < Count; V++)
            {
                ArrayValues[V] = Reader.ReadSingle();
            }
            return ArrayValues;
        }

        private static void WriteFloats(BinaryWriter Writer, float[] Values)
        {
            Writer.Write(Values != null);
            if (Values != null)
            {
                Writer.Write(Values.Length);
                foreach (float Value in Values)
                {
                    Writer.Write(Value);
                }
            }
        }

        private static float[][] ReadFloatArrays(BinaryReader Reader)
        {
            if (!Reader.ReadBoolean())
            {
                return null;
            }
            int Count = Reader.ReadInt32();
            float[][] ArrayValues = new float[Count][];
            for (int V = 0; V < Count; V++)
            {
                ArrayValues[V] = ReadFloats(Reader);
            }
            return ArrayValues;
        }

        private static void WriteFloatArrays(BinaryWriter Writer, float[][] Values)
        {
            Writer.Write(Values != null);
            if (Values != null)
            {
                Writer.Write(Values.Length);
                foreach (float[] ArrayValue in Values)
                {
                    WriteFloats(Writer, ArrayValue);
                }
            }
        }
    }
}
