using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Digs the rock corners that jut into a floor: where the cells go like a stair, so that the wall runs slanted past the steps, or only their tip.
    public sealed class DungeonCornerCutter
    {
        // The short side of a step is one cell long. The long one can be twice that in a room, to go around a circle, and a hall only turns at half angles.
        const float StepLength = DungeonKit.CellSize;
        const float RoomStepLength = StepLength * 2f;
        const float Slack = 0.5f;
        const float SlackTurn = 0.01f;

        readonly DungeonWallOutline Outline;

        public DungeonCornerCutter(DungeonWallOutline Outline)
        {
            this.Outline = Outline;
        }

        public void CutSteps()
        {
            foreach (DungeonWallLoop WallLoop in Outline.ListLoop)
            {
                List<DungeonCornerCut> ListCut = new List<DungeonCornerCut>();
                for (int C = 0; C < WallLoop.ListCorner.Count; C++)
                {
                    if (IsStep(WallLoop, C) && (WallLoop.ListCorner[C].Shape.CutsHallShifts || !IsHallShift(WallLoop, C)))
                    {
                        float LengthBefore = GetCutLength(WallLoop, C, C - 1);
                        float LengthAfter = GetCutLength(WallLoop, C, C + 1);
                        ListCut.Add(new DungeonCornerCut(WallLoop.ListCorner[C], LengthBefore, LengthAfter));
                    }
                }

                foreach (DungeonCornerCut StepCut in ListCut)
                {
                    CutStep(WallLoop, StepCut);
                }
            }
        }

        // Digs the tip of the sharp corners. PassIndex counts the times it was done before.
        public void CutTips(int PassIndex)
        {
            foreach (DungeonWallLoop WallLoop in Outline.ListLoop)
            {
                for (int C = WallLoop.ListCorner.Count - 1; C >= 0; C--)
                {
                    DungeonWallShape Shape = WallLoop.ListCorner[C].Shape;
                    if (PassIndex < Shape.ArrayTipLength.Length && WallLoop.GetTurn(C) <= -Shape.TipTurn + SlackTurn && !IsBesideLowerCeiling(WallLoop, C))
                    {
                        CutTip(WallLoop, C, Shape.ArrayTipLength[PassIndex]);
                    }
                }
            }
        }

        void CutStep(DungeonWallLoop WallLoop, DungeonCornerCut StepCut)
        {
            DungeonWallCorner StepCorner = StepCut.Corner;
            int StepIndex = WallLoop.ListCorner.IndexOf(StepCorner);
            Vector2 SpanBefore = WallLoop.GetSpan(StepIndex - 1);
            Vector2 SpanAfter = WallLoop.GetSpan(StepIndex);
            Vector2 Start = StepCorner.Position - Vector2.Normalize(SpanBefore) * StepCut.LengthBefore;
            Vector2 End = StepCorner.Position + Vector2.Normalize(SpanAfter) * StepCut.LengthAfter;
            // The walls on both sides of the new one end where it does.
            if (!Outline.HasRockBehind(Start, End, WallLoop, StepIndex - 2, StepIndex + 1))
            {
                return;
            }

            // Where a side goes whole, the new wall starts or ends at the corner it led to.
            WallLoop.ListCorner.RemoveAt(StepIndex);
            if (StepCut.LengthAfter < SpanAfter.Length() - Slack)
            {
                WallLoop.ListCorner.Insert(StepIndex, new DungeonWallCorner(End, StepCorner.RoomId, false, StepCorner.CellCorner, StepCorner.Shape));
            }

            if (StepCut.LengthBefore < SpanBefore.Length() - Slack)
            {
                WallLoop.ListCorner.Insert(StepIndex, new DungeonWallCorner(Start, StepCorner.RoomId, false, StepCorner.CellCorner, StepCorner.Shape));
            }
        }

        void CutTip(DungeonWallLoop WallLoop, int TipIndex, float Length)
        {
            DungeonWallCorner Tip = WallLoop.ListCorner[TipIndex];
            DungeonWallCorner Before = WallLoop.GetCorner(TipIndex - 1);
            Vector2 SpanBefore = WallLoop.GetSpan(TipIndex - 1);
            Vector2 SpanAfter = WallLoop.GetSpan(TipIndex);
            Vector2 Start = Tip.Position - Vector2.Normalize(SpanBefore) * MathF.Min(Length, SpanBefore.Length() * 0.5f);
            Vector2 End = Tip.Position + Vector2.Normalize(SpanAfter) * MathF.Min(Length, SpanAfter.Length() * 0.5f);
            if (!Outline.HasRockBehind(Start, End, WallLoop, TipIndex - 1, TipIndex))
            {
                return;
            }

            // Between a room and a hall, the corner that is left on the room's wall is where they meet, and the hall's wall starts there.
            bool IsBeforeRoom = Tip.IsJoint && OpensInto(Before.RoomId, Tip.RoomId);
            bool IsAfterRoom = Tip.IsJoint && !IsBeforeRoom;
            DungeonWallCorner CutSide = Tip;
            if (IsBeforeRoom)
            {
                CutSide = Before;
            }

            WallLoop.ListCorner[TipIndex] = new DungeonWallCorner(Start, CutSide.RoomId, IsAfterRoom, Tip.CellCorner, CutSide.Shape);
            WallLoop.ListCorner.Insert(TipIndex + 1, new DungeonWallCorner(End, Tip.RoomId, IsBeforeRoom, Tip.CellCorner, Tip.Shape));
        }

        // Which of two places that meet is the mouth of the other: a hall, or the lower room of two.
        bool OpensInto(int MouthId, int RoomId)
        {
            if (MouthId < 0 || RoomId < 0)
            {
                return MouthId < RoomId;
            }

            return Outline.GetCeiling(MouthId) < Outline.GetCeiling(RoomId);
        }

        // Whether the corner is between a hall or a room and a higher room whose wall slants away from it. The lower ceiling, over what is dug on its side, would hang in the
        // higher room.
        bool IsBesideLowerCeiling(DungeonWallLoop WallLoop, int CornerIndex)
        {
            DungeonWallCorner Before = WallLoop.GetCorner(CornerIndex - 1);
            DungeonWallCorner Corner = WallLoop.GetCorner(CornerIndex);
            if (!Corner.IsJoint || Outline.GetCeiling(Before.RoomId) == Outline.GetCeiling(Corner.RoomId))
            {
                return false;
            }

            Vector2 RoomSpan = WallLoop.GetSpan(CornerIndex);
            if (OpensInto(Corner.RoomId, Before.RoomId))
            {
                RoomSpan = WallLoop.GetSpan(CornerIndex - 1);
            }

            return MathF.Min(MathF.Abs(RoomSpan.X), MathF.Abs(RoomSpan.Y)) > Slack;
        }

        // Whether the corner juts out at the end of a side as short as a step, which leads into the next corner or on to a straight wall.
        static bool IsStep(DungeonWallLoop WallLoop, int CornerIndex)
        {
            if (WallLoop.GetCorner(CornerIndex).IsJoint || WallLoop.GetTurn(CornerIndex) >= 0f)
            {
                return false;
            }

            bool IsShortBefore = WallLoop.GetSpan(CornerIndex - 1).Length() < StepLength + Slack;
            bool IsShortAfter = WallLoop.GetSpan(CornerIndex).Length() < StepLength + Slack;
            bool IsWholeBefore = WallLoop.GetTurn(CornerIndex - 1) >= 0f;
            bool IsWholeAfter = WallLoop.GetTurn(CornerIndex + 1) >= 0f;
            return (IsShortBefore && IsWholeBefore && (!IsShortAfter || IsWholeAfter)) || (IsShortAfter && IsWholeAfter && !IsShortBefore);
        }

        // Whether the step is a hall's and leads to no other step.
        static bool IsHallShift(DungeonWallLoop WallLoop, int CornerIndex)
        {
            return WallLoop.GetCorner(CornerIndex).RoomId < 0 && !IsStep(WallLoop, CornerIndex - 2) && !IsStep(WallLoop, CornerIndex + 2);
        }

        // How far the side of a step that leads to this other corner is dug.
        static float GetCutLength(DungeonWallLoop WallLoop, int CornerIndex, int OtherIndex)
        {
            float Length = Vector2.Distance(WallLoop.GetCorner(CornerIndex).Position, WallLoop.GetCorner(OtherIndex).Position);
            bool IsInRoom = WallLoop.GetCorner(CornerIndex).RoomId >= 0;
            if (IsInRoom && WallLoop.GetTurn(OtherIndex) >= 0f && Length < RoomStepLength + Slack)
            {
                return Length;
            }

            return MathF.Min(Length, StepLength);
        }
    }
}
