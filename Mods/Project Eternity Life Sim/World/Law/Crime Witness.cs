using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Someone who saw a crime and has not told anyone yet.
    public sealed class CrimeWitness
    {
        // The id of the witness in the town book.
        public readonly string PersonId;
        // How long until a witness nobody watches has told: those in sight of the players walk to someone instead.
        public double HoursLeft;

        public CrimeWitness(string PersonId, double HoursLeft)
        {
            this.PersonId = PersonId;
            this.HoursLeft = HoursLeft;
        }

        public CrimeWitness(BinaryReader BR)
        {
            PersonId = BR.ReadString();
            HoursLeft = BR.ReadDouble();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(PersonId);
            BW.Write(HoursLeft);
        }
    }
}
