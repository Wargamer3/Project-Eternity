using System.Collections.Generic;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// Keeps the costs of a track's choices right as the track is edited. The costs an edit leaves as they were keep their native value,
    /// which now and then differs from the length of the shortest way.
    /// </summary>
    public sealed class TrackChoiceCosts
    {
        private RaceTrackLayout Layout;
        /// <summary>
        /// The length of each choice's shortest way to its checkpoint as of the last edit. A choice without a way is left out.
        /// </summary>
        private Dictionary<RaceTrackChoice, float> DicWayLengthByChoice;

        public TrackChoiceCosts()
        {
            DicWayLengthByChoice = new Dictionary<RaceTrackChoice, float>();
        }

        /// <summary>
        /// Follows the layout, null for a map without a track. The layout followed already stays as of its last update.
        /// </summary>
        public void Follow(RaceTrackLayout FollowedLayout)
        {
            if (FollowedLayout != Layout)
            {
                Layout = FollowedLayout;
                DicWayLengthByChoice = GetWayLengths();
            }
        }

        /// <summary>
        /// Gives the choices whose shortest way changed since the last update its length as their cost.
        /// </summary>
        public void Update()
        {
            Dictionary<RaceTrackChoice, float> DicNewWayLengthByChoice = GetWayLengths();
            foreach (KeyValuePair<RaceTrackChoice, float> NewWayLength in DicNewWayLengthByChoice)
            {
                RaceTrackChoice MeasuredChoice = NewWayLength.Key;
                if (!DicWayLengthByChoice.ContainsKey(MeasuredChoice) || DicWayLengthByChoice[MeasuredChoice] != NewWayLength.Value)
                {
                    MeasuredChoice.SetCostToCheckpoint(NewWayLength.Value);
                }
            }

            DicWayLengthByChoice = DicNewWayLengthByChoice;
        }

        private Dictionary<RaceTrackChoice, float> GetWayLengths()
        {
            Dictionary<RaceTrackChoice, float> DicMeasuredLengthByChoice = new Dictionary<RaceTrackChoice, float>();
            if (Layout == null)
            {
                return DicMeasuredLengthByChoice;
            }

            List<RaceTrackObject> ListTrackObject = Layout.GetAllObjects();
            for (int C = 0; C < Layout.ListCheckpoint.Count; ++C)
            {
                Dictionary<RaceTrackObject, float> DicCostByObject = Layout.GetCostsToObject(Layout.ListCheckpoint[C]);
                foreach (RaceTrackObject ChoosingObject in ListTrackObject)
                {
                    foreach (RaceTrackChoice MeasuredChoice in ChoosingObject.ListChoice)
                    {
                        RaceTrackLink ChosenLink = ChoosingObject.GetLinkTo(MeasuredChoice.Destination);
                        if (MeasuredChoice.CheckpointIndex == C && ChosenLink != null && DicCostByObject.ContainsKey(MeasuredChoice.Destination))
                        {
                            DicMeasuredLengthByChoice.Add(MeasuredChoice, ChosenLink.GetLength() + DicCostByObject[MeasuredChoice.Destination]);
                        }
                    }
                }
            }

            return DicMeasuredLengthByChoice;
        }
    }
}
