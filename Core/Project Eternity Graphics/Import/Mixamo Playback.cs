using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Graphics.Importing
{
    // Workers read the files. Only the game thread poses the live armature.
    public static class MixamoPlayback
    {
        private static readonly ConditionalWeakTable<ArmatureInstance, Playback> Players = new ConditionalWeakTable<ArmatureInstance, Playback>();
        // Each file lives as long as a body that can play it.
        private static readonly Dictionary<string, WeakReference<MixamoClipFile>> DicClipFileByPath = new Dictionary<string, WeakReference<MixamoClipFile>>(StringComparer.OrdinalIgnoreCase);

        public static void Attach(ArmatureInstance Armature, ModelRoot Root, IReadOnlyList<string> Files, List<string> Names)
        {
            if (!MixamoClips.HasHips(Root))
            {
                return;
            }

            Playback Player = new Playback(Names.Count, Armature);
            List<string> ListStoredClip = new List<string>(Names);
            foreach (string FilePath in Files)
            {
                string Name = Path.GetFileNameWithoutExtension(FilePath);
                if (MixamoClips.IsCovered(ListStoredClip, Names, Name))
                {
                    continue;
                }

                Player.ListClip.Add(new BoundClip(GetClipFile(Path.GetFullPath(FilePath))));
                Names.Add(Name);
            }

            Players.Add(Armature, Player);
        }

        private static MixamoClipFile GetClipFile(string FilePath)
        {
            lock (DicClipFileByPath)
            {
                WeakReference<MixamoClipFile> Reference;
                MixamoClipFile File;
                if (!DicClipFileByPath.TryGetValue(FilePath, out Reference) || !Reference.TryGetTarget(out File))
                {
                    File = new MixamoClipFile(FilePath);
                    DicClipFileByPath[FilePath] = new WeakReference<MixamoClipFile>(File);
                }

                return File;
            }
        }

        // Gameplay also takes exact samples to calibrate feet, hands and seats.
        public static void SampleMotionFrame(this ArmatureInstance Armature, int Track, float Seconds, bool Loop)
        {
            Sample(Armature, Track, Seconds, Loop, true);
        }

        public static void Sample(ArmatureInstance Armature, int Track, float Seconds, bool Loop, bool RequirePose)
        {
            Playback Player;
            if (!Players.TryGetValue(Armature, out Player) || Track < Player.First)
            {
                Armature.SetAnimationFrame(Track, Seconds, Loop);
                return;
            }

            BoundClip Clip = Player.ListClip[Track - Player.First];
            if (!RequirePose && !Clip.File.HasRead())
            {
                Clip.File.StartReading();
                return;
            }

            MixamoMotion Motion = Clip.File.GetMotion();
            float Duration = Motion.GetSeconds(Motion.LastFrame);
            if (Loop && Duration > 0f)
            {
                Seconds %= Duration;
            }

            Armature.SetPoseTransforms();
            Player.Pose(Armature, Clip, Motion, Seconds);
        }

        // Starts reading a clip on a worker, so the frame that first poses it does not wait for it.
        public static void Prepare(ArmatureInstance Armature, int Track)
        {
            Playback Player;
            if (Players.TryGetValue(Armature, out Player) && Track >= Player.First)
            {
                Player.ListClip[Track - Player.First].File.StartReading();
            }
        }

        // True when the clip can be posed without waiting: a clip stored in the model, or one a worker has finished reading.
        public static bool HasRead(ArmatureInstance Armature, int Track)
        {
            Playback Player;
            if (!Players.TryGetValue(Armature, out Player) || Track < Player.First)
            {
                return true;
            }

            return Player.ListClip[Track - Player.First].File.HasRead();
        }

        public static float Duration(ArmatureInstance Armature, int Track)
        {
            Playback Player;
            Players.TryGetValue(Armature, out Player);
            return Player.ListClip[Track - Player.First].File.GetDuration();
        }

        // The clips one body can play from files, with the pose it rests in.
        private sealed class Playback
        {
            public readonly int First;
            public readonly List<BoundClip> ListClip;
            private readonly List<string> ListNodeName;
            private readonly List<AffineTransform> ListBindPose;

            public Playback(int First, ArmatureInstance Armature)
            {
                this.First = First;
                ListClip = new List<BoundClip>();
                ListNodeName = new List<string>();
                ListBindPose = new List<AffineTransform>();
                foreach (NodeInstance Node in Armature.LogicalNodes)
                {
                    ListNodeName.Add(Node.Name);
                    ListBindPose.Add(Node.LocalTransform.GetDecomposed());
                }
            }

            public void Pose(ArmatureInstance Armature, BoundClip Clip, MixamoMotion Motion, float Seconds)
            {
                if (!Clip.IsBound())
                {
                    Clip.Bind(Motion, ListNodeName);
                }

                double Place = Math.Clamp(Seconds * Motion.TicksPerSecond, 0d, Motion.LastFrame);
                int Frame = Math.Min((int)Place, Motion.LastFrame);
                float Amount = (float)(Place - Frame);
                foreach (BoundBone Bone in Clip.ListBone)
                {
                    AffineTransform Bind = ListBindPose[Bone.NodeIndex];
                    NodeInstance Node = Armature.LogicalNodes[Bone.NodeIndex];
                    AffineTransform NodePose = Bind.WithRotation(Bone.Motion.GetRotation(Bind.Rotation, Frame, Amount));
                    if (Bone.Motion.ArrayMove != null)
                    {
                        NodePose = NodePose.WithTranslation(Bone.Motion.GetPosition(Bind.Rotation, Bind.Translation, Frame, Amount));
                    }

                    Node.LocalTransform = NodePose;
                }
            }
        }

        // A file with the nodes of one body that its bones move.
        private sealed class BoundClip
        {
            public readonly MixamoClipFile File;
            // Null until the clip is first posed.
            public List<BoundBone> ListBone;

            public BoundClip(MixamoClipFile File)
            {
                this.File = File;
            }

            public bool IsBound()
            {
                return ListBone != null;
            }

            public void Bind(MixamoMotion Motion, List<string> ListNodeName)
            {
                Dictionary<string, MixamoBoneMotion> DicMotionByName = new Dictionary<string, MixamoBoneMotion>();
                foreach (MixamoBoneMotion MovedBone in Motion.ListBone)
                {
                    DicMotionByName.Add(MovedBone.Name, MovedBone);
                }

                ListBone = new List<BoundBone>();
                for (int N = 0; N < ListNodeName.Count; N++)
                {
                    MixamoBoneMotion NodeMotion;
                    if (!string.IsNullOrEmpty(ListNodeName[N]) && DicMotionByName.TryGetValue(ListNodeName[N], out NodeMotion))
                    {
                        ListBone.Add(new BoundBone(N, NodeMotion));
                    }
                }

                if (ListBone.Count < MixamoMotion.FewestBones)
                {
                    ListBone.Clear();
                }
            }
        }

        private sealed class BoundBone
        {
            public readonly int NodeIndex;
            public readonly MixamoBoneMotion Motion;

            public BoundBone(int NodeIndex, MixamoBoneMotion Motion)
            {
                this.NodeIndex = NodeIndex;
                this.Motion = Motion;
            }
        }
    }
}
