using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A fountain whose water heals. It runs dry when a group drinks from it, and fills again with time.
    public sealed class DungeonFountain
    {
        // One for each theme.
        public static readonly string[] ArrayFurnitureName = new string[] { "Crypt Fountain", "Cavern Fountain", "Temple Fountain", "Fortress Fountain" };
        // The hours of the world it takes to fill.
        const double FillingHours = 8d;

        // Its cell.
        public readonly int X;
        public readonly int Y;
        public bool IsDry;
        // The hour of the world a group last drank from it.
        double DriedHour;

        public DungeonFountain(int X, int Y)
        {
            this.X = X;
            this.Y = Y;
        }

        public DungeonFountain(BinaryReader Reader)
            : this(Reader.ReadInt32(), Reader.ReadInt32())
        {
            IsDry = Reader.ReadBoolean();
            DriedHour = Reader.ReadDouble();
        }

        public void Write(BinaryWriter Writer)
        {
            Writer.Write(X);
            Writer.Write(Y);
            Writer.Write(IsDry);
            Writer.Write(DriedHour);
        }

        public void RunDry(double WorldHour)
        {
            IsDry = true;
            DriedHour = WorldHour;
        }

        // Whether it had the time to fill. The hours of a world that starts its days over go back.
        public bool HasFilled(double WorldHour)
        {
            return WorldHour >= DriedHour + FillingHours || WorldHour < DriedHour;
        }
    }
}
