using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Something that hangs from a character: its hair, its coat, a leg of its trousers. It is made of strands that springs can tie to each other.
    /// </summary>
    public sealed class StageCloth
    {
        private const int HeldKind = 1;
        private const int SpringKind = 2;

        private readonly StageClothStrand[] ArrayStrand;
        private readonly List<StageClothSpring> ListSpring;
        private readonly List<int> ListPointJointIndex;
        // The joints that it turns.
        public readonly List<int> ListTurnedJointIndex;

        public StageCloth(JsonNode Settings, StageJointTree Tree)
        {
            ListSpring = new List<StageClothSpring>();
            ListPointJointIndex = new List<int>();
            ListTurnedJointIndex = new List<int>();
            JsonArray ListStrandSettings = Settings["Strands"].AsArray();
            ArrayStrand = new StageClothStrand[ListStrandSettings.Count];
            for (int S = 0; S < ArrayStrand.Length; S++)
            {
                ArrayStrand[S] = new StageClothStrand(ListStrandSettings[S], Tree);
                ArrayStrand[S].AddTurnedJoints(ListTurnedJointIndex);
                foreach (JsonNode PointSettings in ListStrandSettings[S]["Points"].AsArray())
                {
                    int JointIndex = Tree.GetIndex(StageClothesSettings.GetText(PointSettings, "Joint"));
                    if (!ListPointJointIndex.Contains(JointIndex))
                    {
                        ListPointJointIndex.Add(JointIndex);
                    }
                }
            }

            foreach (JsonNode TieSettings in Settings["Ties"].AsArray())
            {
                AddTie(TieSettings, Tree);
            }
        }

        private void AddTie(JsonNode TieSettings, StageJointTree Tree)
        {
            StageClothStrand TiedStrand = ArrayStrand[StageClothesSettings.GetWhole(TieSettings, "Strand")];
            switch (StageClothesSettings.GetWhole(TieSettings, "Kind"))
            {
                case HeldKind:
                    int JointIndex = Tree.GetClothesIndex(StageClothesSettings.GetText(TieSettings, "Joint"));
                    TiedStrand.HoldPoint(StageClothesSettings.GetWhole(TieSettings, "Point"), JointIndex, StageClothesSettings.GetPlace(TieSettings, "Place"));
                    break;

                case SpringKind:
                    ListSpring.Add(new StageClothSpring(TieSettings, ArrayStrand));
                    break;

                default:
                    TiedStrand.AddPull(new StageClothPull(TieSettings, Tree));
                    break;
            }
        }

        /// <summary>
        /// Whether a clip already has its movement, as some shots were recorded with it.
        /// </summary>
        public bool IsRecordedIn(StageClip Clip)
        {
            int RecordedCount = 0;
            foreach (int JointIndex in ListPointJointIndex)
            {
                if (Clip.Turns(JointIndex))
                {
                    RecordedCount++;
                }
            }

            return RecordedCount * 2 >= ListPointJointIndex.Count;
        }

        public void Start(StageJointPose Pose, StageJointPose RestPose, StageJointTree Tree)
        {
            foreach (StageClothStrand Strand in ArrayStrand)
            {
                Strand.Start(Pose, RestPose, Tree);
            }
        }

        /// <summary>
        /// Calculates a thirtieth of a second. What was calculated before it on the same pose already moved its joints.
        /// </summary>
        public void Move(StageJointPose Pose)
        {
            foreach (StageClothSpring Spring in ListSpring)
            {
                Spring.Pull();
            }

            foreach (StageClothStrand Strand in ArrayStrand)
            {
                Strand.Move(Pose);
            }
        }
    }
}
