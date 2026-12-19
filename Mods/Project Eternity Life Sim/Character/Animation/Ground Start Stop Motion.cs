using ProjectEternity.Core.Graphics.Importing;
using ProjectEternity.Core.Graphics;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum StartStopPhases { None, Starting, Stopping }

    public sealed class GroundStartStopMotion
    {
        public StartStopPhases Phase { get; private set; }
        public string ClipName
        {
            get
            {
                if (Clip == null)
                {
                    return string.Empty;
                }
        
                return Clip.Name;
            }
        }
        ArmatureInstance Rig;
        TransitionClip Clip;
        float Elapsed;
        float PreviousSpeed;
        float PreviousDesired;
        bool Tracking;
        readonly List<Matrix4x4> ListBase;
        readonly List<Matrix4x4> ListLast;
        readonly List<Matrix4x4> ListEntry;
        readonly List<TransitionClip> ListStarts;
        readonly List<TransitionClip> ListStops;

        sealed class TransitionClip
        {
            public readonly string Name;
            public int Track;
            public float Duration;

            public TransitionClip(string Name)
            {
                this.Name = Name;
            }
        }

        public GroundStartStopMotion()
        {
            ListBase = new List<Matrix4x4>();
            ListLast = new List<Matrix4x4>();
            ListEntry = new List<Matrix4x4>();
            ListStarts = new List<TransitionClip>
            {
                new TransitionClip("Locomotion Walk Start"), new TransitionClip("Locomotion Run Start"), new TransitionClip("Locomotion Sprint Start")
            };
            ListStops = new List<TransitionClip>
            {
                new TransitionClip("Locomotion Walk Stop"), new TransitionClip("Locomotion Run Stop"), new TransitionClip("Locomotion Sprint Stop")
            };
        }

        // Starts reading the start and stop clips in the background.
        internal void PrepareClips(GltfModel Body)
        {
            foreach (TransitionClip StartClip in ListStarts)
            {
                Body.PrepareAnimation(StartClip.Name);
            }
            foreach (TransitionClip StopClip in ListStops)
            {
                Body.PrepareAnimation(StopClip.Name);
            }
        }


        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            GroundLocomotion Gait = Owner.Movement.Locomotion;
            if (Owner.Movement.Jumping.Active || Gait.Forward < .8f || MathF.Abs(Gait.Sideways) > .25f || Owner.Movement.Turning.PivotBlend > .05f)
            {
                Reset();
                return;
            }
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (Rig != Armature)
            {
                Reset();
                Rig = Armature;
                List<string> ListNames = new List<string>(Owner.Animation.BodyModel.AnimationNames);
                List<TransitionClip> ListClips = new List<TransitionClip>(ListStarts);
                ListClips.AddRange(ListStops);
                foreach (TransitionClip LoadedClip in ListClips)
                {
                    LoadedClip.Track = ListNames.IndexOf(LoadedClip.Name);
                    LoadedClip.Duration = Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(LoadedClip.Name));
                }
            }
            float Speed = Gait.Speed;
            float Desired = Gait.DesiredSpeed;
            float BaseSpeed = MathF.Max(1f, Owner.Movement.BaseMoveSpeed * Owner.Movement.GroundMovementMultiplier);
            if (!Tracking)
            {
                Tracking = true;
                PreviousSpeed = Speed;
                PreviousDesired = Desired;
            }
            if (Desired > .5f && Speed > 2f && (PreviousSpeed <= 2f || PreviousDesired <= .5f))
            {
                Begin(StartStopPhases.Starting, ListStarts[GetPace(Desired / BaseSpeed)]);
            }
            else if (PreviousSpeed > 2f && ((Desired <= .5f && PreviousDesired > .5f) || (Speed <= .5f && Desired > .5f)))
            {
                Begin(StartStopPhases.Stopping, ListStops[GetPace(PreviousSpeed / BaseSpeed)]);
            }
            PreviousSpeed = Speed;
            PreviousDesired = Desired;
            if (Phase != StartStopPhases.None && Clip.Track >= 0)
            {
                Save(ListBase, ListNodes);
                Elapsed = MathF.Min(Elapsed + Seconds, Clip.Duration);
                float Weight = SeatMotion.Smooth(Elapsed / .07f) * (1f - SeatMotion.Smooth((Elapsed - Clip.Duration + .14f) / .14f));
                Armature.SampleMotionFrame(Clip.Track, Elapsed, false);
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    string Name = ListNodes[N].Name;
                    Matrix4x4 Pose = ListBase[N];
                    if (Name.EndsWith("Hips", StringComparison.Ordinal) || Name.Contains("Spine") || Name.EndsWith("Neck", StringComparison.Ordinal) || Name.EndsWith("Head", StringComparison.Ordinal))
                    {
                        Pose = SeatMotion.Blend(Pose, ListNodes[N].LocalMatrix, Weight);
                        if (ListEntry.Count == ListNodes.Count && Elapsed < .08f)
                        {
                            Pose = SeatMotion.Blend(ListEntry[N], Pose, SeatMotion.Smooth(Elapsed / .08f));
                        }
                    }
                    Armature.SetLocalMatrix(Name, Pose);
                }
                if (Elapsed >= Clip.Duration)
                {
                    Phase = StartStopPhases.None;
                    Clip = null;
                }
            }
            Save(ListLast, ListNodes);
        }

        void Begin(StartStopPhases NextPhase, TransitionClip NextClip)
        {
            Phase = NextPhase;
            Clip = NextClip;
            Elapsed = 0f;
            ListEntry.Clear();
            ListEntry.AddRange(ListLast);
        }

        static int GetPace(float Ratio)
        {
            if (Ratio > 2.1f)
            {
                return 2;
            }
        
            if (Ratio > 1.35f)
            {
                return 1;
            }
        
            return 0;
        }

        static void Save(List<Matrix4x4> ListPose, IReadOnlyList<NodeInstance> ListNodes)
        {
            ListPose.Clear();
            foreach (NodeInstance PoseNode in ListNodes)
            {
                ListPose.Add(PoseNode.LocalMatrix);
            }
        }

        public void Reset()
        {
            Phase = StartStopPhases.None;
            Clip = null;
            Elapsed = 0f;
            PreviousSpeed = 0f;
            PreviousDesired = 0f;
            Tracking = false;
            ListLast.Clear();
            ListEntry.Clear();
        }
    }
}
