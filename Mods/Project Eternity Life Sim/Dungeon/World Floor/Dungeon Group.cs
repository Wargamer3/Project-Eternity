using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The characters a player takes through a dungeon. They change floors together, and the others follow the one the player leads.
    public sealed class DungeonGroup
    {
        // How often the followers look where the leader went, in seconds.
        const double LookInterval = 0.25d;
        // How often a creature that is away from its place is sent back, in seconds.
        const double StrayInterval = 2d;
        // How long the group lies defeated before it is brought back outside, in seconds.
        const double DefeatDelay = 3d;
        // The followers walk in line, one cell behind the other, and set off again once the leader is this much further.
        const float FollowSlack = DungeonKit.CellSize;

        public readonly DungeonRun Run;
        public DungeonPlace Place { get; private set; }
        readonly NavMapGameManager Manager;
        readonly PlaySession Session;
        readonly List<DungeonMember> ListMember;
        // The locks the group was told about.
        readonly HashSet<DungeonLock> SetKnownLock;
        double LookDelay;
        double StrayDelay;
        double DefeatedTime;

        public DungeonGroup(NavMapGameManager Manager, PlaySession Session, DungeonRun Run)
        {
            this.Manager = Manager;
            this.Session = Session;
            this.Run = Run;
            ListMember = new List<DungeonMember>();
            SetKnownLock = new HashSet<DungeonLock>();
        }

        // The character comes along, and goes back to where it stands now afterwards.
        public void Join(PlayerCharacter Body)
        {
            float WorldX;
            float WorldY;
            RideGuide.WorldOf(Body, out WorldX, out WorldY);
            ListMember.Add(new DungeonMember(Body, new Vector3(WorldX, WorldY, Body.Position.Z), null));
        }

        public bool Contains(PlayerCharacter Body)
        {
            foreach (DungeonMember GroupMember in ListMember)
            {
                if (GroupMember.Body == Body)
                {
                    return true;
                }
            }

            return false;
        }

        // Takes the stairs of the floor the group is on, everyone together.
        public void TakeStairs(DungeonStairs.Destinations Destination)
        {
            DungeonFloor NextFloor;
            switch (Destination)
            {
                case DungeonStairs.Destinations.FloorAbove:
                    NextFloor = Run.Visit(Place.Floor.Index - 1);
                    EnterFloor(NextFloor, NextFloor.At(NextFloor.DownX, NextFloor.DownY));
                    break;

                case DungeonStairs.Destinations.FloorBelow:
                    NextFloor = Run.Visit(Place.Floor.Index + 1);
                    EnterFloor(NextFloor, NextFloor.At(NextFloor.UpX, NextFloor.UpY));
                    break;

                default:
                    GoOutside();
                    break;
            }
        }

        // Brings everyone to the floor, around the stairs of the cell.
        public void EnterFloor(DungeonFloor Floor, DungeonCell StairCell)
        {
            if (Place != null)
            {
                WorldStream.DungeonPlaces.PickUpWeapons(Place, GetLeader());
            }

            if (DungeonPopulation.IsNeeded(Floor))
            {
                DungeonPopulation Population = new DungeonPopulation(Run, Floor, GetAverageLevel(), CountVisitors());
                Population.Populate();
            }

            foreach (DungeonLock FloorLock in Floor.ListLock)
            {
                FloorLock.Level = Math.Max(FloorLock.Level, GetAverageLevel());
            }

            Floor.OpenAround(StairCell);
            Place = WorldStream.DungeonPlaces.GetPlaceFor(Manager, Floor);
            foreach (DungeonMember GroupMember in ListMember)
            {
                GroupMember.HasStandPoint = false;
                GroupMember.Body.Logs.AddLog("Entered dungeon floor " + (Floor.Index + 1) + ".");
            }

            List<PlayerCharacter> ListTraveler = GetTravelers();
            List<Vector3> ListArrivalPoint = Place.GetArrivalPoints(StairCell, ListTraveler.Count);
            for (int T = 0; T < ListTraveler.Count; T++)
            {
                WorldTravel.StandAt(Manager, ListTraveler[T], ListArrivalPoint[T]);
            }
        }

        // Brings everyone back to where they came from. The captives the group freed go home.
        public void GoOutside()
        {
            WorldStream.DungeonPlaces.PickUpWeapons(Place, GetLeader());
            Place = null;
            foreach (DungeonMember GroupMember in ListMember)
            {
                if (GroupMember.FreedCaptive != null)
                {
                    SendHome(GroupMember);
                }
                else
                {
                    WorldTravel.TravelTo(Manager, GroupMember.Body, GroupMember.ReturnPoint);
                    GroupMember.Body.AI.ApplyDungeonHygieneCost();
                    GroupMember.Body.Logs.AddLog("Left the dungeon.");
                }
            }

            ListMember.Clear();
            DungeonPay.CashOut(Manager.Home);
        }

        public void OpenChest(FurnitureItem Chest, PlayerCharacter Opener)
        {
            // Someone else of the group may have opened it in the meantime.
            if (Place.IsChestClosed(Chest))
            {
                Opener.Logs.AddLog(Place.OpenChest(Chest, Manager.Home, Opener));
            }
        }

        // One drinks, and the water heals them all. Then there is none left for a while.
        public void DrinkWater(FurnitureItem Fountain, PlayerCharacter Drinker)
        {
            if (!Place.HasWater(Fountain))
            {
                return;
            }

            Place.EmptyFountain(Fountain, Manager.Clock.HoursPassed);
            foreach (DungeonMember HealedMember in ListMember)
            {
                HealedMember.Body.HealthRecovery.RecoverFully();
            }

            Drinker.Logs.AddLog("The water heals the whole group. The fountain needs some hours to fill again.");
        }

        // One of the keys found on the floor stays in the lock.
        public void UnlockGate(FurnitureItem Gate, PlayerCharacter Opener)
        {
            DungeonLock GateLock = Place.GetLock(Gate);
            if (!GateLock.IsOpen && Place.Floor.KeyCount > 0)
            {
                Place.Floor.KeyCount--;
                Place.OpenLock(GateLock);
                Opener.Logs.AddLog(Opener.Name + " turns the key, and the gate goes up.");
            }
        }

        public void PickGateLock(FurnitureItem Gate, PlayerCharacter Picker)
        {
            DungeonLock GateLock = Place.GetLock(Gate);
            if (GateLock.IsOpen || !DungeonLockRules.CanPick(Picker, GateLock))
            {
                return;
            }

            DungeonLockRules.WorkOnLock(Picker, GateLock);
            if (DungeonLockRules.IsPicked(GateLock))
            {
                Place.OpenLock(GateLock);
            }
        }

        public void PickLockByMagic(DungeonLock GateLock, PlayerCharacter SpellUser)
        {
            SpellUser.Logs.AddLog(DungeonLockRules.PickByMagic(SpellUser, GateLock));
            if (DungeonLockRules.IsPicked(GateLock))
            {
                Place.OpenLock(GateLock);
            }
        }

        // It makes a noise, whether the gate gives in or not.
        public void LiftGate(FurnitureItem Gate, PlayerCharacter Lifter)
        {
            DungeonLock GateLock = Place.GetLock(Gate);
            if (GateLock.IsOpen)
            {
                return;
            }

            string Outcome = " shakes the gate, but it holds. The noise goes far.";
            if (DungeonLockRules.Lift(Lifter, GateLock))
            {
                Place.OpenLock(GateLock);
                Outcome = " forces the gate up. The noise goes far.";
            }

            Lifter.Logs.AddLog(Lifter.Name + Outcome);
            Place.Dwellers.HearNoise(Place, Lifter);
        }

        // The captive joins the household and follows the group until it leaves the dungeon.
        public void Free(PlayerCharacter Captive, PlayerCharacter Saver)
        {
            DungeonSpawn FreedSpawn = Place.Dwellers.Release(Captive);
            bool SentHome;
            Rescue.Free(Run.Party, FreedSpawn, Saver, out SentHome);
            Run.Party.Find(FreedSpawn.Name).Name = Captive.Name;
            Captive.AI.AIControlled = true;
            Captive.AI.SeedBelief();
            ListMember.Add(new DungeonMember(Captive, Vector3.Zero, FreedSpawn));
            Saver.Logs.AddLog("Freed " + Captive.Name + ", who follows you out of the dungeon and joins the household.");
            if (TownLife.Game.HasCrimes)
            {
                TownFavors.NoteRescue(Saver);
            }
        }

        public void Update(double ElapsedSeconds)
        {
            ReleaseAbsentMembers();
            if (Place == null)
            {
                return;
            }

            Place.Update(ElapsedSeconds);
            Place.CatchFallen(Manager, GetTravelers());
            if (IsDefeated())
            {
                DefeatedTime += ElapsedSeconds;
                if (DefeatedTime >= DefeatDelay)
                {
                    CarryOutside();
                }

                return;
            }

            DefeatedTime = 0d;
            StrayDelay -= ElapsedSeconds;
            if (StrayDelay <= 0d)
            {
                StrayDelay = StrayInterval;
                Place.Dwellers.SendOneHome(Place, GetBodies());
            }

            LookDelay -= ElapsedSeconds;
            if (LookDelay <= 0d)
            {
                LookDelay = LookInterval;
                Place.Dwellers.CollectPurses(Manager.Home, GetLeader());
                NoticeGate(GetLeader());
                Place.FillFountains(Manager.Clock.HoursPassed);
                FollowLeader();
            }
        }

        // The members, then the creatures that follow them.
        List<PlayerCharacter> GetTravelers()
        {
            List<PlayerCharacter> ListTraveler = GetBodies();
            foreach (DungeonMember GroupMember in ListMember)
            {
                ListTraveler.AddRange(GroupMember.Body.Companions.GetCreaturesInWorld());
            }

            return ListTraveler;
        }

        List<PlayerCharacter> GetBodies()
        {
            List<PlayerCharacter> ListBody = new List<PlayerCharacter>();
            foreach (DungeonMember GroupMember in ListMember)
            {
                ListBody.Add(GroupMember.Body);
            }

            return ListBody;
        }

        // Once for each lock.
        void NoticeGate(PlayerCharacter Leader)
        {
            DungeonLock ClosedLock = Place.GetClosedLockNear(ArenaGround.GetWorldPosition(Leader));
            if (ClosedLock != null && SetKnownLock.Add(ClosedLock))
            {
                Leader.Logs.AddLog(Place.DescribeKeys());
            }
        }

        // Someone who left the floor another way than by its stairs, as by a teleportation, is no longer in the group. With nobody left to
        // follow, the freed captives go home.
        void ReleaseAbsentMembers()
        {
            bool HasLeader = false;
            for (int M = ListMember.Count - 1; M >= 0; M--)
            {
                if (WorldStream.DungeonPlaces.GetPlaceOf(ListMember[M].Body) != Place)
                {
                    ListMember.RemoveAt(M);
                }
                else if (ListMember[M].FreedCaptive == null)
                {
                    HasLeader = true;
                }
            }

            if (!HasLeader)
            {
                foreach (DungeonMember LostMember in ListMember)
                {
                    SendHome(LostMember);
                }

                ListMember.Clear();
                Place = null;
            }
        }

        bool IsDefeated()
        {
            foreach (DungeonMember GroupMember in ListMember)
            {
                if (GroupMember.FreedCaptive == null && (!GroupMember.Body.Combat.Incapacitated || GroupMember.Body.Combat.CombatEncounter != null))
                {
                    return false;
                }
            }

            return true;
        }

        // The defeated wake up outside, with everything they carried.
        void CarryOutside()
        {
            foreach (DungeonMember GroupMember in ListMember)
            {
                if (GroupMember.FreedCaptive == null)
                {
                    DungeonRecovery.Recover(GroupMember.Body);
                }
            }

            GoOutside();
            Session.PracticeNote = PlaySession.DefeatNote;
        }

        // Those who came in, without the captives they freed.
        int CountVisitors()
        {
            int VisitorCount = 0;
            foreach (DungeonMember GroupMember in ListMember)
            {
                if (GroupMember.FreedCaptive == null)
                {
                    VisitorCount++;
                }
            }

            return VisitorCount;
        }

        int GetAverageLevel()
        {
            float LevelSum = 0f;
            foreach (DungeonMember GroupMember in ListMember)
            {
                if (GroupMember.FreedCaptive == null)
                {
                    LevelSum += GroupMember.Body.Level;
                }
            }

            return Convert.ToInt32(MathF.Round(LevelSum / CountVisitors()));
        }

        // The one the player plays now, or else the first who can still walk.
        PlayerCharacter GetLeader()
        {
            PlayerCharacter Leader = null;
            foreach (DungeonMember GroupMember in ListMember)
            {
                if (GroupMember.FreedCaptive != null)
                {
                    continue;
                }

                if (GroupMember.Body == Session.InformationCharacter)
                {
                    return GroupMember.Body;
                }

                if (Leader == null || (Leader.Combat.Incapacitated && !GroupMember.Body.Combat.Incapacitated))
                {
                    Leader = GroupMember.Body;
                }
            }

            return Leader;
        }

        void FollowLeader()
        {
            PlayerCharacter Leader = GetLeader();
            float Distance = DungeonKit.CellSize;
            foreach (DungeonMember GroupMember in ListMember)
            {
                GroupMember.HasStandPoint = false;
                if (GroupMember.Body == Leader || GroupMember.Body.Combat.Incapacitated || GroupMember.Body.Combat.CombatEncounter != null)
                {
                    continue;
                }

                PlaceBehind(GroupMember, Leader, Distance);
                Distance += DungeonKit.CellSize;
                if (GroupMember.Body.AI.AIControlled && GroupMember.Body.Orders.TopObjective() == null)
                {
                    AIObjective FollowOrder = new AIObjective();
                    FollowOrder.ChosenBehavior = new DungeonFollowOrder(GroupMember);
                    FollowOrder.GoalName = FollowOrder.ChosenBehavior.GoalName;
                    FollowOrder.IsStandingOrder = true;
                    // Nobody wanders off to eat or to sleep in a dungeon.
                    FollowOrder.Urgency = int.MaxValue;
                    GroupMember.Body.Orders.CommitBottom(FollowOrder);
                }
            }
        }

        // The follower's place is on its own way to the leader, the distance before its end. It has none while it is near enough.
        void PlaceBehind(DungeonMember Follower, PlayerCharacter Leader, float Distance)
        {
            List<Vector3> ListWay = Place.GetWay(ArenaGround.GetWorldPosition(Follower.Body), ArenaGround.GetWorldPosition(Leader));
            float Length = 0f;
            for (int W = 1; W < ListWay.Count; W++)
            {
                Length += Vector3.Distance(ListWay[W - 1], ListWay[W]);
            }

            float Walked = Length - Distance;
            if (Walked <= FollowSlack)
            {
                return;
            }

            for (int W = 1; W < ListWay.Count && !Follower.HasStandPoint; W++)
            {
                float Stretch = Vector3.Distance(ListWay[W - 1], ListWay[W]);
                if (Walked <= Stretch)
                {
                    Follower.StandPoint = Vector3.Lerp(ListWay[W - 1], ListWay[W], Walked / Stretch);
                    Follower.HasStandPoint = true;
                }

                Walked -= Stretch;
            }
        }

        void SendHome(DungeonMember FreedMember)
        {
            Run.Party.Find(FreedMember.FreedCaptive.Name).InParty = false;
            FreedMember.Body.Orders.EndAllOrders();
            FreedMember.Body.Movement.ResidentChunk.Drop(FreedMember.Body);
        }
    }
}
