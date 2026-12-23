using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a story event has one object do by itself (CSceneObjSeq, the _OBJS_ functions): moves, turns, motions, texture animations, colours,
    /// sizes and sounds, each kind followed in its own lane.
    /// </summary>
    public class StoryEventSequence
    {
        public enum Lanes { Position, Rotation, Motion, TextureAnimation, Color, Scale, Sound }

        /// <summary>
        /// The Rotate that never ends, turning by its value each tick.
        /// </summary>
        public const int EndlessTicks = -1;

        private const int LaneCount = 7;

        /// <summary>
        /// GetColPoly around a grounded move: how far above and under it the ground is looked for.
        /// </summary>
        private const float GroundReach = 10f;

        private readonly StoryEventLane[] ArrayLane;
        private readonly StoryEventPath Path;

        /// <summary>
        /// The object followed (_OBJS_SYNC_OBJ), null when none.
        /// </summary>
        public StoryEventObject Target;

        private Vector3 Position;
        private Vector3 Rotation;
        private Vector3 JumpStart;

        public StoryEventSequence()
        {
            ArrayLane = new StoryEventLane[LaneCount];
            for (int L = 0; L < LaneCount; ++L)
            {
                ArrayLane[L] = new StoryEventLane();
            }

            Path = new StoryEventPath();
            Clear();
        }

        public void Clear()
        {
            Target = null;
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            JumpStart = Vector3.Zero;
            Path.Clear();
            for (int L = 0; L < LaneCount; ++L)
            {
                ArrayLane[L].Clear();
            }
        }

        public void Add(Lanes Lane, StoryEventNode NewNode)
        {
            ArrayLane[(int)Lane].ListNode.Add(NewNode);
        }

        public bool IsEnd
        {
            get
            {
                for (int L = 0; L < LaneCount; ++L)
                {
                    if (ArrayLane[L].ListNode.Count > 0)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// CSceneObjSeq::Play, once a tick: each lane follows its orders until one of them takes time.
        /// </summary>
        public void Step(GridFloor Floor, ActionSounds Sounds)
        {
            if (Target == null)
            {
                return;
            }

            Position = Target.GetScenePosition();
            Rotation = Target.GetSceneRotation();
            for (int L = 0; L < LaneCount; ++L)
            {
                StoryEventLane ActiveLane = ArrayLane[L];
                while (ActiveLane.ListNode.Count > 0 && StepNode(ActiveLane, ActiveLane.ListNode[0], Floor, Sounds))
                {
                    ActiveLane.ListNode.RemoveAt(0);
                }
            }

            Rotation.Y = MathHelper.WrapAngle(Rotation.Y);
            Target.SetScenePosition(Position);
            Target.SetSceneRotation(Rotation);
        }

        /// <summary>
        /// One tick of an order. True once it is done, so the next one starts on the same tick.
        /// </summary>
        private bool StepNode(StoryEventLane ActiveLane, StoryEventNode ActiveNode, GridFloor Floor, ActionSounds Sounds)
        {
            switch (ActiveNode.NodeKind)
            {
                case StoryEventNode.NodeKinds.Delay:
                    return ActiveLane.Wait(ActiveNode.TickCount);

                case StoryEventNode.NodeKinds.SetPosition:
                    Position = ActiveNode.GetVector();
                    return true;

                case StoryEventNode.NodeKinds.SetFramePosition:
                    return StepFramePosition(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.Move:
                    return StepMove(ActiveLane, ActiveNode, Floor);

                case StoryEventNode.NodeKinds.MoveEased:
                    return StepMoveEased(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.AddPosition:
                    return StepAddPosition(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.RotateEased:
                    return StepRotateEased(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.ClearPath:
                    Path.Clear();
                    return true;

                case StoryEventNode.NodeKinds.SetPathTicks:
                    Path.SetTicks(ActiveNode.TickCount);
                    return true;

                case StoryEventNode.NodeKinds.AddPathPoint:
                    Path.AddPoint(ActiveNode.GetVector());
                    return true;

                case StoryEventNode.NodeKinds.StartPath:
                    return StepPath(ActiveLane);

                case StoryEventNode.NodeKinds.Jump:
                    return StepJump(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.SetRotation:
                    Rotation = ActiveNode.GetVector();
                    return true;

                case StoryEventNode.NodeKinds.Rotate:
                    return StepRotate(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.TurnToward:
                    return StepTurnToward(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.SetMotion:
                    return StepSetMotion(ActiveLane, ActiveNode);

                case StoryEventNode.NodeKinds.NextMotion:
                    return StepNextMotion(ActiveNode);

                case StoryEventNode.NodeKinds.WaitMotion:
                    return Target.CheckMotionEnd();

                case StoryEventNode.NodeKinds.ResetMotion:
                    Target.ResetMotion();
                    return true;

                case StoryEventNode.NodeKinds.DriveMotion:
                    Target.DriveMotion();
                    return true;

                case StoryEventNode.NodeKinds.SetMotionBlend:
                    Target.SetMotionBlend(ActiveNode.Rate);
                    return true;

                case StoryEventNode.NodeKinds.SetMotionTime:
                    Target.SetMotionTime(ActiveNode.Rate);
                    return true;

                case StoryEventNode.NodeKinds.SetMotionStep:
                    Target.SetMotionStep(ActiveNode.Rate);
                    return true;

                case StoryEventNode.NodeKinds.PlaySound:
                    if (ActiveNode.Name != string.Empty)
                    {
                        Sounds.Play(ActiveNode.Name, ActiveNode.TickCount);
                    }

                    return true;

                case StoryEventNode.NodeKinds.SetTextureAnimation:
                    SetTextureAnimation(Target, ActiveNode.Name, ActiveNode.TickCount != 0);
                    return true;

                case StoryEventNode.NodeKinds.SetColor:
                    Vector4 NewColor = Target.Color;
                    bool IsColorDone = StepValue(ActiveLane, ActiveNode, ref NewColor);
                    Target.Color = NewColor;
                    return IsColorDone;

                default:
                    Vector4 NewScale = new Vector4(Target.GetScale(), 0f);
                    bool IsScaleDone = StepValue(ActiveLane, ActiveNode, ref NewScale);
                    Target.SetScale(new Vector3(NewScale.X, NewScale.Y, NewScale.Z));
                    return IsScaleDone;
            }
        }

        /// <summary>
        /// CEohMother::SetTexAnim: without a name, off stops them all.
        /// </summary>
        public static void SetTextureAnimation(StoryEventObject Target, string GroupName, bool IsPlaying)
        {
            if (GroupName == string.Empty)
            {
                if (!IsPlaying)
                {
                    Target.StopTextureAnimations();
                }

                return;
            }

            Target.SetTextureAnimation(GroupName, IsPlaying);
        }

        /// <summary>
        /// scsSetEohFramePos: the object stays by a frame of another one, for ever with fewer than no tick.
        /// </summary>
        private bool StepFramePosition(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveNode.Target == null)
            {
                return true;
            }

            Position = Target.Origin.GetScenePosition(ActiveNode.Target.GetNodeWorld(ActiveNode.Name).Translation) + ActiveNode.GetVector();
            if (ActiveNode.TickCount < 0)
            {
                return false;
            }

            return ActiveLane.Wait(ActiveNode.TickCount);
        }

        /// <summary>
        /// scsMove: an even move that lands exactly on the point. Its first tick only works out the speed.
        /// </summary>
        private bool StepMove(StoryEventLane ActiveLane, StoryEventNode ActiveNode, GridFloor Floor)
        {
            bool IsGrounded = ActiveNode.Mode == StoryEventNode.GroundedMove;
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                Vector3 Destination = ActiveNode.GetVector();
                if (IsGrounded)
                {
                    Destination.Y = Position.Y;
                    Position = GetGrounded(Destination, Floor);
                }
                else
                {
                    Position = Destination;
                }

                ActiveLane.Tick = 0;
                return true;
            }

            if (ActiveLane.Tick == 0)
            {
                ActiveLane.Speed = new Vector4((ActiveNode.GetVector() - Position) / ActiveNode.TickCount, 0f);
            }
            else
            {
                Position += GetVector(ActiveLane.Speed);
                if (IsGrounded)
                {
                    Position = GetGrounded(Position, Floor);
                }
            }

            ++ActiveLane.Tick;
            return false;
        }

        private static Vector3 GetVector(Vector4 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }

        private Vector3 GetGrounded(Vector3 ScenePoint, GridFloor Floor)
        {
            Vector3 Point = Target.Origin.GetWorldPosition(ScenePoint);
            Vector3 Ground;
            CollisionTriangle GroundTriangle;
            Vector3 Top = Point + new Vector3(0f, GroundReach, 0f);
            Vector3 Bottom = Point - new Vector3(0f, GroundReach, 0f);
            if (Floor.Collision.GetSegmentHit(Top, Bottom, DungeonCollision.PlayerMode, out Ground, out GroundTriangle))
            {
                return Target.Origin.GetScenePosition(Ground);
            }

            return ScenePoint;
        }

        private bool StepMoveEased(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            Vector4 Advance;
            Vector4 SecondAdvance;
            Vector4 Way = new Vector4(ActiveNode.GetVector() - Position, 0f);
            bool IsDone = ActiveLane.StepEased(ActiveNode, Way, Vector4.Zero, out Advance, out SecondAdvance);
            Position += GetVector(Advance);
            return IsDone;
        }

        /// <summary>
        /// scsAddPos: the object goes on by the same step each tick.
        /// </summary>
        private bool StepAddPosition(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                ActiveLane.Tick = 0;
                return true;
            }

            Position += ActiveNode.GetVector();
            ++ActiveLane.Tick;
            return false;
        }

        /// <summary>
        /// scsRotation2: turns to the angles as they are given, sped up and slowed down over a part of the turn.
        /// </summary>
        private bool StepRotateEased(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            Vector4 Advance;
            Vector4 SecondAdvance;
            Vector4 Way = new Vector4(ActiveNode.GetVector() - Rotation, 0f);
            bool IsDone = ActiveLane.StepEased(ActiveNode, Way, Vector4.Zero, out Advance, out SecondAdvance);
            Rotation += GetVector(Advance);
            Rotation.Y = MathHelper.WrapAngle(Rotation.Y);
            return IsDone;
        }

        private bool StepPath(StoryEventLane ActiveLane)
        {
            if (ActiveLane.Tick == 0)
            {
                Path.Start();
                ActiveLane.Tick = 1;
            }

            Path.Step(ref Position, ref Rotation.Y);
            if (Path.IsEnd)
            {
                ActiveLane.Tick = 0;
                return true;
            }

            return false;
        }

        /// <summary>
        /// scsJump (CalcPosParabolicJump): a leap under the given gravity that falls on the point after the given ticks.
        /// </summary>
        private bool StepJump(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveLane.Tick == 0)
            {
                JumpStart = Position;
            }

            Vector3 End = ActiveNode.GetVector();
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                Position = End;
                ActiveLane.Tick = 0;
                return true;
            }

            ++ActiveLane.Tick;
            float FlightTicks = ActiveNode.TickCount + 1f;
            float FallSpeed = (2f * (End.Y - JumpStart.Y) - FlightTicks * ActiveNode.Rate * FlightTicks) / (2f * FlightTicks);
            float Height = JumpStart.Y;
            for (int T = 0; T < ActiveLane.Tick; ++T)
            {
                FallSpeed += ActiveNode.Rate;
                Height += FallSpeed;
            }

            Position = Vector3.Lerp(JumpStart, End, ActiveLane.Tick / (float)ActiveNode.TickCount);
            Position.Y = Height;
            return false;
        }

        private static Vector3 WrapAngles(Vector3 Angles)
        {
            return new Vector3(MathHelper.WrapAngle(Angles.X), MathHelper.WrapAngle(Angles.Y), MathHelper.WrapAngle(Angles.Z));
        }

        /// <summary>
        /// scsRotation: turns the short way to the angles, or by them each tick for ever.
        /// </summary>
        private bool StepRotate(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveNode.TickCount < 0)
            {
                Rotation = WrapAngles(Rotation + ActiveNode.GetVector());
                return false;
            }

            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                Rotation = ActiveNode.GetVector();
                ActiveLane.Tick = 0;
                return true;
            }

            if (ActiveLane.Tick == 0)
            {
                ActiveLane.Speed = new Vector4(WrapAngles(ActiveNode.GetVector() - Rotation) / ActiveNode.TickCount, 0f);
            }
            else
            {
                Rotation = WrapAngles(Rotation + GetVector(ActiveLane.Speed));
            }

            ++ActiveLane.Tick;
            return false;
        }

        /// <summary>
        /// scsReference: turns the short way to face a point, at once when it has no ticks.
        /// </summary>
        private bool StepTurnToward(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                ActiveLane.Tick = 0;
                return true;
            }

            if (ActiveLane.Tick == 0)
            {
                Vector3 Way = ActiveNode.GetVector() - Position;
                float Angle = 0f;
                if (Way.X != 0f || Way.Z != 0f)
                {
                    Angle = (float)System.Math.Atan2(Way.X, Way.Z);
                }

                ActiveLane.Speed = new Vector4(0f, MathHelper.WrapAngle(Angle - Rotation.Y) / ActiveNode.TickCount, 0f, 0f);
            }

            Rotation.Y = MathHelper.WrapAngle(Rotation.Y + ActiveLane.Speed.Y);
            ++ActiveLane.Tick;
            return false;
        }

        /// <summary>
        /// scsSetMotion: the motion starts and the lane rests a tick, unless the next order drives the motion.
        /// </summary>
        private bool StepSetMotion(StoryEventLane ActiveLane, StoryEventNode ActiveNode)
        {
            if (ActiveNode.IsStarted)
            {
                return true;
            }

            Target.SetMotion(ActiveNode.Name, ActiveNode.Mode, ActiveNode.Rate);
            if (ActiveLane.ListNode.Count > 1 && ActiveLane.ListNode[1].NodeKind == StoryEventNode.NodeKinds.DriveMotion)
            {
                return true;
            }

            ActiveNode.IsStarted = true;
            return false;
        }

        private bool StepNextMotion(StoryEventNode ActiveNode)
        {
            if (ActiveNode.IsStarted)
            {
                return true;
            }

            if (Target.CheckMotionEnd())
            {
                Target.SetMotion(ActiveNode.Name, ActiveNode.Mode, ActiveNode.Rate);
                ActiveNode.IsStarted = true;
            }

            return false;
        }

        /// <summary>
        /// scsSetColor and scsSetScale: to the value at once, or evenly over the ticks.
        /// </summary>
        private static bool StepValue(StoryEventLane ActiveLane, StoryEventNode ActiveNode, ref Vector4 Value)
        {
            if (ActiveLane.Tick >= ActiveNode.TickCount)
            {
                Value = ActiveNode.Value;
                ActiveLane.Tick = 0;
                return true;
            }

            if (ActiveLane.Tick == 0)
            {
                ActiveLane.Speed = (ActiveNode.Value - Value) / ActiveNode.TickCount;
            }
            else
            {
                Value += ActiveLane.Speed;
            }

            ++ActiveLane.Tick;
            return false;
        }
    }
}
