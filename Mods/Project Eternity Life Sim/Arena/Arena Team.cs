using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A side of an arena match: its base, where its fighters appear, and the points its outposts have earned.
    public sealed class ArenaTeam
    {
        // How far apart the fighters of a team appear in their base.
        const float SpawnSpacing = 48f;
        const int SpawnsPerRing = 8;

        // The teams a base can belong to, in the order the world editor offers them.
        public static readonly string[] ArrayTeamName = new string[] { "Red", "Blue" };

        public readonly string Name;
        public readonly WorldArea Base;
        public readonly List<ArenaFighter> ListFighter;
        public int Points;
        // Eggs waiting in the base for a fighter of the team to carry one off.
        public int Eggs;
        private float PointRemainder;
        private float EggRemainder;

        public ArenaTeam(string Name, WorldArea Base)
        {
            this.Name = Name;
            this.Base = Base;
            ListFighter = new List<ArenaFighter>();
            Points = 0;
            PointRemainder = 0f;
            Eggs = 0;
            EggRemainder = 0f;
        }

        // The base lays an egg every SecondsPerEgg seconds, and keeps at most MaximumEggs.
        public void ProduceEggs(float Seconds, float SecondsPerEgg, int MaximumEggs)
        {
            if (Eggs >= MaximumEggs)
            {
                EggRemainder = 0f;
                return;
            }

            EggRemainder += Seconds;
            while (EggRemainder >= SecondsPerEgg && Eggs < MaximumEggs)
            {
                Eggs++;
                EggRemainder -= SecondsPerEgg;
            }
        }

        // Each held outpost earns PointsPerSecond points every second.
        public void EarnPoints(float Seconds, int HeldOutposts, float PointsPerSecond)
        {
            PointRemainder += Seconds * HeldOutposts * PointsPerSecond;
            int Earned = (int)PointRemainder;
            if (Earned > 0)
            {
                Points += Earned;
                PointRemainder -= Earned;
            }
        }

        // The spot in the base where the fighter appears: the center for the first, then rings around it.
        public Vector2 GetSpawnPoint(ArenaFighter Fighter)
        {
            int FighterIndex = ListFighter.IndexOf(Fighter);
            Vector2 Center = Base.GetCenter();
            if (FighterIndex <= 0)
            {
                return Center;
            }

            int Ring = (FighterIndex - 1) / SpawnsPerRing + 1;
            float Angle = MathHelper.TwoPi * ((FighterIndex - 1) % SpawnsPerRing) / SpawnsPerRing;
            float Distance = Ring * SpawnSpacing;
            return Center + new Vector2((float)System.Math.Cos(Angle) * Distance, (float)System.Math.Sin(Angle) * Distance);
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
