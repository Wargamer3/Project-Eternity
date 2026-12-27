using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A sphere or line that deals a hit's damage to the characters it touches (CColPrim): a damage entry opens one while its motion is inside
    /// its window, a shot carries one. Its positions follow two frames of its owner (SetFramePositions each tick) or are set by its shot
    /// (SetCoord). Each character is hit once unless the hit can hit again.
    /// </summary>
    public class ActionCollisionPrimitive
    {
        /// <summary>
        /// The player is character 0, the monsters 24 to 47 (CScene's character slots).
        /// </summary>
        public const int PlayerCharacterId = 0;

        /// <summary>
        /// The character of the second player, when two play together.
        /// </summary>
        public const int SecondPlayerCharacterId = 1;
        public const int FirstMonsterCharacterId = 24;

        /// <summary>
        /// The range a hit starts with (SetDamage); shots shorten it. Past half of it the damage falls off, past it there is none.
        /// </summary>
        public const float DefaultRange = 10000f;

        public readonly ActionHit Hit;
        public readonly int Owner;
        public readonly int Target;
        public readonly int[] ArrayElement;

        /// <summary>
        /// gift and has_gift: the three items of a thrown Gift Capsule (_COLPRIM_GET_GIFT), which a monster takes instead of being hurt.
        /// </summary>
        public readonly int[] ArrayGift;
        public bool HasGift;

        public int Damage;
        public int Status;
        public int Attacker;
        public float Range;
        public float Radius;
        public bool IsActive;
        public int HitNumber;
        public Vector3 Origin;
        public Vector3 HitPosition;
        public Vector3 HitVector;

        /// <summary>
        /// The powers of the weapon the hit comes from (WeaponEffect.Name), none for the other hits.
        /// </summary>
        public readonly List<string> ListEffectName;

        /// <summary>
        /// reversed and revers_vec: a blow of the player sent the hit back, and the way it came from.
        /// </summary>
        public bool IsSentBack;
        public Vector3 SentBackVector;

        private Vector3 PositionA;
        private Vector3 PositionB;
        private Vector3 OldPositionA;
        private Vector3 OldPositionB;
        private int StepCount;
        private long HitMask;

        /// <summary>
        /// pos[0]: where the hit's first end stands, which the range is measured to.
        /// </summary>
        public Vector3 Position
        {
            get
            {
                return PositionA;
            }
        }

        /// <summary>
        /// CColPrim::SetDamage: the hit's damage, elements and status; it hurts the side opposite to its owner when its hit says so.
        /// </summary>
        public ActionCollisionPrimitive(ActionHit Hit, int Owner)
        {
            this.Hit = Hit;
            this.Owner = Owner;
            Damage = Hit.Damage;
            Status = Hit.Status;
            ListEffectName = new List<string>();
            ArrayGift = new int[PartyBagSlot.GiftItemCount];
            HasGift = false;
            Attacker = -1;
            Range = DefaultRange;
            Radius = 0f;
            IsActive = true;
            HitNumber = 0;
            StepCount = 0;
            HitMask = 0;
            Origin = Vector3.Zero;
            HitPosition = Vector3.Zero;
            HitVector = Vector3.Zero;
            IsSentBack = false;
            SentBackVector = Vector3.Zero;
            PositionA = Vector3.Zero;
            PositionB = Vector3.Zero;
            OldPositionA = Vector3.Zero;
            OldPositionB = Vector3.Zero;

            ArrayElement = new int[ActionHit.ElementCount];
            Array.Copy(Hit.ArrayElement, ArrayElement, ActionHit.ElementCount);

            if ((Hit.Target & ActionHit.TargetByOwner) != 0)
            {
                if (IsPlayer(Owner))
                {
                    Target = ActionHit.TargetMonster;
                }
                else
                {
                    Target = ActionHit.TargetPlayer;
                }
            }
            else
            {
                Target = Hit.Target;
            }
        }

        public static bool IsPlayer(int CharacterId)
        {
            return CharacterId == PlayerCharacterId || CharacterId == SecondPlayerCharacterId;
        }

        /// <summary>
        /// CColPrim::SetCoord with one position: only the first end moves; the first call also sets where the range is measured from.
        /// </summary>
        public void SetCoord(Vector3 NewPosition, float NewRadius)
        {
            if (StepCount == 0)
            {
                PositionA = NewPosition;
                OldPositionA = NewPosition;
                Origin = NewPosition;
            }
            else
            {
                OldPositionA = PositionA;
                PositionA = NewPosition;
            }

            Radius = NewRadius;
        }

        /// <summary>
        /// CColPrim::SetCoord with two positions: the first call also sets where the range is measured from.
        /// </summary>
        public void SetCoord(Vector3 Start, Vector3 End, float NewRadius)
        {
            if (StepCount == 0)
            {
                PositionA = Start;
                PositionB = End;
                OldPositionA = Start;
                OldPositionB = End;
                Origin = Start;
            }
            else
            {
                OldPositionA = PositionA;
                OldPositionB = PositionB;
                PositionA = Start;
                PositionB = End;
            }

            Radius = NewRadius;
        }

        /// <summary>
        /// CColPrim::SetCoord with frames: the range is measured from where the first frame stands when the hit opens.
        /// </summary>
        public void SetFrameCoord(Vector3 Start, float NewRadius)
        {
            Radius = NewRadius;
            if (StepCount == 0)
            {
                Origin = Start;
            }
        }

        /// <summary>
        /// The frame half of CColPrim::Step: the frames' positions this tick, the last ones kept for the trail.
        /// </summary>
        public void SetFramePositions(Vector3 FramePositionA, Vector3 FramePositionB)
        {
            if (StepCount == 0)
            {
                PositionA = FramePositionA;
                PositionB = FramePositionB;
                OldPositionA = PositionA;
                OldPositionB = PositionB;
            }
            else
            {
                OldPositionA = PositionA;
                OldPositionB = PositionB;
                PositionA = FramePositionA;
                PositionB = FramePositionB;
            }
        }

        /// <summary>
        /// CColPrim::Step: one more tick.
        /// </summary>
        public void Step()
        {
            if (IsActive)
            {
                ++StepCount;
            }
        }

        /// <summary>
        /// CColPrim::IsReversVec: whether a blow of Max touches this hit.
        /// </summary>
        public bool IsMetBy(ActionCollisionPrimitive Blow)
        {
            return IsActive && Blow.Attacker == PlayerCharacterId && Vector3.Distance(PositionA, Blow.PositionA) <= 2f * (Radius + 2f * Blow.Radius);
        }

        /// <summary>
        /// CColPrim::GetReversVec.
        /// </summary>
        public void SendBack()
        {
            IsSentBack = true;
            SentBackVector = OldPositionA - PositionA;
        }

        /// <summary>
        /// CColPrim::IsHit: whether the hit touches one of a character's hit spheres (group 2), closer than twice the sum of both radii: from
        /// its first position (and, with the trail shape, the halfway point of its last move) or along its line (and, with the trail, the line of
        /// its last move and the line between both halves). A hit records where and which way it struck, and the character unless it hits again.
        /// </summary>
        public bool IsHit(int CharacterId, List<Vector3> ListSpherePosition, List<float> ListSphereSize)
        {
            if (!IsActive)
            {
                return false;
            }

            if (IsPlayer(CharacterId) && (Target & ActionHit.TargetPlayer) == 0)
            {
                return false;
            }

            if (!IsPlayer(CharacterId) && (Target & ActionHit.TargetMonster) == 0)
            {
                return false;
            }

            if ((HitMask & (1L << CharacterId)) != 0)
            {
                return false;
            }

            List<Vector3> ListStart = new List<Vector3>();
            List<Vector3> ListEnd = new List<Vector3>();
            bool IsTrail = (Hit.Shape & ActionHit.ShapeTrail) != 0;
            bool IsPoint = (Hit.Shape & ActionHit.ShapePoint) != 0;
            bool IsLine = (Hit.Shape & ActionHit.ShapeLine) != 0;

            if (IsPoint)
            {
                ListStart.Add(PositionA);
                ListEnd.Add(PositionA);
                if (IsTrail && StepCount > 0)
                {
                    ListStart.Add(PositionA + (OldPositionA - PositionA) * 0.5f);
                    ListEnd.Add(PositionA);
                }
            }

            if (IsLine)
            {
                ListStart.Add(PositionA);
                ListEnd.Add(PositionB);
                if (IsTrail && StepCount > 0)
                {
                    ListStart.Add(PositionA);
                    ListEnd.Add(OldPositionA);
                    ListStart.Add(PositionB + (PositionA - PositionB) * 0.5f);
                    ListEnd.Add(OldPositionB + (OldPositionA - OldPositionB) * 0.5f);
                }
            }

            for (int S = 0; S < ListSpherePosition.Count; ++S)
            {
                Vector3 SpherePosition = ListSpherePosition[S];
                float Reach = 2f * (Radius + ListSphereSize[S]);
                bool IsTouched = false;

                if (IsPoint)
                {
                    for (int P = 0; P < ListStart.Count && !IsTouched; ++P)
                    {
                        if (Vector3.Distance(ListStart[P], SpherePosition) <= Reach)
                        {
                            HitPosition = SpherePosition;
                            if (IsTrail)
                            {
                                HitVector = PositionA - OldPositionA;
                            }
                            else
                            {
                                HitVector = SpherePosition - ListStart[P];
                            }

                            HitVector.Y = 0f;
                            if (HitVector.LengthSquared() > 0f)
                            {
                                HitVector.Normalize();
                            }

                            IsTouched = true;
                        }
                    }
                }

                if (IsLine)
                {
                    for (int L = 0; L < ListStart.Count && !IsTouched; ++L)
                    {
                        Vector3 Nearest;
                        if (GetDistanceToLine(SpherePosition, ListStart[L], ListEnd[L], out Nearest) <= Reach)
                        {
                            HitPosition = Nearest;
                            HitVector = PositionB - OldPositionB;
                            IsTouched = true;
                        }
                    }
                }

                if (IsTouched)
                {
                    if (!Hit.IsMultiHit)
                    {
                        HitMask |= 1L << CharacterId;
                    }

                    ++HitNumber;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// mgDistLinePoint: the distance from a point to the segment, and its nearest point; past either end, the nearer end.
        /// </summary>
        public static float GetDistanceToLine(Vector3 Point, Vector3 Start, Vector3 End, out Vector3 Nearest)
        {
            Vector3 ToStart = Start - Point;
            Vector3 Along = End - Start;
            float LengthSquared = Along.LengthSquared();
            float Ratio = -Vector3.Dot(ToStart, Along) / LengthSquared;

            if (Ratio < 0f || !(Ratio <= 1f))
            {
                float StartDistance = Vector3.Distance(Point, Start);
                float EndDistance = Vector3.Distance(Point, End);
                if (StartDistance < EndDistance)
                {
                    Nearest = Start;
                    return StartDistance;
                }

                Nearest = End;
                return EndDistance;
            }

            Nearest = Start + Along * Ratio;
            return Vector3.Distance(Point, Nearest);
        }
    }
}
