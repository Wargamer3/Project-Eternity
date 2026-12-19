using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using SharpGLTF.Animations;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Graphics.Importing
{
    // Workers own their temporary glTF skeleton. Only the game thread poses the live armature.
    public static class MixamoPlayback
    {
        private static readonly ConditionalWeakTable<ArmatureInstance, Playback> Players;
        private static readonly Dictionary<string, WeakReference<Rig>> Rigs;

        static MixamoPlayback()
        {
            Players = new ConditionalWeakTable<ArmatureInstance, Playback>();
            Rigs = new Dictionary<string, WeakReference<Rig>>(StringComparer.OrdinalIgnoreCase);
        }

        internal static void Attach(ArmatureInstance Armature, string ModelPath, ModelRoot Root, IReadOnlyList<string> Files, List<string> Names)
        {
            if (!MixamoClips.HasHips(Root))
            {
                return;
            }
            string Key = Path.GetFullPath(ModelPath);
            Rig Skeleton;
            lock (Rigs)
            {
                if (!Rigs.TryGetValue(Key, out WeakReference<Rig> Reference) || !Reference.TryGetTarget(out Skeleton) || Skeleton.Modified != File.GetLastWriteTimeUtc(Key))
                {
                    Skeleton = new Rig(Key, Armature);
                    Rigs[Key] = new WeakReference<Rig>(Skeleton);
                }
            }
            Playback Player = new Playback(Names.Count);
            List<string> ListStoredClip = new List<string>(Names);
            foreach (string File in Files)
            {
                string Name = Path.GetFileNameWithoutExtension(File);
                if (MixamoClips.IsCovered(ListStoredClip, Names, Name))
                {
                    continue;
                }
                Player.Clips.Add(Skeleton.GetClip(Path.GetFullPath(File)));
                Names.Add(Name);
            }
            Players.Add(Armature, Player);
        }

        // Gameplay also takes exact samples to calibrate feet, hands and seats.
        public static void SampleMotionFrame(this ArmatureInstance Armature, int Track, float Seconds, bool Loop)
        {
            Sample(Armature, Track, Seconds, Loop, true);
        }

        internal static void Sample(ArmatureInstance Armature, int Track, float Seconds, bool Loop, bool RequirePose)
        {
            if (!Players.TryGetValue(Armature, out Playback Player) || Track < Player.First)
            {
                Armature.SetAnimationFrame(Track, Seconds, Loop);
                return;
            }
            Clip Motion = Player.Clips[Track - Player.First];
            Task<Curves> Work = Motion.Work.Value;
            if (!RequirePose && !Work.IsCompleted)
            {
                return;
            }
            Curves Data = Work.GetAwaiter().GetResult();
            if (Loop && Data.Duration > 0f)
            {
                Seconds %= Data.Duration;
            }
            Armature.SetPoseTransforms();
            foreach (Bone Channel in Data.Bones)
            {
                NodeInstance Node = Armature.LogicalNodes[Channel.Index];
                AffineTransform Pose = Node.LocalTransform.GetDecomposed();
                if (Channel.Rotation != null)
                {
                    Pose = Pose.WithRotation(Channel.Rotation.GetPoint(Seconds));
                }
                if (Channel.Translation != null)
                {
                    Pose = Pose.WithTranslation(Channel.Translation.GetPoint(Seconds));
                }
                Node.LocalTransform = Pose;
            }
        }

        // Starts reading a clip on a worker, so the frame that first poses it does not wait for it.
        internal static void Prepare(ArmatureInstance Armature, int Track)
        {
            if (!Players.TryGetValue(Armature, out Playback Player) || Track < Player.First)
            {
                return;
            }
            _ = Player.Clips[Track - Player.First].Work.Value;
        }

        // True when the clip can be posed without waiting: a clip stored in the model, or one a worker has finished reading.
        internal static bool HasRead(ArmatureInstance Armature, int Track)
        {
            if (!Players.TryGetValue(Armature, out Playback Player) || Track < Player.First)
            {
                return true;
            }
            Clip Motion = Player.Clips[Track - Player.First];
            return Motion.Work.IsValueCreated && Motion.Work.Value.IsCompleted;
        }

        internal static float Duration(ArmatureInstance Armature, int Track)
        {
            if (!Players.TryGetValue(Armature, out Playback Player))
            {
                throw new InvalidOperationException("The character animation library is unavailable.");
            }
            return Player.Clips[Track - Player.First].Duration.Value;
        }

        private sealed class Playback
        {
            internal readonly int First;
            internal readonly List<Clip> Clips;

            internal Playback(int First)
            {
                this.First = First;
                Clips = new List<Clip>();
            }
        }

        private sealed class Rig
        {
            internal readonly DateTime Modified;
            private readonly Dictionary<string, Clip> Clips;
            private readonly List<KeyValuePair<string, AffineTransform>> BindPose;

            internal Rig(string Path, ArmatureInstance Armature)
            {
                Modified = File.GetLastWriteTimeUtc(Path);
                Clips = new Dictionary<string, Clip>(StringComparer.OrdinalIgnoreCase);
                BindPose = new List<KeyValuePair<string, AffineTransform>>();
                foreach (NodeInstance Node in Armature.LogicalNodes)
                {
                    BindPose.Add(new KeyValuePair<string, AffineTransform>(Node.Name, Node.LocalTransform));
                }
            }

            internal Clip GetClip(string Path)
            {
                lock (Clips)
                {
                    if (!Clips.TryGetValue(Path, out Clip Motion))
                    {
                        Motion = new Clip(Path, this);
                        Clips.Add(Path, Motion);
                    }
                    return Motion;
                }
            }

            internal Curves Read(string File)
            {
                ModelRoot Root = ModelRoot.CreateModel();
                Scene Scene = Root.UseScene(0);
                foreach (KeyValuePair<string, AffineTransform> Joint in BindPose)
                {
                    Scene.CreateNode(Joint.Key).LocalTransform = Joint.Value;
                }
                MixamoClips.Add(Root, new string[] { File }, null);
                Curves Result = new Curves();
                if (Root.LogicalAnimations.Count == 0)
                {
                    return Result;
                }
                Animation Animation = Root.LogicalAnimations[0];
                Result.Duration = Animation.Duration;
                Dictionary<int, Bone> Channels = new Dictionary<int, Bone>();
                foreach (AnimationChannel Channel in Animation.Channels)
                {
                    int Index = Channel.TargetNode.LogicalIndex;
                    if (!Channels.TryGetValue(Index, out Bone Target))
                    {
                        Target = new Bone();
                        Target.Index = Index;
                        Channels.Add(Index, Target);
                        Result.Bones.Add(Target);
                    }
                    if (Channel.TargetNodePath == PropertyPath.rotation)
                    {
                        Target.Rotation = Channel.GetRotationSampler().CreateCurveSampler(true);
                    }
                    else if (Channel.TargetNodePath == PropertyPath.translation)
                    {
                        Target.Translation = Channel.GetTranslationSampler().CreateCurveSampler(true);
                    }
                }
                return Result;
            }
        }

        private sealed class Bone
        {
            internal int Index;
            internal ICurveSampler<Quaternion> Rotation;
            internal ICurveSampler<Vector3> Translation;
        }

        private sealed class Curves
        {
            internal float Duration;
            internal readonly List<Bone> Bones;

            internal Curves()
            {
                Bones = new List<Bone>();
            }
        }

        private sealed class Clip
        {
            internal readonly Lazy<Task<Curves>> Work;
            internal readonly Lazy<float> Duration;

            internal Clip(string Path, Rig Rig)
            {
                Work = new Lazy<Task<Curves>>(() => Task.Run(() => Rig.Read(Path)));
                Duration = new Lazy<float>(() => ReadDuration(Path));
            }

            private float ReadDuration(string Path)
            {
                if (Work.IsValueCreated && Work.Value.IsCompletedSuccessfully)
                {
                    return Work.Value.Result.Duration;
                }
                // FBX stores the take span separately from the keyframes. Seek over the mesh and curve payloads.
                using (BinaryReader Reader = new BinaryReader(File.OpenRead(Path)))
                {
                    if (Encoding.ASCII.GetString(Reader.ReadBytes(23)) == "Kaydara FBX Binary  \0\u001a\0")
                    {
                        bool Wide = Reader.ReadInt32() >= 7500;
                        if (FindNode(Reader, Wide, "Takes") && FindNode(Reader, Wide, "Take") && FindNode(Reader, Wide, "LocalTime", true) && Reader.ReadByte() == 'L')
                        {
                            long Start = Reader.ReadInt64();
                            if (Reader.ReadByte() == 'L')
                            {
                                long End = Reader.ReadInt64();
                                if (End > Start)
                                {
                                    return (float)((End - (double)Start) / 46186158000d);
                                }
                            }
                        }
                    }
                }
                return Work.Value.GetAwaiter().GetResult().Duration;
            }

            private static bool FindNode(BinaryReader Reader, bool Wide, string Wanted, bool Properties = false)
            {
                Stream Stream = Reader.BaseStream;
                while (Stream.Position + 25 < Stream.Length)
                {
                    long End;
                    long Size;
                    if (Wide)
                    {
                        End = Reader.ReadInt64();
                        Reader.ReadInt64();
                        Size = Reader.ReadInt64();
                    }
                    else
                    {
                        End = Reader.ReadUInt32();
                        Reader.ReadUInt32();
                        Size = Reader.ReadUInt32();
                    }
                    int Length = Reader.ReadByte();
                    string Name = Encoding.ASCII.GetString(Reader.ReadBytes(Length));
                    if (End <= Stream.Position || End > Stream.Length || Size < 0 || Size > End - Stream.Position)
                    {
                        return false;
                    }
                    if (Name == Wanted)
                    {
                        if (!Properties)
                        {
                            Stream.Position += Size;
                        }
                        return true;
                    }
                    Stream.Position = End;
                }
                return false;
            }
        }
    }
}
