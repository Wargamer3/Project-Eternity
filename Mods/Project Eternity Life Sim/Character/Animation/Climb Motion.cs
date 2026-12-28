using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics.Importing;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body of a character that climbs (ClimbMoves): its clips, with its hands on the edges it holds and its feet on the wall as it is drawn. Its clips are in
    // Tools/Blender/create_climbing_clips.py.
    public sealed class ClimbMotion
    {
        // From the wall to the ankle of a foot whose toes are on it.
        private const float AnkleOut = .205f;
        // From an edge to the ankle of a foot that stands on it.
        private const float EdgeAnkleOut = .19f;
        private const float EdgeAnkleHeight = .05f;
        // A foot farther than this from the wall hangs in the air.
        private const float FootReach = .3f;
        private const float FootSlip = .16f;
        private const float FootRate = 9f;
        private const float LeastFootShare = .02f;
        // How far a hand and a foot get from the wall between two places.
        private const float HandArc = .05f;
        private const float CornerArc = .17f;
        private const float FootArc = .06f;
        // The arms are never stretched farther than this, and the body moves no farther than that to keep them so.
        private const float LongestArm = .985f;
        private const float LongestShift = .22f;
        private const int ShiftSteps = 5;
        // Which way the elbow of an arm that holds the wall is, for each meter down.
        private const float ElbowAside = .55f;
        private const float ElbowBack = .3f;
        private const float ElbowRate = 12f;
        private const float HandVolume = .4f;
        private const float FootVolume = .3f;
        private const float LeaveEaseSeconds = .22f;

        private readonly PlayerCharacter Character;
        private readonly ClimbFoothold LeftFoothold;
        private readonly ClimbFoothold RightFoothold;
        // Which way each elbow is from its shoulder, in the coordinates of the model. Zero before the first pose on a wall.
        private System.Numerics.Vector3 LeftElbowBend;
        private System.Numerics.Vector3 RightElbowBend;
        // How much each foot is on the wall, from 0 to 1.
        private float LeftFootShare;
        private float RightFootShare;
        private LifeSimModel ReadBody;
        private bool HasReadClips;
        // How high above its feet it holds an edge it hangs from, and the edges it is spread between, in meters of the body its clips are authored on.
        public float HangingReach { get; private set; }
        public float SpreadReach { get; private set; }
        // How much higher it hangs with its fingers over an edge than with only their tips on it: its hands are closer to it.
        public float OverRise { get; private set; }
        // Null when the body isn't on a wall.
        private string ShownClip;
        private MapInfo Frame;
        // The last pose whose sounds were made.
        private ClimbStep SoundedStep;
        private float SoundedSeconds;

        public ClimbMotion(PlayerCharacter Character)
        {
            this.Character = Character;
            LeftFoothold = new ClimbFoothold();
            RightFoothold = new ClimbFoothold();
        }

        public bool OwnsPose()
        {
            return ShownClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == ShownClip;
        }

        // Starts reading the clips in the background.
        public void PrepareClips()
        {
            LifeSimModel Body = Character.Animation.BodyModel;
            if (Body == ReadBody)
            {
                return;
            }

            ReadBody = Body;
            HasReadClips = false;
            foreach (string ClipName in ClimbClips.GetNames())
            {
                string Clip = CharacterAnimation.FindClip(Body, ClipName);
                if (Clip != null)
                {
                    Body.PrepareAnimation(Clip);
                }
            }
        }

        // The body has every clip of a climb, and they have been read.
        public bool CanClimb()
        {
            LifeSimModel Body = Character.Animation.BodyModel;
            if (Body == null || Body != ReadBody)
            {
                return false;
            }

            if (HasReadClips)
            {
                return true;
            }

            foreach (string ClipName in ClimbClips.GetNames())
            {
                string Clip = CharacterAnimation.FindClip(Body, ClipName);
                if (Clip == null || !Body.HasReadAnimation(Clip))
                {
                    return false;
                }
            }

            HasReadClips = true;
            HangingReach = MeasureReach(ClimbClips.HangIdleName);
            SpreadReach = MeasureReach(ClimbClips.HoldIdleName);
            ClimbHand Hand = new ClimbHand(Body.Armature.LogicalNodes, true);
            if (Hand.HasFingers())
            {
                OverRise = ClimbGrasp.TipsDrop - Hand.GetPalmLength() / ClipWay.BodyUnitsPerMeter;
            }

            return true;
        }

        // How high above its feet the body holds an edge, in meters of the body its clips are authored on: the arms of another one are longer or shorter.
        private float MeasureReach(string ClipName)
        {
            LifeSimModel Body = Character.Animation.BodyModel;
            ArmatureInstance Armature = Body.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            List<System.Numerics.Matrix4x4> ListPose = new List<System.Numerics.Matrix4x4>();
            foreach (NodeInstance PosedNode in ListNodes)
            {
                ListPose.Add(PosedNode.LocalMatrix);
            }

            Armature.SampleMotionFrame(new List<string>(Body.AnimationNames).IndexOf(CharacterAnimation.FindClip(Body, ClipName)), 0f, false);
            float LeftHeight = ListNodes[SeatMotion.Find(ListNodes, "LeftHand")].ModelMatrix.Translation.Y;
            float RightHeight = ListNodes[SeatMotion.Find(ListNodes, "RightHand")].ModelMatrix.Translation.Y;
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, ListPose[N]);
            }

            return (LeftHeight + RightHeight) * .5f / ClipWay.BodyUnitsPerMeter + ClimbGrasp.TipsDrop;
        }

        // True while this motion picks the clip of the body.
        public bool PlayClip()
        {
            ClimbMoves Moves = Character.Movement.GroundMoves.Climb;
            if (!Moves.IsOnWall())
            {
                if (ShownClip != null)
                {
                    ShownClip = null;
                    LeftFoothold.Release();
                    RightFoothold.Release();
                    LeftElbowBend = System.Numerics.Vector3.Zero;
                    RightElbowBend = System.Numerics.Vector3.Zero;
                    LeftFootShare = 0f;
                    RightFootShare = 0f;
                    Character.Animation.StartCombatTransition(LeaveEaseSeconds);
                }

                return false;
            }

            ShownClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, GetClipName(Moves));
            Character.Animation.HoldFightClip(ShownClip);
            return true;
        }

        // After the body advanced its clip: it is where its climb is.
        public void PoseClip()
        {
            if (!OwnsPose())
            {
                return;
            }

            ClimbMoves Moves = Character.Movement.GroundMoves.Climb;
            double ClipSeconds = Moves.GetClipSeconds();
            if (Moves.GetStep() == null)
            {
                ClipSeconds %= Character.Animation.BodyModel.AnimationDuration(ShownClip);
            }

            Character.Animation.BodyModel.SetAnimationSeconds(ClipSeconds);
        }

        // Last, over the pose the body takes: its hands on what they hold and its feet on the wall.
        public void PoseLimbs(float Seconds)
        {
            ClimbMoves Moves = Character.Movement.GroundMoves.Climb;
            if (!OwnsPose() || !Moves.IsOnWall())
            {
                return;
            }

            FollowFrame();
            ArmatureInstance Armature = Character.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Matrix World = Character.Rendering.GetBodyWorld(Vector3.Zero);
            Matrix ToModel = Matrix.Invert(World);
            ClimbLimb LeftArm = new ClimbLimb(ListNodes, true, "Arm", "ForeArm", "Hand");
            ClimbLimb RightArm = new ClimbLimb(ListNodes, false, "Arm", "ForeArm", "Hand");
            ClimbLimb LeftLeg = new ClimbLimb(ListNodes, true, "UpLeg", "Leg", "Foot");
            ClimbLimb RightLeg = new ClimbLimb(ListNodes, false, "UpLeg", "Leg", "Foot");
            if (!LeftArm.HasJoints() || !RightArm.HasJoints() || !LeftLeg.HasJoints() || !RightLeg.HasJoints())
            {
                return;
            }

            ClimbHand LeftFingers = new ClimbHand(ListNodes, true);
            ClimbHand RightFingers = new ClimbHand(ListNodes, false);
            ClimbGrasp LeftGrasp = GetGrasp(Moves, true, GetEndPlace(LeftArm, World), LeftFingers);
            ClimbGrasp RightGrasp = GetGrasp(Moves, false, GetEndPlace(RightArm, World), RightFingers);
            Vector3 LeftHand = LeftGrasp.Wrist;
            Vector3 RightHand = RightGrasp.Wrist;
            System.Numerics.Vector3 LeftHandTarget = ToModelPoint(LeftHand, ToModel);
            System.Numerics.Vector3 RightHandTarget = ToModelPoint(RightHand, ToModel);
            BringShouldersCloser(Armature, ListNodes, LeftArm, LeftHandTarget, RightArm, RightHandTarget);
            // The legs go where its hips do.
            Vector3 LeftFoot = GetFootPlace(Moves, true, GetEndPlace(LeftLeg, World), Seconds);
            Vector3 RightFoot = GetFootPlace(Moves, false, GetEndPlace(RightLeg, World), Seconds);
            ClimbStep Step = Moves.GetStep();
            if (Step != null && Step.End != null)
            {
                SoundLanding(Step, Step.Clip.LeftHand, LeftHand, HandVolume);
                SoundLanding(Step, Step.Clip.RightHand, RightHand, HandVolume);
                SoundLanding(Step, Step.Clip.LeftFoot, LeftFoot, FootVolume * LeftFootShare);
                SoundLanding(Step, Step.Clip.RightFoot, RightFoot, FootVolume * RightFootShare);
            }

            SoundedStep = Step;
            SoundedSeconds = Moves.GetClipSeconds();
            LeftElbowBend = EaseElbow(LeftElbowBend, GetElbowBend(Moves, LeftArm), Seconds);
            RightElbowBend = EaseElbow(RightElbowBend, GetElbowBend(Moves, RightArm), Seconds);
            PlaceArm(Armature, LeftArm, LeftFingers, LeftGrasp, LeftHandTarget, LeftElbowBend, ToModel);
            PlaceArm(Armature, RightArm, RightFingers, RightGrasp, RightHandTarget, RightElbowBend, ToModel);
            LeftLeg.Place(Armature, ToModelPoint(LeftFoot, ToModel), System.Numerics.Vector3.Zero);
            RightLeg.Place(Armature, ToModelPoint(RightFoot, ToModel), System.Numerics.Vector3.Zero);
        }

        // The elbow of an arm that is nearly straight doesn't go to its other side at once.
        private static System.Numerics.Vector3 EaseElbow(System.Numerics.Vector3 ShownBend, System.Numerics.Vector3 WantedBend, float Seconds)
        {
            if (ShownBend == System.Numerics.Vector3.Zero)
            {
                return WantedBend;
            }

            System.Numerics.Vector3 Bend = System.Numerics.Vector3.Lerp(ShownBend, WantedBend, 1f - MathF.Exp(-ElbowRate * Seconds));
            if (Bend.LengthSquared() < .01f)
            {
                return WantedBend;
            }

            return System.Numerics.Vector3.Normalize(Bend);
        }

        // The hand gets there turned to what it holds, with its fingers on it.
        private void PlaceArm(ArmatureInstance Armature, ClimbLimb Arm, ClimbHand Hand, ClimbGrasp Grasp, System.Numerics.Vector3 Target, System.Numerics.Vector3 Bend, Matrix ToModel)
        {
            if (Grasp.Share <= 0f || !Hand.HasFingers())
            {
                Arm.Place(Armature, Target, Bend);
                return;
            }

            Arm.Place(Armature, Target, Hand.GetRotation(ToModelWay(Grasp.Forward, ToModel), ToModelWay(Grasp.Palm, ToModel), Grasp.Share), Bend);
            Hand.BendFingers(Armature, Grasp.FingerBend, Grasp.Share);
        }

        // The hand or the foot got to the wall since the last pose.
        private void SoundLanding(ClimbStep Step, LimbSwing Swing, Vector3 Place, float Volume)
        {
            float PreviousSeconds = 0f;
            if (SoundedStep == Step)
            {
                PreviousSeconds = SoundedSeconds;
            }

            if (Swing != null && Volume > FootVolume * .5f && PreviousSeconds < Swing.LandSeconds && Character.Movement.GroundMoves.Climb.GetClipSeconds() >= Swing.LandSeconds)
            {
                Vector3 WorldPlace = ChunkOrigin.ModelWorld(Place, ChunkOrigin.Near(CombatFrame.FrameOf(Character)));
                Footfalls.AddOnWall(Character, WorldAnchor.Absolute(WorldPlace), Volume);
            }
        }

        // The elbow of an arm the body hangs from is under it and a little aside. One that doesn't hold the wall is where the clip has it.
        private static System.Numerics.Vector3 GetElbowBend(ClimbMoves Moves, ClimbLimb Arm)
        {
            System.Numerics.Vector3 HeldBend = new System.Numerics.Vector3(-ElbowAside, -1f, -ElbowBack);
            if (Arm.IsLeft)
            {
                HeldBend.X = ElbowAside;
            }

            HeldBend = System.Numerics.Vector3.Normalize(HeldBend);
            ClimbStep Step = Moves.GetStep();
            if (Step == null || (Step.Start != null && Step.End != null))
            {
                return HeldBend;
            }

            LimbSwing Swing = Step.Clip.RightHand;
            if (Arm.IsLeft)
            {
                Swing = Step.Clip.LeftHand;
            }

            float Share = Swing.GetShare(Moves.GetClipSeconds());
            if (Step.End == null)
            {
                Share = 1f - Share;
            }

            // One that pushes on the top of the edge is where the clip has it too.
            Share *= 1f - Step.Clip.GetTopShare(Arm.IsLeft, Moves.GetClipSeconds());
            return System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Lerp(Arm.GetBend(), HeldBend, Share));
        }

        private static string GetClipName(ClimbMoves Moves)
        {
            if (Moves.GetStep() != null)
            {
                return Moves.GetStep().Clip.Name;
            }

            if (!Moves.GetHold().HasFootholds)
            {
                return ClimbClips.FreeIdleName;
            }

            if (Moves.GetHold().IsHanging(Moves.GetMeter()))
            {
                return ClimbClips.HangIdleName;
            }

            return ClimbClips.HoldIdleName;
        }

        // On the map. ClipPlace: where the clip has the wrist.
        private ClimbGrasp GetGrasp(ClimbMoves Moves, bool IsLeft, Vector3 ClipPlace, ClimbHand Hand)
        {
            ClimbStep Step = Moves.GetStep();
            if (Step == null)
            {
                return GetHeldGrasp(Moves.GetHold(), IsLeft, 0f, Hand);
            }

            LimbSwing Swing = Step.Clip.RightHand;
            if (IsLeft)
            {
                Swing = Step.Clip.LeftHand;
            }

            float Share = Swing.GetShare(Moves.GetClipSeconds());
            float EntryShare = Step.GetEntryShare(Moves.GetClipSeconds());
            float TopShare = Step.Clip.GetTopShare(IsLeft, Moves.GetClipSeconds());
            if (Step.End == null)
            {
                ClimbGrasp LeftGrasp = GetHeldGrasp(Step.Start, IsLeft, TopShare, Hand);
                float HeldShare = EntryShare * (1f - Share);
                return LeftGrasp.MoveTo(Vector3.Lerp(ClipPlace, LeftGrasp.Wrist, HeldShare), HeldShare);
            }

            ClimbGrasp NextGrasp = GetHeldGrasp(Step.End, IsLeft, TopShare, Hand);
            if (Step.Start == null)
            {
                return NextGrasp.MoveTo(Vector3.Lerp(ClipPlace, NextGrasp.Wrist, Share), Share);
            }

            // Open halfway from one to the other.
            ClimbGrasp StartGrasp = GetHeldGrasp(Step.Start, IsLeft, 0f, Hand);
            Vector3 Arc = GetArc(Step, HandArc) * (Moves.GetMeter() * 4f * Share * (1f - Share));
            Vector3 Wrist = Vector3.Lerp(StartGrasp.Wrist, NextGrasp.Wrist, Share) + Arc;
            if (Share < .5f)
            {
                return StartGrasp.MoveTo(Wrist, 1f - 2f * Share);
            }

            return NextGrasp.MoveTo(Wrist, 2f * Share - 1f);
        }

        // Out of the wall between two places, and around the corner between two walls.
        private static Vector3 GetArc(ClimbStep Step, float StraightArc)
        {
            Vector3 StartNormal = Step.Start.Relief.Normal;
            Vector3 EndNormal = Step.End.Relief.Normal;
            if (Vector3.Dot(StartNormal, EndNormal) > .7f)
            {
                return StartNormal * StraightArc;
            }

            return (StartNormal + EndNormal) * CornerArc;
        }

        private ClimbGrasp GetHeldGrasp(ClimbHold Hold, bool IsLeft, float TopShare, ClimbHand Hand)
        {
            float PalmUnits = 0f;
            if (Hand.HasFingers())
            {
                PalmUnits = Hand.GetPalmLength() * Character.Animation.BodyScale;
            }

            WallGrip Grip = Hold.RightGrip;
            if (IsLeft)
            {
                Grip = Hold.LeftGrip;
            }

            return ClimbGrasp.Hold(Grip, Hold.Relief.Normal, TopShare, ClipWay.BodyUnitsPerMeter * Character.Animation.BodyScale, PalmUnits);
        }

        // On the map. ClipPlace: where the clip has the ankle.
        private Vector3 GetFootPlace(ClimbMoves Moves, bool IsLeft, Vector3 ClipPlace, float Seconds)
        {
            float Meter = Moves.GetMeter();
            ClimbStep Step = Moves.GetStep();
            ClimbHold SeenHold = Moves.GetHold();
            LimbSwing Swing = null;
            float Share = 1f;
            if (Step != null)
            {
                Swing = Step.Clip.RightFoot;
                if (IsLeft)
                {
                    Swing = Step.Clip.LeftFoot;
                }

                if (Swing != null)
                {
                    Share = Swing.GetShare(Moves.GetClipSeconds());
                }

                SeenHold = Step.Start;
                if (Step.End != null && (Share > .5f || Step.Start == null))
                {
                    SeenHold = Step.End;
                }
            }

            WallRelief Relief = SeenHold.Relief;
            float ClipOut = Vector3.Dot(ClipPlace - Relief.Place, Relief.Normal);
            float WallOut = Relief.GetDepth(ClipPlace) + AnkleOut * Meter;
            bool IsOnWall = !float.IsNegativeInfinity(WallOut) && Math.Abs(WallOut - ClipOut) <= FootReach * Meter;
            // Nothing is under what it holds: its legs hang, or go over it, without a stop on its side. One whose hands push on the top of the edge goes over it.
            bool PassesEdge = Step != null && Step.Clip.GetTopShare(IsLeft, Moves.GetClipSeconds()) > .5f;
            if (!SeenHold.HasFootholds || PassesEdge)
            {
                IsOnWall = false;
            }

            float FootShare = GetNextFootShare(IsLeft, IsOnWall, Seconds);
            ClimbFoothold Foothold = RightFoothold;
            if (IsLeft)
            {
                Foothold = LeftFoothold;
            }

            Vector3 WantedPlace = ClipPlace;
            if (IsOnWall)
            {
                float WallWay = WallOut - ClipOut;
                if (Step != null && Swing == null)
                {
                    WallWay = Foothold.PassOver(WallWay, Seconds);
                }

                WantedPlace += Relief.Normal * (WallWay * FootShare);
            }

            Vector3 Place;
            if (Step == null && IsOnWall)
            {
                Place = Foothold.Hold(WantedPlace, FootSlip * Meter);
            }
            else if (Step == null && FootShare > LeastFootShare)
            {
                // It leaves the wall from where it was on it.
                Place = Foothold.Hold(WantedPlace, float.MaxValue);
            }
            else if (Swing == null)
            {
                Foothold.Release();
                Place = WantedPlace;
            }
            else
            {
                Vector3 Arc = Relief.Normal * (FootArc * Meter);
                Place = Foothold.Move(Step, WantedPlace, Share, Arc);
            }

            Place = Vector3.Lerp(ClipPlace, Place, FootShare);
            if (Step != null && Step.Clip.StepOnEdge != null && !IsLeft)
            {
                return StandOnEdge(Step, Moves.GetClipSeconds(), Place, Meter);
            }

            return Place;
        }

        // The foot that carries the body of a big step up is on the edge its hands leave.
        private static Vector3 StandOnEdge(ClimbStep Step, float ClipSeconds, Vector3 FootPlace, float Meter)
        {
            Vector3 Normal = Step.Start.Relief.Normal;
            Vector3 Edge = Step.Start.GetMiddle();
            Vector3 EdgePlace = FootPlace;
            EdgePlace.Z = Edge.Z + EdgeAnkleHeight * Meter;
            EdgePlace += Normal * (Vector3.Dot(Edge - FootPlace, Normal) + EdgeAnkleOut * Meter);
            float Share = Step.Clip.StepOnEdge.GetShare(ClipSeconds) * (1f - Step.Clip.StepOffEdge.GetShare(ClipSeconds));
            return Vector3.Lerp(FootPlace, EdgePlace, Share);
        }

        private float GetNextFootShare(bool IsLeft, bool IsOnWall, float Seconds)
        {
            float WantedShare = 0f;
            if (IsOnWall)
            {
                WantedShare = 1f;
            }

            float Change = 1f - MathF.Exp(-FootRate * Seconds);
            if (IsLeft)
            {
                LeftFootShare += (WantedShare - LeftFootShare) * Change;
                return LeftFootShare;
            }

            RightFootShare += (WantedShare - RightFootShare) * Change;
            return RightFootShare;
        }

        // A body with shorter arms, or a wall that goes back, brings the whole body closer to what its hands hold.
        private void BringShouldersCloser(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, ClimbLimb LeftArm, System.Numerics.Vector3 LeftTarget, ClimbLimb RightArm,
            System.Numerics.Vector3 RightTarget)
        {
            int Hips = SeatMotion.Find(ListNodes, "Hips");
            if (Hips < 0)
            {
                return;
            }

            float WayLeft = LongestShift * ClipWay.BodyUnitsPerMeter;
            bool[] ArrayPosed = new bool[ListNodes.Count];
            for (int S = 0; S < ShiftSteps; S++)
            {
                System.Numerics.Vector3 Shift = (LeftArm.GetShift(LeftTarget, LongestArm) + RightArm.GetShift(RightTarget, LongestArm)) * .5f;
                float Way = Shift.Length();
                if (Way < .01f || WayLeft <= 0f)
                {
                    return;
                }

                Shift *= Math.Min(1f, WayLeft / Way);
                WayLeft -= Way;
                System.Numerics.Matrix4x4 Pelvis = ListNodes[Hips].ModelMatrix;
                Pelvis.Translation += Shift;
                Armature.SetModelMatrix(ListNodes[Hips].Name, Pelvis);
                Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
                ArrayPosed[Hips] = true;
                FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            }
        }

        private void FollowFrame()
        {
            MapInfo NewFrame = CombatFrame.FrameOf(Character);
            if (NewFrame != Frame && Frame != null)
            {
                Vector3 Offset = ChunkOrigin.Rebase(Vector3.Zero, Frame, NewFrame);
                LeftFoothold.Rebase(Offset);
                RightFoothold.Rebase(Offset);
            }

            Frame = NewFrame;
        }

        // Where the end of the limb is drawn, on the map.
        private Vector3 GetEndPlace(ClimbLimb Limb, Matrix World)
        {
            System.Numerics.Vector3 End = Limb.GetEnd();
            Vector3 Offset = Vector3.Transform(new Vector3(End.X, End.Y, End.Z), World) - ChunkOrigin.ModelWorld(Character.Position, Vector3.Zero);
            return Character.Position + new Vector3(Offset.X, Offset.Z, Offset.Y);
        }

        private System.Numerics.Vector3 ToModelWay(Vector3 Way, Matrix ToModel)
        {
            return System.Numerics.Vector3.Normalize(ToModelPoint(Character.Position + Way, ToModel) - ToModelPoint(Character.Position, ToModel));
        }

        private System.Numerics.Vector3 ToModelPoint(Vector3 Place, Matrix ToModel)
        {
            Vector3 Point = Vector3.Transform(ChunkOrigin.ModelWorld(Place, Vector3.Zero), ToModel);
            return new System.Numerics.Vector3(Point.X, Point.Y, Point.Z);
        }
    }
}
