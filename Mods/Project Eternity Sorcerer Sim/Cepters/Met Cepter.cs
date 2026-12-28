using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A Cepter of the world as one sorcerer knows them. Their body is only there while that sorcerer is close enough to see it, and never appears before their eyes.
    /// </summary>
    public sealed class MetCepter
    {
        // They come in between these two distances from the sorcerer, and leave past the last one.
        private const float NearestArrival = 45f * PracticeMath.UnitsPerMeter;
        private const float FarthestArrival = 90f * PracticeMath.UnitsPerMeter;
        private const float FarthestSight = 110f * PracticeMath.UnitsPerMeter;
        private const double LookSeconds = 1d;

        public readonly Cepter Person;
        public readonly CepterRecord Record;
        public readonly CepterRun Run;
        private readonly List<Vector2> ListStop;
        // Null while they are not there.
        public WalkingCepter Walker;
        private double LookDelay;

        public MetCepter(Cepter Person, CepterRecord Record, CepterRun Run, List<Vector2> ListStop)
        {
            this.Person = Person;
            this.Record = Record;
            this.Run = Run;
            this.ListStop = ListStop;
        }

        public void Update(NavMapGameManager MapManager, PlayerCharacter Visitor, double Seconds, double Hours)
        {
            if (Record.AwayHours > 0d)
            {
                Record.AwayHours -= Hours;
            }

            if (Walker != null)
            {
                Walker.Update(Seconds, Visitor);
            }

            LookDelay -= Seconds;
            if (LookDelay > 0d)
            {
                return;
            }

            LookDelay = LookSeconds;
            if (Walker == null)
            {
                Arrive(MapManager, Visitor);
            }
            else
            {
                float Distance = Walker.GetDistance(Visitor);
                if (Distance > FarthestSight || (Walker.IsLeaving() && Distance > NearestArrival))
                {
                    Hide();
                }
            }
        }

        public void Hide()
        {
            if (Walker != null)
            {
                Walker.LeaveWorld();
                Walker = null;
            }
        }

        private void Arrive(NavMapGameManager MapManager, PlayerCharacter Visitor)
        {
            if (Record.AwayHours > 0d)
            {
                return;
            }

            Vector3 VisitorPoint = ArenaGround.GetWorldPosition(Visitor);
            Vector2 VisitorPlace = new Vector2(VisitorPoint.X, VisitorPoint.Y);
            for (int S = 0; S < ListStop.Count; S++)
            {
                float Distance = Vector2.Distance(ListStop[S], VisitorPlace);
                MapInfo Chunk = AwakeGround.GetChunkAt(MapManager, ListStop[S]);
                if (Distance >= NearestArrival && Distance <= FarthestArrival && Chunk != null)
                {
                    Vector3 Ground;
                    ArenaGround.GetChunkAt(ListStop[S], out Ground);
                    Walker = new WalkingCepter(Person, ListStop, S, MapManager, Chunk, Ground);
                    return;
                }
            }
        }
    }
}
