using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// During the day, a resident with nothing better to do walks to the door of a building of the town, stays there a moment, then goes to another.
    /// </summary>
    public class StrollBehavior : LifeSimBehavior
    {
        private const string StrollGoalName = "Stroll";
        private const string StrollBehaviorName = "Stroll In Town";
        // How far in front of a door the resident stops, so the others can still go through it, and how much farther or to a side, so two residents don't stop
        // at the same spot.
        private const float DoorstepDistance = 44f;
        private const int DoorstepSpread = 40;
        // How many places on the way back are looked at, from the farthest to the nearest.
        private const int WayBackParts = 8;

        private int _LongestWalk = 60;
        private int _ShortestStay = 10;
        private int _LongestStay = 40;
        private float _FirstHour = 7f;
        private float _LastHour = 21f;

        public StrollBehavior()
            : this(StrollGoalName, StrollBehaviorName)
        {
            // Anything else the resident can do interrupts it.
            Urgency = -CharacterAI.ShortTermUrgencyMargin;
        }

        protected StrollBehavior(string GoalName, string BehaviorName)
            : base(GoalName, BehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            StrollBehavior Clone = new StrollBehavior();
            CopyStroll(Clone);
            return Clone;
        }

        protected void CopyStroll(StrollBehavior Clone)
        {
            CopyTo(Clone);
            Clone._LongestWalk = _LongestWalk;
            Clone._ShortestStay = _ShortestStay;
            Clone._LongestStay = _LongestStay;
            Clone._FirstHour = _FirstHour;
            Clone._LastHour = _LastHour;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_LongestWalk);
            BW.Write(_ShortestStay);
            BW.Write(_LongestStay);
            BW.Write(_FirstHour);
            BW.Write(_LastHour);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _LongestWalk = BR.ReadInt32();
            _ShortestStay = BR.ReadInt32();
            _LongestStay = BR.ReadInt32();
            _FirstHour = BR.ReadSingle();
            _LastHour = BR.ReadSingle();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Stroller = Params.Owner;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            List<BuildingZone> ListBuilding = GetBuildingsInReach(Stroller);
            if (ListBuilding.Count > 0)
            {
                AppendWalk(Stroller, ListBuilding[RandomHelper.Next(ListBuilding.Count)], ListStep);
            }
            else
            {
                AppendWayBack(Stroller, ListStep);
            }

            ListStep.Add(new WaitAction(Stroller, _ShortestStay + RandomHelper.Next(Math.Max(1, _LongestStay - _ShortestStay))));
            return StanceSequence.Splice(Stroller.Movement.CurrentPose, ListStep);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            TownPerson Resident = WorkSchedule.GetPerson(Params.Owner);
            double Hour = WorkSchedule.GetHour(Params.Owner);
            if (Resident != null && Resident.Town >= 0 && !Resident.Traveling && Hour >= _FirstHour && Hour < _LastHour)
            {
                EligibilityWeight = 1;
            }
        }

        // The buildings of the resident's town that have a door, no farther than the longest walk.
        private List<BuildingZone> GetBuildingsInReach(PlayerCharacter Stroller)
        {
            List<BuildingZone> ListBuilding = new List<BuildingZone>();
            TownPerson Resident = WorkSchedule.GetPerson(Stroller);
            Vector3 Corner = ChunkOrigin.Shift(Stroller.SharedMapContex.CurrentMapInfo);
            Vector2 Here = new Vector2(Stroller.Position.X + Corner.X, Stroller.Position.Y + Corner.Z);
            foreach (BuildingZone ActiveBuilding in WorldStream.Lots.Lots)
            {
                Vector2 Building = new Vector2(Convert.ToSingle(ActiveBuilding.OriginX), Convert.ToSingle(ActiveBuilding.OriginY));
                if (ActiveBuilding.Town == Resident.Town && ActiveBuilding.Door != Vector3.Zero && Vector2.Distance(Here, Building) <= _LongestWalk * PracticeMath.UnitsPerMeter)
                {
                    ListBuilding.Add(ActiveBuilding);
                }
            }

            return ListBuilding;
        }

        private void AppendWalk(PlayerCharacter Stroller, BuildingZone Building, List<AutomatedAction> ListStep)
        {
            Vector2 Door = new Vector2(Building.Door.X, Building.Door.Y);
            Vector2 Outward = Vector2.Normalize(Door);
            Vector2 Sideways = new Vector2(-Outward.Y, Outward.X);
            Vector2 Doorstep = Door + Outward * (DoorstepDistance + RandomHelper.Next(DoorstepSpread)) + Sideways * (RandomHelper.Next(DoorstepSpread * 2) - DoorstepSpread);
            AppendWalkTo(Stroller, new Vector2(Convert.ToSingle(Building.OriginX), Convert.ToSingle(Building.OriginY)) + Doorstep, ListStep);
        }

        // Too far from their town to stroll in it: they go back toward it, as far as the world is open around them.
        private static void AppendWayBack(PlayerCharacter Stroller, List<AutomatedAction> ListStep)
        {
            TownPerson Resident = WorkSchedule.GetPerson(Stroller);
            if (Resident.Town < 0)
            {
                return;
            }

            TownRecord HomeTown = TownLife.Book.Towns[Resident.Town];
            Vector3 Corner = ChunkOrigin.Shift(Stroller.SharedMapContex.CurrentMapInfo);
            Vector2 Here = new Vector2(Stroller.Position.X + Corner.X, Stroller.Position.Y + Corner.Z);
            Vector2 WayBack = new Vector2(HomeTown.X, HomeTown.Z) - Here;
            for (int P = WayBackParts; P > 0 && ListStep.Count == 0; P--)
            {
                AppendWalkTo(Stroller, Here + WayBack * P / WayBackParts, ListStep);
            }
        }

        // Place: in the world, seen from above.
        private static void AppendWalkTo(PlayerCharacter Stroller, Vector2 Place, List<AutomatedAction> ListStep)
        {
            MapInfo PlaceChunk = ChunkCross.At(Place.X, Place.Y);
            if (PlaceChunk == null || PlaceChunk.Heights == null)
            {
                return;
            }

            Vector3 Corner = ChunkOrigin.Shift(PlaceChunk);
            float LocalX = Place.X - Corner.X;
            float LocalY = Place.Y - Corner.Z;
            Vector3 Destination = new Vector3(LocalX, LocalY, HeightField.Stand(PlaceChunk, LocalX, LocalY));
            List<AutomatedAction> ListWalk = new List<AutomatedAction>();
            if (CharacterJourney.AppendTravelSteps(Stroller, PlaceChunk, Destination, ListWalk, null, null, false))
            {
                ListStep.AddRange(ListWalk);
            }
        }

        #region Properties

        [Category("Behavior")]
        [Description("How far, in meters, the buildings the resident goes to can be.")]
        [DefaultValue(60)]
        public int LongestWalk
        {
            get
            {
                return _LongestWalk;
            }

            set
            {
                _LongestWalk = value;
            }
        }

        [Category("Behavior")]
        [Description("The fewest seconds the resident stays at a door before it goes on.")]
        [DefaultValue(10)]
        public int ShortestStay
        {
            get
            {
                return _ShortestStay;
            }

            set
            {
                _ShortestStay = value;
            }
        }

        [Category("Behavior")]
        [Description("The most seconds the resident stays at a door before it goes on.")]
        [DefaultValue(40)]
        public int LongestStay
        {
            get
            {
                return _LongestStay;
            }

            set
            {
                _LongestStay = value;
            }
        }

        [Category("Behavior")]
        [Description("The hour of the day the strolls begin.")]
        [DefaultValue(7f)]
        public float FirstHour
        {
            get
            {
                return _FirstHour;
            }

            set
            {
                _FirstHour = value;
            }
        }

        [Category("Behavior")]
        [Description("The hour of the day the strolls end.")]
        [DefaultValue(21f)]
        public float LastHour
        {
            get
            {
                return _LastHour;
            }

            set
            {
                _LastHour = value;
            }
        }

        #endregion
    }
}
