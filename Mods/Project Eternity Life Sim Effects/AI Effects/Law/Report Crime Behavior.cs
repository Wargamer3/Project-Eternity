using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Someone who saw a crime goes to tell the nearest guard on duty, or the people of the village hall, or a neighbor.
    /// </summary>
    public sealed class ReportCrimeBehavior : LifeSimBehavior
    {
        private const string ReportGoalName = "Report";
        private const string ReportBehaviorName = "Report Crime";
        // How far from the guard, or in front of the door, the witness stops.
        private const float TellDistance = 44f;
        private const float TellReach = 70f;
        // Above a shift and what they agreed to.
        private const int ReportWeight = 400;

        private string _Lines = string.Empty;

        public ReportCrimeBehavior()
            : base(ReportGoalName, ReportBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            ReportCrimeBehavior Clone = new ReportCrimeBehavior();
            CopyTo(Clone);
            Clone._Lines = _Lines;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_Lines);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _Lines = BR.ReadString();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Witness = Params.Owner;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            MapInfo PlaceChunk;
            Vector3 Place;
            if (!GetTellingPlace(Witness, out PlaceChunk, out Place))
            {
                ListStep.Add(new TellCrimeStep(Witness, _Lines));
                return ListStep;
            }

            if (!IsClose(Witness, PlaceChunk, Place))
            {
                List<AutomatedAction> ListTravel = new List<AutomatedAction>();
                if (CharacterJourney.AppendTravelSteps(Witness, PlaceChunk, Place, ListTravel, null, null, false))
                {
                    foreach (AutomatedAction TravelStep in ListTravel)
                    {
                        TravelStep.Hurry();
                    }

                    ListStep.AddRange(ListTravel);
                }
            }

            ListStep.Add(new TellCrimeStep(Witness, _Lines));
            return StanceSequence.Splice(Witness.Movement.CurrentPose, ListStep);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            TownPerson Witness = WorkSchedule.GetPerson(Params.Owner);
            if (Witness != null && TownLife.Book.Crimes.HasReport(Witness.Id))
            {
                EligibilityWeight = ReportWeight;
            }
        }

        private static bool IsClose(PlayerCharacter Witness, MapInfo PlaceChunk, Vector3 Place)
        {
            Vector3 Here = ChunkOrigin.Rebase(Witness.Position, Witness.SharedMapContex.CurrentMapInfo, PlaceChunk);
            return Vector2.Distance(new Vector2(Here.X, Here.Y), new Vector2(Place.X, Place.Y)) <= TellReach;
        }

        // Where the witness stands to tell. False when there is nobody to go to.
        private static bool GetTellingPlace(PlayerCharacter Witness, out MapInfo PlaceChunk, out Vector3 Place)
        {
            PlaceChunk = null;
            Place = Vector3.Zero;
            PlayerCharacter Guard = LawPlaces.GetNearestGuard(Witness);
            if (Guard != null)
            {
                PlaceChunk = Guard.SharedMapContex.CurrentMapInfo;
                Vector3 FromGuard = ChunkOrigin.Rebase(Witness.Position, Witness.SharedMapContex.CurrentMapInfo, PlaceChunk) - Guard.Position;
                FromGuard.Z = 0f;
                Place = Guard.Position;
                if (FromGuard.LengthSquared() > 1f)
                {
                    Place += Vector3.Normalize(FromGuard) * TellDistance;
                }

                return true;
            }

            BuildingZone Hall = LawPlaces.GetNearestHall(Witness);
            if (Hall == null)
            {
                return false;
            }

            Vector2 Outward = Vector2.Normalize(new Vector2(Hall.Door.X, Hall.Door.Y));
            float WorldX = Convert.ToSingle(Hall.OriginX) + Hall.Door.X + Outward.X * TellDistance;
            float WorldY = Convert.ToSingle(Hall.OriginY) + Hall.Door.Y + Outward.Y * TellDistance;
            PlaceChunk = ChunkCross.At(WorldX, WorldY);
            if (PlaceChunk == null || PlaceChunk.Heights == null)
            {
                return false;
            }

            Vector3 Corner = ChunkOrigin.Shift(PlaceChunk);
            Place = new Vector3(WorldX - Corner.X, WorldY - Corner.Z, HeightField.Stand(PlaceChunk, WorldX - Corner.X, WorldY - Corner.Z));
            return true;
        }

        #region Properties

        [Category("Report")]
        [Description("What the witness says to whoever hears them out, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string Lines
        {
            get
            {
                return _Lines;
            }

            set
            {
                _Lines = value;
            }
        }

        #endregion
    }
}
