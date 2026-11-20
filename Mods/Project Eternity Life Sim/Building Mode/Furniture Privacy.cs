using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class FurniturePrivacy
    {
        internal static bool HasPrivateUsers(MapInfo Chunk)
        {
            return Chunk != null && (Chunk.PrivateFurnitureUsers.Count > 0 || (Chunk.Structures != null && Chunk.Structures.PrivateFurnitureUseCount > 0));
        }

        public static bool IsToilet(string Name)
        {
            return Name == "Toilet" || Name == "Cheap Toilet" || Name == "Bathroom Toilet" || Name == "Bathroom Toilet 2";
        }

        public static bool IsPrivate(string Name)
        {
            return IsToilet(Name) || Name == "Shower" || Name == "Shower Stall" || Name == "Bathtub" || Name == "Bathroom Tub";
        }

        public static bool IsWashFixture(string Name)
        {
            return (IsPrivate(Name) && !IsToilet(Name)) || Name == "Sink" || Name == "Bathroom Sink" || Name == "Kitchen Sink";
        }

        public static LifeSimStep BlockingUse(PlayerCharacter Who, MapInfo Chunk, Vector3 Point)
        {
            if (Who == null || Chunk == null)
            {
                return null;
            }

            if (!HasPrivateUsers(Chunk))
            {
                return null;
            }

            LifeSimStep Found = BlockingUse(Who, Chunk, Point, Chunk.PrivateFurnitureUsers);
            if (Found != null || Chunk.Structures == null)
            {
                return Found;
            }

            Vector2 Origin = StructureWorld.OriginOf(Chunk);
            List<Structure> ListNearby = new List<Structure>();
            Chunk.Structures.Overlapping(Origin.X + Point.X, Origin.Y + Point.Y, Origin.X + Point.X, Origin.Y + Point.Y, ListNearby);
            foreach (Structure ActiveStructure in ListNearby)
            {
                Found = BlockingUse(Who, Chunk, Point, ActiveStructure.PrivateFurnitureUsers);
                if (Found != null)
                {
                    return Found;
                }
            }

            return null;
        }

        static LifeSimStep BlockingUse(PlayerCharacter Who, MapInfo Chunk, Vector3 Point, List<LifeSimStep> Users)
        {
            for (int U = Users.Count - 1; U >= 0; U--)
            {
                LifeSimStep ActiveUse = Users[U];
                if (!ActiveUse.ReservationCurrent || !ActiveUse.UsingFurniture)
                {
                    ActiveUse.ReleaseReservation();
                    continue;
                }

                if (ActiveUse.Owner != Who && !FurnitureUse.Lovers(Who, ActiveUse.Owner) && ActiveUse.PrivacyContains(Chunk, Point))
                {
                    MapInfo Here;

                    if (Who.SharedMapContex != null)
                    {
                        Here = Who.SharedMapContex.CurrentMapInfo;
                    }
                    else
                    {
                        Here = null;
                    }
                    Vector3 UserPosition = ChunkOrigin.Rebase(ActiveUse.Owner.Position, ActiveUse.Owner.SharedMapContex.CurrentMapInfo, Here);
                    if (ActiveUse.PrivacyContains(Here, Who.Position) || Vector3.DistanceSquared(Who.Position, UserPosition) <= Who.PerceptionRadius * Who.PerceptionRadius)
                    {
                        return ActiveUse;
                    }
                }
            }

            return null;
        }
    }

    public partial class PlayerCharacter
    {
        double PrivacyRetry;

        bool RespectFurniturePrivacy(AIObjective Objective, GameTime Time)
        {
            if ((Objective != null && Objective.GoalName == "Privacy"))
            {
                return true;
            }

            PrivacyRetry -= Time.ElapsedGameTime.TotalSeconds;
            if (PrivacyRetry > 0d)
            {
                return true;
            }

            PrivacyRetry = PerceptionIntervalSeconds;
            MapInfo Here;

            if (SharedMapContex != null)
            {
                Here = SharedMapContex.CurrentMapInfo;
            }
            else
            {
                Here = null;
            }
            bool PrivateUse = FurniturePrivacy.HasPrivateUsers(Here);
            if (!PrivateUse && Objective != null)
            {
                foreach (AutomatedAction ActiveAction in Objective.ListRemainingStep)
                {
                    if (ActiveAction is LifeSimStep ActiveStep && FurniturePrivacy.HasPrivateUsers(ActiveStep.FurnitureTargetChunk))
                    {
                        PrivateUse = true;
                        break;
                    }
                }
            }

            if (!PrivateUse)
            {
                return true;
            }

            LifeSimStep Blocker = FurniturePrivacy.BlockingUse(this, Here, Position);
            if (Blocker == null && Objective != null)
            {
                foreach (AutomatedAction ActiveAction in Objective.ListRemainingStep)
                {
                    if (ActiveAction is LifeSimStep ActiveUse && ActiveUse.FurnitureTarget != null)
                    {
                        Blocker = FurniturePrivacy.BlockingUse(this, ActiveUse.FurnitureTargetChunk, ActiveUse.FurnitureUsePosition);
                    }
                    else if (ActiveAction is FollowPath ActivePath)
                    {
                        Vector3 From = Position;
                        for (int S = ActivePath.SegmentIndex; S < ActivePath.Segments.Count && Blocker == null; S++)
                        {
                            int First;
                            if (S == ActivePath.SegmentIndex && ActivePath.Active is GroundController Ground)
                            {
                                First = Ground.WaypointIndex;
                            }
                            else
                            {
                                First = 0;
                            }
                            List<Vector3> ListLine = ActivePath.Segments[S].Polyline;
                            for (int L = First; L < ListLine.Count && Blocker == null; L++)
                            {
                                Vector3 ActivePoint = ListLine[L];
                                Vector3 To;
                                if (ActivePath.Frame == null)
                                {
                                    To = ActivePoint;
                                }
                                else
                                {
                                    To = ChunkOrigin.Rebase(ActivePoint, ActivePath.Frame, Here);
                                }
                                int Samples = Math.Max(1, (int)Math.Ceiling(Vector3.Distance(From, To) / 16f));
                                for (int I = 1; I <= Samples && Blocker == null; I++)
                                {
                                    Blocker = FurniturePrivacy.BlockingUse(this, Here, Vector3.Lerp(From, To, (float)I / Samples));
                                }

                                From = To;
                            }
                        }
                    }

                    if (Blocker != null)
                    {
                        break;
                    }
                }
            }

            if (Blocker == null)
            {
                return true;
            }

            RefusePrivateRoom(Blocker);
            return false;
        }

        internal void RefusePrivateRoom(LifeSimStep Blocker)
        {
            Logs.AddLog("Refused: " + Blocker.Owner.Name + " needs bathroom privacy.");
            PopTopObjective();
            List<AutomatedAction> ListSteps = new List<AutomatedAction> { new RefuseAction(this) };
            FollowPath Exit = Blocker.ExitRoom(this);
            if (Exit != null)
            {
                ListSteps.Add(Exit);
            }

            AIObjective Privacy = new AIObjective
            {
                GoalName = "Privacy", HasFixedPlan = true, IsPlayerOrder = true, ListRemainingStep = ListSteps,
            };
            PushShortTerm(Privacy);
            ListCurrentAIObjectiveStep = ListSteps;
            ListSteps[0].OnStarted();
        }
    }

    public class RefuseAction : LifeSimStep
    {
        public RefuseAction(PlayerCharacter Owner)
            : base("Refuse", Owner, 3d)
        {
        }

        public override void OnStarted()
        {
            Owner.PlayClip("Refuse");
            if (Owner.BodyModel != null && Owner.BodyModel.ActiveAnimationName == "Refuse")
            {
                Owner.BodyModel.IsLooping = false;
                Owner.BodyModel.SetAnimationSeconds(0d);
            }
        }

        protected override void OnFinished()
        {
            FinishRefusalAnimation();
        }

        public override void OnCancel()
        {
            base.OnCancel();
            FinishRefusalAnimation();
        }

        private void FinishRefusalAnimation()
        {
            if (Owner.BodyModel != null && Owner.BodyModel.ActiveAnimationName == "Refuse")
            {
                Owner.BodyModel.IsLooping = true;
                Owner.PlayClip("Idle");
            }
        }

        protected override AutomatedAction Copy()
        {
            return new RefuseAction(Owner);
        }
    }
}
