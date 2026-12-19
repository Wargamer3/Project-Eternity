using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A choice of a track object, the native path node choice: on the way to the checkpoint CheckpointIndex, a bot at the object may go on to Destination.
    /// The native bot draws among the object's choices by weight; a weight of 0 never draws the choice, and a jump choice, weighted -1, is taken
    /// before the others. A bot that paths intelligently takes the choice with the least cost to the checkpoint instead, or the jump by chance.
    /// </summary>
    public class RaceTrackChoice
    {
        public readonly RaceTrackObject Destination;
        public readonly JsonObject ChoiceContent;
        public readonly int Weight;
        public readonly int CheckpointIndex;
        /// <summary>
        /// The native path cost from the object to the checkpoint over this choice.
        /// </summary>
        public readonly float CostToCheckpoint;
        public readonly bool IsJump;

        public RaceTrackChoice(RaceTrackObject Destination, JsonObject ChoiceContent)
        {
            this.Destination = Destination;
            this.ChoiceContent = ChoiceContent;

            Weight = ChoiceContent["weight"].GetValue<int>();
            CheckpointIndex = ChoiceContent["checkpoint"].GetValue<int>();
            CostToCheckpoint = ChoiceContent["costToCheckpoint"].GetValue<float>();
            IsJump = ChoiceContent["jump"].GetValue<bool>();
        }
    }
}
