using System.ComponentModel;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A choice of a track object, the native path node choice: on the way to the checkpoint CheckpointIndex, a bot at the object may go on to Destination,
    /// over the object's link to it. All the choices of an object are for the same checkpoint.
    /// The native bot takes the first jump, or draws among the object's choices by weight; a weight of 0 never draws the choice. A bot that paths
    /// intelligently takes the choice with the least cost to the checkpoint instead, or the choice weighted -1 by chance.
    /// Every edit goes into the choice's JSON object at once.
    /// </summary>
    public class RaceTrackChoice
    {
        private const string JumpResetPointField = "jumpResetPoint";
        private const string JumpResetPointTypeField = "jumpResetPointType";

        public readonly RaceTrackObject StartObject;
        public readonly JsonObject ChoiceContent;
        /// <summary>
        /// Changed through SetDestination, which writes it in the choice's JSON object.
        /// </summary>
        public RaceTrackObject Destination;
        private int _Weight;
        private bool _IsJump;
        private int _CheckpointIndex;
        private float _CostToCheckpoint;

        public RaceTrackChoice(RaceTrackObject StartObject, RaceTrackObject Destination, JsonObject ChoiceContent)
        {
            this.StartObject = StartObject;
            this.ChoiceContent = ChoiceContent;

            this.Destination = Destination;
            _Weight = ChoiceContent["weight"].GetValue<int>();
            _CheckpointIndex = ChoiceContent["checkpoint"].GetValue<int>();
            _CostToCheckpoint = ChoiceContent["costToCheckpoint"].GetValue<float>();
            _IsJump = ChoiceContent["jump"].GetValue<bool>();
        }

        /// <summary>
        /// Whether a bot may take the choice.
        /// </summary>
        public bool IsOpenToBots()
        {
            return _Weight > 0 || _IsJump;
        }

        public void SetDestination(RaceTrackObject NewDestination)
        {
            Destination = NewDestination;
            ChoiceContent["to"] = NewDestination.ObjectIndex;
            ChoiceContent["toType"] = RaceTrackLayout.GetTypeName(NewDestination.ObjectType);
        }

        public void SetCostToCheckpoint(float NewCost)
        {
            _CostToCheckpoint = NewCost;
            ChoiceContent["costToCheckpoint"] = NewCost;
        }

        private void SetCheckpointIndex(int NewCheckpointIndex)
        {
            _CheckpointIndex = NewCheckpointIndex;
            ChoiceContent["checkpoint"] = NewCheckpointIndex;
        }

        #region Properties

        [Category("Choice"),
        Description("How often the bots draw this choice, compared with the weights of the object's other choices. 0 never draws it, and -1 leaves it to the bots that take a jump by skill.")]
        public int Weight
        {
            get
            {
                return _Weight;
            }
            set
            {
                _Weight = value;
                ChoiceContent["weight"] = value;
            }
        }

        [Category("Choice"),
        Description("Whether the link to the destination is a jump, which the bots take before the other choices. A new jump resets the ships at its start.")]
        public bool IsJump
        {
            get
            {
                return _IsJump;
            }
            set
            {
                _IsJump = value;
                ChoiceContent["jump"] = value;
                if (value && ChoiceContent[JumpResetPointField].GetValue<int>() < 0)
                {
                    ChoiceContent[JumpResetPointField] = StartObject.ObjectIndex;
                    ChoiceContent[JumpResetPointTypeField] = RaceTrackLayout.GetTypeName(StartObject.ObjectType);
                }
            }
        }

        [Category("Way"),
        Description("The checkpoint the bots head for when they use the object's choices. It is the same for all of them, so changing it changes the others.")]
        public int CheckpointIndex
        {
            get
            {
                return _CheckpointIndex;
            }
            set
            {
                foreach (RaceTrackChoice ObjectChoice in StartObject.ListChoice)
                {
                    ObjectChoice.SetCheckpointIndex(value);
                }
            }
        }

        [Category("Way"),
        Description("The distance to the checkpoint over this choice, in simulation units. The editor computes it again when the way changes.")]
        public float CostToCheckpoint
        {
            get
            {
                return _CostToCheckpoint;
            }
        }

        #endregion
    }
}
