using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How someone of the world feels about someone else, as the save keeps it.
    public sealed class TownBond
    {
        // The key of the other person, as WorldLogic.GetPersonKey gives it.
        public string OtherKey;
        public float Progress;
        public RelationshipStatus Status;
        public RelationshipMood Mood;

        public TownBond(string OtherKey)
        {
            this.OtherKey = OtherKey;
            Status = RelationshipStatus.Neutral;
            Mood = RelationshipMood.Neutral;
        }

        public TownBond(BinaryReader BR)
        {
            OtherKey = BR.ReadString();
            Progress = BR.ReadSingle();
            Status = Enum.GetValues<RelationshipStatus>()[BR.ReadByte()];
            Mood = Enum.GetValues<RelationshipMood>()[BR.ReadByte()];
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(OtherKey);
            BW.Write(Progress);
            BW.Write(Convert.ToByte(Status));
            BW.Write(Convert.ToByte(Mood));
        }

        public void Remember(CharacterRelationship Relationship)
        {
            Progress = Relationship.Progress;
            Status = Relationship.Status;
            Mood = Relationship.Mood;
        }

        public void Restore(CharacterRelationship Relationship)
        {
            Relationship.Progress = Progress;
            Relationship.Status = Status;
            Relationship.Mood = Mood;
        }
    }
}
