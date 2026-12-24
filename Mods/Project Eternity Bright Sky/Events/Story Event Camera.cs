using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The camera of a story event: an eye and the point it looks at, which the event places or has moved by themselves (CSceneCmrSeq, the _CMRS_
    /// functions), with the fades and the quakes ordered with them.
    /// </summary>
    public class StoryEventCamera
    {
        public enum Lanes { Move, Orbit, Fade, Quake, Attach }

        private const int LaneCount = 5;

        /// <summary>
        /// A quake pushes the camera one way, lets it back, then pushes it the other way, a tick each.
        /// </summary>
        private const int QuakePeriod = 4;
        private const int QuakeReturn = 2;

        private readonly StoryEventLane[] ArrayLane;

        public Vector3 Position;
        public Vector3 Reference;

        /// <summary>
        /// Where the camera stands without this tick's quake.
        /// </summary>
        private bool IsQuaking;
        private Vector3 StillPosition;
        private Vector3 StillReference;
        private Vector3 QuakeStrength;

        /// <summary>
        /// _CMRS_START_PAS: the paths of the eye and of the point it looks at.
        /// </summary>
        private readonly StoryEventPath PositionPath;
        private readonly StoryEventPath ReferencePath;

        /// <summary>
        /// _CMRS_SYNC_OBJ: the camera keeps looking at an object, turning with it.
        /// </summary>
        private StoryEventObject FollowedObject;
        private Vector3 FollowOffset;

        /// <summary>
        /// Where the eye stands around the point it looks at: its angle, its height and its distance on the ground, held from the followed object or
        /// read from the camera each tick.
        /// </summary>
        private Vector3 OrbitPlace;

        /// <summary>
        /// The dungeon's camera in the hands of the event (mgCCameraFollow): it nears by one part in its speed each tick the place at an angle, a distance
        /// and a height from a point.
        /// </summary>
        private bool IsFollowingPoint;
        public float FollowAngle;
        public Vector3 FollowPoint;
        public Vector3 FollowPointOffset;
        public float FollowHeight;
        public float FollowDistance;
        public float FollowSpeed;

        public StoryEventCamera()
        {
            ArrayLane = new StoryEventLane[LaneCount];
            for (int L = 0; L < LaneCount; ++L)
            {
                ArrayLane[L] = new StoryEventLane();
            }

            PositionPath = new StoryEventPath();
            ReferencePath = new StoryEventPath();
            Position = Vector3.Zero;
            Reference = Vector3.Zero;
            Clear();
        }

        /// <summary>
        /// _CMRS_INIT: no order left; the camera stays where it is.
        /// </summary>
        public void Clear()
        {
            for (int L = 0; L < LaneCount; ++L)
            {
                ArrayLane[L].Clear();
            }

            IsQuaking = false;
            StillPosition = Vector3.Zero;
            StillReference = Vector3.Zero;
            QuakeStrength = Vector3.Zero;
            PositionPath.Clear();
            ReferencePath.Clear();
            FollowedObject = null;
            FollowOffset = Vector3.Zero;
            OrbitPlace = Vector3.Zero;
            IsFollowingPoint = false;
            FollowAngle = 0f;
            FollowPoint = Vector3.Zero;
            FollowPointOffset = new Vector3(0f, GridFloorCamera.FollowOffsetHeight, 0f);
            FollowHeight = 0f;
            FollowDistance = 0f;
            FollowSpeed = 1f;
        }

        /// <summary>
        /// _SET_FCAMERA_FOLLOW_FLAG: the camera follows its point, from the side it stands on.
        /// </summary>
        public void SetFollowingPoint(bool IsFollowing)
        {
            IsFollowingPoint = IsFollowing;
            Vector3 Offset = Position - Reference;
            FollowAngle = (float)Math.Atan2(Offset.X, Offset.Z);
        }

        private void StepFollowedPoint()
        {
            Vector3 NextReference = FollowPoint + FollowPointOffset;
            Vector3 NextPosition = NextReference
                + new Vector3(FollowDistance * (float)Math.Sin(FollowAngle), FollowHeight, FollowDistance * (float)Math.Cos(FollowAngle));
            Position += (NextPosition - Position) / FollowSpeed;
            Reference += (NextReference - Reference) / FollowSpeed;
        }

        public void Add(Lanes Lane, StoryEventNode NewNode)
        {
            ArrayLane[(int)Lane].ListNode.Add(NewNode);
        }

        /// <summary>
        /// CSceneCmrSeq::CheckEnd: the object the camera carries is not waited for.
        /// </summary>
        public bool IsEnd
        {
            get
            {
                for (int L = 0; L < LaneCount; ++L)
                {
                    if (L != (int)Lanes.Attach && ArrayLane[L].ListNode.Count > 0)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// CSceneCmrSeq::Play, once a tick after the objects moved.
        /// </summary>
        public void Step(StoryEventFade Fade)
        {
            if (IsQuaking)
            {
                Position = StillPosition;
                Reference = StillReference;
            }

            if (FollowedObject == null)
            {
                ReadOrbitPlace();
            }

            if (IsFollowingPoint)
            {
                StepFollowedPoint();
            }

            for (int L = 0; L < LaneCount; ++L)
            {
                StoryEventLane ActiveLane = ArrayLane[L];
                while (ActiveLane.ListNode.Count > 0 && StepNode(ActiveLane, ActiveLane.ListNode[0], Fade))
                {
                    ActiveLane.ListNode.RemoveAt(0);
                }
            }

            if (FollowedObject == null)
            {
                return;
            }

            Reference = FollowedObject.GetScenePosition() + FollowOffset;
            SetOrbitPosition(FollowedObject.GetSceneRotation().Y);
        }

        /// <summary>
        /// Where the eye stands around the point it looks at.
        /// </summary>
        private void ReadOrbitPlace()
        {
            Vector3 Offset = Position - Reference;
            OrbitPlace = new Vector3((float)Math.Atan2(Offset.X, Offset.Z), Offset.Y, new Vector2(Offset.X, Offset.Z).Length());
        }

        private void SetOrbitPosition(float ObjectAngle)
        {
            float Angle = OrbitPlace.X + ObjectAngle;
            Position = Reference + new Vector3(OrbitPlace.Z * (float)Math.Sin(Angle), OrbitPlace.Y, OrbitPlace.Z * (float)Math.Cos(Angle));
        }

        private bool StepNode(StoryEventLane ActiveLane, StoryEventNode ActiveNode, StoryEventFade Fade)
        {
            switch (ActiveNode.NodeKind)
            {
                case StoryEventNode.NodeKinds.Delay:
                    return ActiveLane.Wait(ActiveNode.TickCount);

                case StoryEventNode.NodeKinds.SetPosition:
                    Position = ActiveNode.GetVector();
                    if (FollowedObject == null)
                    {
                        ReadOrbitPlace();
                    }

                    return true;

                case StoryEventNode.NodeKinds.SetReference:
                    Reference = GetVector(ActiveNode.Reference);
                    if (FollowedObject == null)
                    {
                        ReadOrbitPlace();
                    }

                    return true;

                case StoryEventNode.NodeKinds.Move:
                    return StepMove(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.MoveReference:
                    return StepMoveReference(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.MoveEased:
                    Vector4 Advance;
                    Vector4 ReferenceAdvance;
                    Vector4 Way = ActiveNode.Value - new Vector4(Position, 0f);
                    Vector4 ReferenceWay = ActiveNode.Reference - new Vector4(Reference, 0f);
                    bool IsMoveDone = ActiveLane.StepEased(ActiveNode, Way, ReferenceWay, out Advance, out ReferenceAdvance);
                    Position += GetVector(Advance);
                    Reference += GetVector(ReferenceAdvance);
                    return IsMoveDone;

                case StoryEventNode.NodeKinds.Slow:
                    return StepSlow(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.ClearPath:
                    PositionPath.Clear();
                    ReferencePath.Clear();
                    return true;

                case StoryEventNode.NodeKinds.SetPathTicks:
                    PositionPath.SetTicks(ActiveNode.TickCount);
                    ReferencePath.SetTicks(ActiveNode.TickCount);
                    return true;

                case StoryEventNode.NodeKinds.AddPathPoint:
                    PositionPath.AddPoint(ActiveNode.GetVector());
                    ReferencePath.AddPoint(GetVector(ActiveNode.Reference));
                    return true;

                case StoryEventNode.NodeKinds.StartPath:
                    return StepPath(ActiveLane);

                case StoryEventNode.NodeKinds.FollowObject:
                    FollowedObject = ActiveNode.Target;
                    FollowOffset = GetVector(ActiveNode.Reference);
                    OrbitPlace = ActiveNode.GetVector();
                    SetOrbitPosition(0f);
                    return true;

                case StoryEventNode.NodeKinds.ReleaseObject:
                    FollowedObject = null;
                    return true;

                case StoryEventNode.NodeKinds.Orbit:
                    return StepOrbit(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.OrbitEased:
                    Vector4 OrbitAdvance;
                    Vector4 UnusedAdvance;
                    bool IsOrbitDone = ActiveLane.StepEased(ActiveNode, GetOrbitWay(ActiveNode), Vector4.Zero, out OrbitAdvance, out UnusedAdvance);
                    OrbitPlace += GetVector(OrbitAdvance);
                    PlaceFreeOrbit();
                    return IsOrbitDone;

                case StoryEventNode.NodeKinds.AttachObject:
                    return StepAttach(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.FadeIn:
                case StoryEventNode.NodeKinds.FadeOut:
                    return StepFade(ActiveLane, ActiveNode, Fade);

                case StoryEventNode.NodeKinds.QuakeReference:
                    return StepQuakeReference(ActiveLane, ActiveNode);

                default:
                    return StepQuake(ActiveLane, ActiveNode);
            }
        }

        /// <summary>
        /// scsStartPas: the eye and the point it looks at walk their paths until both stand at the end.
        /// </summary>
        private bool StepPath(StoryEventLane ActiveLane)
        {
            if (ActiveLane.Tick == 0)
            {
                PositionPath.Start();
                ReferencePath.Start();
                ActiveLane.Tick = 1;
            }

            bool IsPositionOver = PositionPath.StepAhead(out Position);
            bool IsReferenceOver = ReferencePath.StepAhead(out Reference);
            if (IsPositionOver && IsReferenceOver)
            {
                ActiveLane.Tick = 0;
                return true;
            }

            return false;
        }

        /// <summary>
        /// How far an orbit has to go: the short way round, the height and the distance.
        /// </summary>
        private Vector4 GetOrbitWay(StoryEventNode ActiveNode)
        {
            Vector3 Way = ActiveNode.GetVector() - OrbitPlace;
            Way.X = MathHelper.WrapAngle(Way.X);
            return new Vector4(Way, 0f);
        }

        /// <summary>
        /// Without an object to follow, the eye goes at once where its orbit stands.
        /// </summary>
        private void PlaceFreeOrbit()
        {
            OrbitPlace.X = MathHelper.WrapAngle(OrbitPlace.X);
            if (FollowedObject == null)
            {
                SetOrbitPosition(0f);
            }
        }

        /// <summary>
        /// scsMoveAHD: an even turn around the point the camera looks at, that ends exactly on its angle, height and distance.
        /// </summary>
        private bool StepOrbit(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                OrbitPlace = ActiveNode.GetVector();
                PlaceFreeOrbit();
                ActiveLane.Tick = 0;
                return true;
            }

            if (ActiveLane.Tick == 0)
            {
                ActiveLane.Speed = GetOrbitWay(ActiveNode) / ActiveNode.TickCount;
            }
            else
            {
                OrbitPlace += GetVector(ActiveLane.Speed);
                PlaceFreeOrbit();
            }

            ++ActiveLane.Tick;
            return false;
        }

        /// <summary>
        /// scsCharaAttach: an object kept in front of the eye for a time, such as the lines that rush around the picture.
        /// </summary>
        private bool StepAttach(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            bool IsTimed = ActiveNode.TickCount >= 0;
            if (ActiveNode.Target == null || (IsTimed && ActiveLane.Tick >= ActiveNode.TickCount))
            {
                ActiveLane.Tick = 0;
                return true;
            }

            ActiveNode.Target.SetScenePosition(Position + Vector3.Normalize(Reference - Position) * ActiveNode.Rate);
            ++ActiveLane.Tick;
            return false;
        }

        private static Vector3 GetVector(Vector4 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }

        private bool StepMove(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                Position = ActiveNode.GetVector();
                Reference = GetVector(ActiveNode.Reference);
                ActiveLane.Tick = 0;
                return true;
            }

            if (ActiveLane.Tick == 0)
            {
                ActiveLane.Speed = (ActiveNode.Value - new Vector4(Position, 0f)) / ActiveNode.TickCount;
                ActiveLane.SecondSpeed = (ActiveNode.Reference - new Vector4(Reference, 0f)) / ActiveNode.TickCount;
            }
            else
            {
                Position += GetVector(ActiveLane.Speed);
                Reference += GetVector(ActiveLane.SecondSpeed);
            }

            ++ActiveLane.Tick;
            return false;
        }

        /// <summary>
        /// _CMRS_MOVE_REF: the camera stays where it is and turns to another point at an even speed.
        /// </summary>
        private bool StepMoveReference(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                Reference = GetVector(ActiveNode.Reference);
                ActiveLane.Tick = 0;
                return true;
            }

            if (ActiveLane.Tick == 0)
            {
                ActiveLane.SecondSpeed = (ActiveNode.Reference - new Vector4(Reference, 0f)) / ActiveNode.TickCount;
            }
            else
            {
                Reference += GetVector(ActiveLane.SecondSpeed);
            }

            ++ActiveLane.Tick;
            return false;
        }

        /// <summary>
        /// _CMRS_PR_SLOWING: the last move goes on by itself, slower each tick.
        /// </summary>
        private bool StepSlow(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                ActiveLane.Speed = Vector4.Zero;
                ActiveLane.SecondSpeed = Vector4.Zero;
                ActiveLane.Tick = 0;
                return true;
            }

            if (ActiveLane.Tick > 0)
            {
                ActiveLane.Speed *= ActiveNode.Rate;
                ActiveLane.SecondSpeed *= ActiveNode.Rate;
                Position += GetVector(ActiveLane.Speed);
                Reference += GetVector(ActiveLane.SecondSpeed);
            }

            ++ActiveLane.Tick;
            return false;
        }

        /// <summary>
        /// scsFadeIn and scsFadeOut step the scene's fade themselves, on top of the step the game gives it every tick: a fade ordered here takes half
        /// the ticks it asks for.
        /// </summary>
        private static bool StepFade(StoryEventLane ActiveLane, StoryEventNode ActiveNode, StoryEventFade Fade)
        {
            if (ActiveLane.Tick == 0)
            {
                if (ActiveNode.NodeKind == StoryEventNode.NodeKinds.FadeIn)
                {
                    Fade.FadeIn(ActiveNode.TickCount, ActiveNode.GetVector());
                }
                else
                {
                    Fade.FadeOut(ActiveNode.TickCount, ActiveNode.GetVector());
                }

                ActiveLane.Tick = 1;
            }

            Fade.Step();
            if (Fade.IsEnd)
            {
                ActiveLane.Tick = 0;
                return true;
            }

            return false;
        }

        /// <summary>
        /// scsQuake2: only the point the camera looks at shakes, up one tick and down the next, less and less to nothing over the ticks.
        /// </summary>
        private bool StepQuakeReference(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            StillPosition = Position;
            StillReference = Reference;
            float Strength = 1f - ActiveLane.Tick / (float)ActiveNode.TickCount;
            if (ActiveLane.Tick % 2 != 0)
            {
                Strength = -Strength;
            }

            Reference += ActiveNode.GetVector() * Strength;
            IsQuaking = ActiveLane.Tick < ActiveNode.TickCount;
            if (!IsQuaking)
            {
                ActiveLane.Tick = 0;
                return true;
            }

            ++ActiveLane.Tick;
            return false;
        }

        /// <summary>
        /// scsQuake: a shake that weakens to nothing over its ticks, or that lasts until the camera is cleared.
        /// </summary>
        private bool StepQuake(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            bool IsEndless = ActiveNode.TickCount < 0;
            if (!IsEndless && ActiveLane.Tick >= ActiveNode.TickCount)
            {
                ActiveLane.Tick = 0;
                IsQuaking = false;
                return true;
            }

            if (ActiveLane.Tick == 0)
            {
                IsQuaking = true;
                QuakeStrength = ActiveNode.GetVector();
            }

            StillPosition = Position;
            StillReference = Reference;
            int QuakePhase = ActiveLane.Tick % QuakePeriod;
            if (QuakePhase == 0)
            {
                Position += QuakeStrength;
                Reference += QuakeStrength;
            }
            else if (QuakePhase == QuakeReturn)
            {
                Position -= QuakeStrength;
                Reference -= QuakeStrength;
                if (!IsEndless)
                {
                    QuakeStrength = ActiveNode.GetVector() * (1f - ActiveLane.Tick / (float)ActiveNode.TickCount);
                }
            }

            ++ActiveLane.Tick;
            return false;
        }
    }
}
