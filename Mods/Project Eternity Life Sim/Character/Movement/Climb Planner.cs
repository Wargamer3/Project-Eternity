using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds where a body on a wall can go next: the edges its hands can hold, and whether it has room there. All its lengths are in meters of the body its clips are authored on.
    public sealed class ClimbPlanner
    {
        // How far aside each hand is, and how far from there it looks for an edge.
        private const float HandSide = .23f;
        private const float HandReach = .15f;
        private const float LevelReach = .1f;
        private const float NarrowestHands = .22f;
        // How much higher than the middle of both the left hand of a body spread on a wall is, and how much lower the right one.
        private const float SpreadHand = .12f;
        private const float SpreadHandReach = .17f;
        // A rock has no edges, but more places to hold.
        private const float BumpReach = .21f;
        // How deep behind the edge of the other hand one can still be.
        private const float LevelDepth = .14f;

        // The hands of a jumper catch an edge this much lower or higher than they hang.
        private const float CatchReach = .13f;
        private const float CatchWay = .75f;
        // The lowest edge a body gets on with its hands, above its feet.
        private const float LowestMount = 1f;
        // How far a cycle of each motion takes the body, and the shorter ones it makes where the wall ends.
        private const float SideStride = .44f;
        private const float UpStride = .6f;
        private const int StrideShares = 4;
        // How far up and down the hands can jump from an edge to another.
        private const float ShortestLeap = .3f;
        private const float LongestLeap = 1f;
        private const float LongestStep = 1.9f;
        private const float LongestDrop = 1.7f;
        private const float LeapSpacing = .05f;
        // One that goes down lets go when its feet are closer to the ground than this, and from higher when it has nothing left to hold.
        private const float ShortestLanding = .75f;
        private const float LongestLanding = 1.6f;
        // How much farther out than the edge it leaves the next one can be.
        private const float LongestOverhang = .35f;
        // The room a body needs over the edge it climbs, and how far behind it the body stands then.
        private const float OverSideRoom = .12f;
        private const float OverUpRoom = 1.75f;
        private const float OverBackRoom = .6f;
        private const float StandingWay = .3f;
        private const float BeamWay = .08f;
        // How much higher than its edge a body can stand on a roof, that far behind it.
        private const float RoofRise = .7f;
        // How far from its wall the solid body can go around an edge that juts out.
        private const float LongestWayOut = .6f;
        private const float WayOutSpacing = .1f;
        // How far the body is from the end of its wall, or from the one that meets it, when it goes around.
        private const float CornerWay = .35f;
        private const float LongestCornerWay = .75f;
        private const float CornerSpacing = .08f;
        // How far from the corner itself the body passes it, for each meter it is from the walls.
        private const float RoundCorner = .95f;
        // How far from the edge under its feet a body that crouches lowers itself from it.
        private const float FarthestEdge = .55f;
        private const float FarthestCorner = .62f;
        private const float InnerCornerWay = .8f;
        // What sticks out farther than this from what the hands hold is in the way of the chest, and of the legs.
        private const float ChestRoom = .13f;
        private const float LegRoom = .24f;
        // How much farther than its radius the solid body stays from the solid wall.
        private const float WallGap = .35f;
        // How far over and under its feet a climber looks at its wall.
        private const float HighestLook = 4.1f;
        private const float LowestLook = .1f;
        // Where the face of a wall is looked for, above the feet.
        private const float LowFace = .3f;
        private const float MiddleFace = .95f;
        private const float HighFace = 1.6f;

        private readonly PlayerCharacter Character;
        private WallRelief Relief;

        public ClimbPlanner(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        // How much of the world a meter of the clips is.
        public float GetMeter()
        {
            return ClipWay.BodyUnitsPerMeter * Character.Animation.BodyScale;
        }

        // It looks at the wall again for its next step.
        public void ForgetWall()
        {
            Relief = null;
        }

        // Starts reading the models of the walls near the character, for the first climb not to wait for them.
        public void PrepareWalls()
        {
            WallRelief.HasReadModels(Character, Character.Position);
        }

        // The edge a jumper gets its hands on ahead of it. Null when there is none.
        public ClimbStep PlanCatch(Vector3 Direction, Vector3 DrawnPlace)
        {
            float Meter = GetMeter();
            Vector3 FacePlace;
            Vector3 Normal;
            if (!GetWall(Character.Position, Direction, CatchWay * Meter + PhysicsManager.CharacterRadius, out FacePlace, out Normal))
            {
                return null;
            }

            LookAtWall(new Vector3(FacePlace.X, FacePlace.Y, DrawnPlace.Z), Normal);
            Vector3 Middle = FacePlace;
            Middle.Z = DrawnPlace.Z + Character.Animation.Climb.HangingReach * Meter;
            ClimbHold End = FindLedge(Middle, CatchReach * Meter);
            if (End == null)
            {
                End = FindSpread(new Vector3(FacePlace.X, FacePlace.Y, DrawnPlace.Z));
            }

            if (End == null || !HasRoom(End))
            {
                return null;
            }

            float Yaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            ClimbStep Step = new ClimbStep(ClimbClips.Catch, ClimbStep.Endings.Holds, null, End, DrawnPlace, End.Place, Yaw, End.GetYaw());
            Step.SetClearWay(Character.Position, GetClearPlace(End.Place, Normal));
            return Step;
        }

        // Over an edge that is too low to hang from: the body gets on it from where it is. Null when there is none, or no room over it.
        public ClimbStep PlanMount(Vector3 Direction, Vector3 DrawnPlace)
        {
            float Meter = GetMeter();
            float HangingReach = Character.Animation.Climb.HangingReach;
            Vector3 FacePlace;
            Vector3 Normal;
            if (!GetWall(Character.Position, Direction, CatchWay * Meter + PhysicsManager.CharacterRadius, out FacePlace, out Normal))
            {
                return null;
            }

            LookAtWall(new Vector3(FacePlace.X, FacePlace.Y, DrawnPlace.Z), Normal);
            for (float EdgeHeight = HangingReach + LeapSpacing; EdgeHeight >= LowestMount; EdgeHeight -= LeapSpacing)
            {
                ClimbHold Hold = FindLedge(new Vector3(FacePlace.X, FacePlace.Y, DrawnPlace.Z + EdgeHeight * Meter), LeapSpacing * Meter);
                if (Hold == null)
                {
                    continue;
                }

                ClimbStep Step = PlanOver(Hold, Character.Position);
                if (Step != null)
                {
                    float Rise = Math.Max(0f, DrawnPlace.Z - Hold.Place.Z);
                    Step.StartAt(ClimbClips.ClimbOver.GetSecondsUp(Rise / (HangingReach * Meter)), DrawnPlace);
                    return Step;
                }
            }

            return null;
        }

        // The highest edge a jumper can still get to is higher than the one its hands are at.
        public bool HasHigherLedge(ClimbHold Hold, float LongestRise)
        {
            float Meter = GetMeter();
            for (float Rise = ShortestLeap * Meter; Rise <= LongestRise; Rise += LeapSpacing * Meter)
            {
                ClimbHold HigherHold = FindLedge(Hold.GetMiddle() + Vector3.UnitZ * Rise, LeapSpacing * Meter);
                if (HigherHold != null && HasRoom(HigherHold))
                {
                    return true;
                }
            }

            return false;
        }

        // Over the edge when the body has room to stand there, or up to what its hands can hold next.
        public ClimbStep PlanUp(ClimbHold Hold)
        {
            LookAtWall(GetFacePlace(Hold), Hold.Relief.Normal);
            ClimbStep Step = PlanOver(Hold, GetClearPlace(Hold.Place, Hold.Relief.Normal));
            if (Step == null)
            {
                Step = PlanJump(Hold, ClimbClips.Leap, 1f, LongestLeap, ShortestLeap);
            }

            if (Step == null)
            {
                Step = PlanSpreadStep(Hold, ClimbClips.HoldUp, Vector3.UnitZ * (UpStride * GetMeter()));
            }

            // Only an edge it hangs from can carry its foot.
            if (Step == null && Hold.IsHanging(GetMeter()))
            {
                Step = PlanJump(Hold, ClimbClips.StepUp, 1f, LongestStep, LongestLeap);
            }

            return Step;
        }

        public ClimbStep PlanDown(ClimbHold Hold)
        {
            LookAtWall(GetFacePlace(Hold), Hold.Relief.Normal);
            float LongestFall = LongestLanding * GetMeter();
            float FallHeight = Character.Movement.Physics.GetDropHeight(Character, GetClearPlace(Hold.Place, Hold.Relief.Normal), LongestFall);
            if (FallHeight < ShortestLanding * GetMeter())
            {
                return PlanLetGo(Hold);
            }

            ClimbStep Step = PlanSpreadStep(Hold, ClimbClips.HoldDown, -Vector3.UnitZ * (UpStride * GetMeter()));
            if (Step == null)
            {
                Step = PlanJump(Hold, ClimbClips.DropDown, -1f, LongestDrop, ShortestLeap);
            }

            if (Step == null && FallHeight < LongestFall)
            {
                Step = PlanLetGo(Hold);
            }

            return Step;
        }

        // Side: 1 to the left of the body, -1 to its right.
        public ClimbStep PlanAlong(ClimbHold Hold, float Side)
        {
            LookAtWall(GetFacePlace(Hold), Hold.Relief.Normal);
            Vector3 Way = Relief.GetLeft() * (Side * SideStride * GetMeter());
            ClimbStep Step = null;
            if (Hold.IsHanging(GetMeter()))
            {
                Step = PlanShimmy(Hold, Side, Way);
            }

            if (Step == null)
            {
                Step = PlanSpreadStep(Hold, GetSideClip(Side, ClimbClips.HoldLeft, ClimbClips.HoldRight), Way);
            }

            if (Step == null)
            {
                Step = PlanInnerCorner(Hold, Side);
            }

            if (Step == null)
            {
                Step = PlanOuterCorner(Hold, Side);
            }

            return Step;
        }

        public ClimbStep PlanLetGo(ClimbHold Hold)
        {
            Vector3 ClearPlace = GetClearPlace(Hold.Place, Hold.Relief.Normal);
            ClimbStep Step = new ClimbStep(ClimbClips.LetGo, ClimbStep.Endings.Falls, Hold, null, Hold.Place, ClearPlace, Hold.GetYaw(), Hold.GetYaw());
            Step.SetClearWay(ClearPlace, ClearPlace);
            return Step;
        }

        // From the top of a wall to its edge, for a body that goes over it that way. Null where the drop is too low to hang, or the edge can't be held.
        public ClimbStep PlanLowerDown(Vector3 Direction, Vector3 DrawnPlace)
        {
            float Meter = GetMeter();
            Vector3 Outside = Character.Position + Direction * (2f * CatchWay * Meter);
            Vector3 FacePlace;
            Vector3 Normal;
            float LongestWay = 2f * CatchWay * Meter;
            if (!GetWall(Outside - Vector3.UnitZ * (HighFace * Meter + PhysicsManager.CharacterMargin), -Direction, LongestWay, out FacePlace, out Normal) || Vector3.Dot(Normal, Direction) < .7f
                || Vector3.Dot(FacePlace - Character.Position, Direction) > FarthestEdge * Meter)
            {
                return null;
            }

            // The edge of a roof is lower than the feet of a body that stands over it.
            Vector3 Middle = new Vector3(FacePlace.X, FacePlace.Y, DrawnPlace.Z);
            LookAtWall(Middle - Vector3.UnitZ * (2f * Meter), Normal);
            ClimbHold End = null;
            for (float Drop = 0f; End == null && Drop <= RoofRise; Drop += HandReach)
            {
                End = FindLedge(Middle - Vector3.UnitZ * (Drop * Meter), HandReach * Meter);
            }

            if (End == null || !HasRoom(End))
            {
                return null;
            }

            Vector3 ClearEnd = GetClearPlace(End.Place, Normal);
            float OutWay;
            if (!GetWayOut(ClearEnd, Character.Position + Vector3.UnitZ, Normal, out OutWay))
            {
                return null;
            }

            Vector3 LowPlace = ClearEnd + Normal * OutWay;
            ClimbStep Step = new ClimbStep(ClimbClips.LowerDown, ClimbStep.Endings.Holds, null, End, DrawnPlace, End.Place, ThirdPersonRig.YawOf(Character.RotationMatrix), End.GetYaw());
            Step.SetClearWay(Character.Position, ClearEnd);
            Step.AddClearPlace(new Vector3(LowPlace.X, LowPlace.Y, Character.Position.Z + PhysicsManager.CharacterMargin), .6f);
            Step.AddClearPlace(LowPlace, 1.25f);
            return Step;
        }

        // How far the solid body goes from its wall to pass what juts out over it, between a place beside the wall and one on its top. False when it can't.
        private bool GetWayOut(Vector3 LowPlace, Vector3 HighPlace, Vector3 Normal, out float OutWay)
        {
            float Meter = GetMeter();
            PhysicsManager Physics = Character.Movement.Physics;
            for (OutWay = 0f; OutWay <= LongestWayOut * Meter; OutWay += WayOutSpacing * Meter)
            {
                Vector3 LowOutside = LowPlace + Normal * OutWay;
                Vector3 HighOutside = new Vector3(LowOutside.X, LowOutside.Y, HighPlace.Z);
                if (Physics.IsTraversalStepClear(Character, LowOutside, LowPlace) && Physics.IsTraversalStepClear(Character, LowOutside, HighOutside)
                    && Physics.IsTraversalStepClear(Character, HighOutside, HighPlace))
                {
                    return true;
                }
            }

            return false;
        }

        // ClearStart: where its solid body starts from.
        private ClimbStep PlanOver(ClimbHold Hold, Vector3 ClearStart)
        {
            float Meter = GetMeter();
            WallRelief WallAhead = Relief;
            if (!Hold.IsHanging(Meter) || !IsOpenAbove(Hold.LeftGrip) || !IsOpenAbove(Hold.RightGrip))
            {
                return null;
            }

            PhysicsManager Physics = Character.Movement.Physics;
            Vector3 StandingPlace;
            Vector3 WantedPlace = Hold.GetMiddle() - WallAhead.Normal * (StandingWay * Meter);
            // A roof goes on up behind its edge.
            if (!Physics.GetStandingPlace(Character, WantedPlace, HandReach * Meter, out StandingPlace) && !Physics.GetStandingPlace(Character, WantedPlace, RoofRise * Meter, out StandingPlace))
            {
                return null;
            }

            // The top of a beam ends before that.
            Vector3 BeamPlace = Hold.GetMiddle() - WallAhead.Normal * (BeamWay * Meter);
            if (Physics.GetGroundDrop(Character, StandingPlace) > HandReach * Meter && Physics.GetStandingPlace(Character, BeamPlace, HandReach * Meter, out BeamPlace))
            {
                StandingPlace = BeamPlace;
            }

            float OutWay;
            if (!GetWayOut(ClearStart, StandingPlace + Vector3.UnitZ * PhysicsManager.CharacterMargin, WallAhead.Normal, out OutWay))
            {
                return null;
            }

            Vector3 DrawnEnd = new Vector3(StandingPlace.X, StandingPlace.Y, Hold.GetMiddle().Z);
            if (StandingPlace.Z - DrawnEnd.Z > LevelReach * Meter)
            {
                DrawnEnd.Z = StandingPlace.Z;
            }

            ClimbStep Step = new ClimbStep(ClimbClips.ClimbOver, ClimbStep.Endings.Stands, Hold, null, Hold.Place, DrawnEnd, Hold.GetYaw(), Hold.GetYaw());
            Step.SetClearWay(ClearStart, StandingPlace);
            Vector3 LowPlace = ClearStart + WallAhead.Normal * OutWay;
            Step.AddClearPlace(LowPlace, .3f);
            Step.AddClearPlace(new Vector3(LowPlace.X, LowPlace.Y, StandingPlace.Z + PhysicsManager.CharacterMargin), 1.02f);
            return Step;
        }

        private bool IsOpenAbove(WallGrip Grip)
        {
            float Meter = GetMeter();
            return Relief.IsOpenAbove(Grip, OverSideRoom * Meter, OverUpRoom * Meter, OverBackRoom * Meter);
        }

        // Both hands to the farthest edge that motion gets them to. Way: 1 up, -1 down.
        private ClimbStep PlanJump(ClimbHold Hold, ClimbClip Clip, float Way, float LongestRise, float ShortestRise)
        {
            float Meter = GetMeter();
            for (float Rise = LongestRise; Rise >= ShortestRise; Rise -= LeapSpacing)
            {
                ClimbHold End = FindLedge(Hold.GetMiddle() + Vector3.UnitZ * (Way * Rise * Meter), LeapSpacing * Meter);
                if (End != null)
                {
                    ClimbStep Step = CreateHeldStep(Clip, Hold, End);
                    if (Step != null)
                    {
                        return Step;
                    }
                }
            }

            return null;
        }

        private ClimbStep PlanShimmy(ClimbHold Hold, float Side, Vector3 Way)
        {
            float Meter = GetMeter();
            ClimbClip Clip = GetSideClip(Side, ClimbClips.ShimmyLeft, ClimbClips.ShimmyRight);
            if (!Hold.HasFootholds)
            {
                Clip = GetSideClip(Side, ClimbClips.FreeShimmyLeft, ClimbClips.FreeShimmyRight);
            }

            for (int S = StrideShares; S > 0; S--)
            {
                ClimbHold End = FindLedge(Hold.GetMiddle() + Way * S / StrideShares, LevelReach * Meter);
                if (End != null && IsFarther(Hold, End, Way))
                {
                    ClimbStep Step = CreateHeldStep(Clip, Hold, End);
                    if (Step != null)
                    {
                        return Step;
                    }
                }
            }

            return null;
        }

        // A hand and the opposite foot after the others, each to an edge of its own.
        private ClimbStep PlanSpreadStep(ClimbHold Hold, ClimbClip Clip, Vector3 Way)
        {
            Vector3 SpreadPlace = Hold.Place;
            if (Hold.IsHanging(GetMeter()))
            {
                SpreadPlace.Z = Hold.GetMiddle().Z - Character.Animation.Climb.SpreadReach * GetMeter();
            }

            for (int S = StrideShares; S > 1; S--)
            {
                ClimbHold End = FindSpread(SpreadPlace + Way * S / StrideShares);
                if (End != null && IsFarther(Hold, End, Way))
                {
                    ClimbStep Step = CreateHeldStep(Clip, Hold, End);
                    if (Step != null)
                    {
                        return Step;
                    }
                }
            }

            return null;
        }

        // Onto the wall that meets this one.
        private ClimbStep PlanInnerCorner(ClimbHold Hold, float Side)
        {
            float Meter = GetMeter();
            Vector3 SideDirection = Hold.Relief.GetLeft() * Side;
            Vector3 FacePlace;
            Vector3 Normal;
            if (!GetWall(Hold.Place, SideDirection, (InnerCornerWay + HandReach) * Meter, out FacePlace, out Normal) || Vector3.Dot(Normal, SideDirection) > -.7f)
            {
                return null;
            }

            Vector3 Corner = new Vector3(FacePlace.X, FacePlace.Y, Hold.Place.Z) - Hold.Relief.Normal * (ClimbHold.WallWay * Meter);
            return PlanCorner(Hold, GetSideClip(Side, ClimbClips.InnerCornerLeft, ClimbClips.InnerCornerRight), Corner + Hold.Relief.Normal * (InnerCornerWay * Meter), Normal);
        }

        // Around the end of the wall.
        private ClimbStep PlanOuterCorner(ClimbHold Hold, float Side)
        {
            float Meter = GetMeter();
            Vector3 SideDirection = Hold.Relief.GetLeft() * Side;
            Vector3 Beyond = Hold.Place + SideDirection * (FarthestCorner * Meter) - Hold.Relief.Normal * ((ClimbHold.WallWay + CornerWay) * Meter);
            Vector3 FacePlace;
            Vector3 Normal;
            if (!GetWall(Beyond, -SideDirection, (FarthestCorner - .1f) * Meter, out FacePlace, out Normal) || Vector3.Dot(Normal, SideDirection) < .7f)
            {
                return null;
            }

            // A post at the corner has no edge: the hands go as far as the first one past it.
            ClimbStep Step = null;
            for (float Way = CornerWay; Step == null && Way <= LongestCornerWay; Way += CornerSpacing)
            {
                Vector3 Place = new Vector3(FacePlace.X, FacePlace.Y, Hold.Place.Z) - Hold.Relief.Normal * ((Way - CornerWay) * Meter);
                Step = PlanCorner(Hold, GetSideClip(Side, ClimbClips.OuterCornerLeft, ClimbClips.OuterCornerRight), Place, Normal);
            }

            if (Step != null)
            {
                // The corner is where both faces meet. The body passes it as far from it as it is from each wall.
                Vector3 Corner = new Vector3(FacePlace.X, FacePlace.Y, Hold.Place.Z) + Hold.Relief.Normal * (CornerWay * Meter);
                Vector3 Middle = Corner + (Hold.Relief.Normal + Normal) * (ClimbHold.WallWay * RoundCorner * Meter);
                Vector3 Bow = Middle - (Hold.Place + Step.End.Place) * .5f;
                Step.SetBow(new Vector3(Bow.X, Bow.Y, 0f));
                Vector3 ClearStart = GetClearPlace(Hold.Place, Hold.Relief.Normal);
                Vector3 ClearEnd = GetClearPlace(Step.End.Place, Normal);
                float BeyondWay = Vector3.Dot(ClearEnd - ClearStart, SideDirection);
                Step.AddClearPlace(ClearStart + SideDirection * BeyondWay + Vector3.UnitZ * ((ClearEnd.Z - ClearStart.Z) * .5f), .78f);
            }

            return Step;
        }

        // Place: on the other wall, in front of where the body gets to.
        private ClimbStep PlanCorner(ClimbHold Hold, ClimbClip Clip, Vector3 Place, Vector3 Normal)
        {
            float Meter = GetMeter();
            WallRelief PreviousRelief = Relief;
            LookAtWall(Place, Normal);
            Vector3 Middle = new Vector3(Place.X, Place.Y, Hold.GetMiddle().Z);
            ClimbHold End = FindLedge(Middle, HandReach * Meter);
            if (End == null || !HasRoom(End))
            {
                Relief = PreviousRelief;
                return null;
            }

            ClimbStep Step = new ClimbStep(Clip, ClimbStep.Endings.Holds, Hold, End, Hold.Place, End.Place, Hold.GetYaw(), End.GetYaw());
            Step.SetClearWay(GetClearPlace(Hold.Place, Hold.Relief.Normal), GetClearPlace(End.Place, Normal));
            return Step;
        }

        // On the wall, in front of the feet of the body.
        private static Vector3 GetFacePlace(ClimbHold Hold)
        {
            Vector3 Middle = Hold.GetMiddle();
            return new Vector3(Middle.X, Middle.Y, Hold.Place.Z);
        }

        private static ClimbClip GetSideClip(float Side, ClimbClip LeftClip, ClimbClip RightClip)
        {
            if (Side > 0f)
            {
                return LeftClip;
            }

            return RightClip;
        }

        private ClimbStep CreateHeldStep(ClimbClip Clip, ClimbHold Hold, ClimbHold End)
        {
            if (!HasRoom(End) || Vector3.Dot(End.Place - Hold.Place, Hold.Relief.Normal) > LongestOverhang * GetMeter())
            {
                return null;
            }

            Vector3 ClearStart = GetClearPlace(Hold.Place, Hold.Relief.Normal);
            Vector3 ClearEnd = GetClearPlace(End.Place, End.Relief.Normal);
            if (!Character.Movement.Physics.IsTraversalStepClear(Character, ClearStart, ClearEnd))
            {
                return null;
            }

            ClimbStep Step = new ClimbStep(Clip, ClimbStep.Endings.Holds, Hold, End, Hold.Place, End.Place, Hold.GetYaw(), End.GetYaw());
            Step.SetClearWay(ClearStart, ClearEnd);
            return Step;
        }

        // It gets at least a hand farther that way.
        private bool IsFarther(ClimbHold Hold, ClimbHold End, Vector3 Way)
        {
            return Vector3.Dot(End.GetMiddle() - Hold.GetMiddle(), Vector3.Normalize(Way)) >= LevelReach * GetMeter();
        }

        // An edge both hands hold at once. Null when there is none.
        private ClimbHold FindLedge(Vector3 Middle, float ReachUp)
        {
            float Meter = GetMeter();
            Vector3 Aside = Relief.GetLeft() * (HandSide * Meter);
            WallGrip LeftGrip = Relief.FindGrip(Middle + Aside, HandReach * Meter, ReachUp);
            WallGrip RightGrip = Relief.FindGrip(Middle - Aside, HandReach * Meter, ReachUp);
            if (LeftGrip == null || RightGrip == null || !ClimbHold.AreLevel(LeftGrip, RightGrip, Meter) || !AreBesideEachOther(LeftGrip, RightGrip))
            {
                return null;
            }

            return new ClimbHold(Relief, LeftGrip, RightGrip, Meter, Character.Animation.Climb.HangingReach, Character.Animation.Climb.SpreadReach, Character.Animation.Climb.OverRise);
        }

        // An edge for each hand of a body spread on the wall there. Null when one has none.
        private ClimbHold FindSpread(Vector3 Place)
        {
            float Meter = GetMeter();
            Vector3 Aside = Relief.GetLeft() * (HandSide * Meter);
            Vector3 Middle = Place + Vector3.UnitZ * (Character.Animation.Climb.SpreadReach * Meter);
            Vector3 Higher = Vector3.UnitZ * (SpreadHand * Meter);
            WallGrip LeftGrip = FindSpreadGrip(Middle + Aside + Higher);
            WallGrip RightGrip = FindSpreadGrip(Middle - Aside - Higher);
            if (LeftGrip == null || RightGrip == null || !AreBesideEachOther(LeftGrip, RightGrip))
            {
                return null;
            }

            return new ClimbHold(Relief, LeftGrip, RightGrip, Meter, Character.Animation.Climb.HangingReach, Character.Animation.Climb.SpreadReach, Character.Animation.Climb.OverRise);
        }

        // A true edge is better than the bump of a rock.
        private WallGrip FindSpreadGrip(Vector3 Point)
        {
            float Meter = GetMeter();
            WallGrip Grip = Relief.FindGrip(Point, HandReach * Meter, SpreadHandReach * Meter);
            if (Grip == null)
            {
                Grip = Relief.FindBump(Point, BumpReach * Meter, BumpReach * Meter);
            }

            return Grip;
        }

        private bool AreBesideEachOther(WallGrip LeftGrip, WallGrip RightGrip)
        {
            Vector3 Between = LeftGrip.Place - RightGrip.Place;
            return Vector3.Dot(Between, Relief.GetLeft()) >= NarrowestHands * GetMeter() && Math.Abs(Vector3.Dot(Between, Relief.Normal)) <= LevelDepth * GetMeter();
        }

        // Nothing sticks out of the wall where the chest and the legs of the body would be, and nothing solid is there.
        private bool HasRoom(ClimbHold Hold)
        {
            float Meter = GetMeter();
            float EdgeOut = Vector3.Dot(Hold.Place - Hold.Relief.Place, Hold.Relief.Normal) - ClimbHold.WallWay * Meter;
            float WaistZ = Hold.Place.Z + MiddleFace * Meter;
            float HandZ = Math.Min(Hold.LeftGrip.Place.Z, Hold.RightGrip.Place.Z);
            if (Hold.Relief.GetFarthest(Hold.Place, OverSideRoom * Meter, WaistZ, HandZ) > EdgeOut + ChestRoom * Meter
                || Hold.Relief.GetFarthest(Hold.Place, OverSideRoom * Meter, Hold.Place.Z, WaistZ) > EdgeOut + LegRoom * Meter)
            {
                return false;
            }

            return Character.Movement.Physics.HasRoomAt(Character, GetClearPlace(Hold.Place, Hold.Relief.Normal));
        }

        // Where the solid body is while it is drawn there: as close to the solid wall as it can be.
        public Vector3 GetClearPlace(Vector3 DrawnPlace, Vector3 Normal)
        {
            float Meter = GetMeter();
            float LongestWay = CatchWay * Meter;
            float Closest = PhysicsManager.CharacterRadius + WallGap;
            Vector3 Offset = DrawnPlace + Normal * LongestWay - Character.Position;
            float FaceDistance;
            Vector3 FaceNormal;
            if (!Character.Movement.Physics.GetFaceAhead(Character, Offset, Offset.Z + LowFace * Meter, Offset.Z + HighFace * Meter, -Normal, LongestWay + Closest, out FaceDistance, out FaceNormal))
            {
                return DrawnPlace;
            }

            return DrawnPlace + Normal * Math.Max(0f, LongestWay - FaceDistance + Closest);
        }

        // The nearest face of what is solid that way, from the waist to the hands of a body that hangs there.
        private bool GetWall(Vector3 BodyPlace, Vector3 Direction, float LongestWay, out Vector3 FacePlace, out Vector3 Normal)
        {
            float Meter = GetMeter();
            Vector3 Offset = BodyPlace - Character.Position;
            float FaceDistance;
            bool HasFace = Character.Movement.Physics.GetFaceAhead(Character, Offset, Offset.Z + MiddleFace * Meter, Offset.Z + Character.Animation.Climb.HangingReach * Meter, Direction, LongestWay,
                out FaceDistance, out Normal);
            FacePlace = BodyPlace + Direction * FaceDistance;
            return HasFace;
        }

        // Place: on the wall, as low as the feet of the body that looks at it.
        private void LookAtWall(Vector3 Place, Vector3 Normal)
        {
            float Meter = GetMeter();
            if (Relief != null && Vector3.Dot(Relief.Normal, Normal) > .999f && Math.Abs(Vector3.Dot(Place - Relief.Place, Normal)) < ClimbHold.WallWay * 2f * Meter
                && Relief.Covers(Place, SideStride * 2f * Meter, HighestLook * Meter, LowestLook * Meter))
            {
                return;
            }

            Relief = new WallRelief(Character, Place - Vector3.UnitZ * (.5f * Meter), Normal);
        }
    }
}
