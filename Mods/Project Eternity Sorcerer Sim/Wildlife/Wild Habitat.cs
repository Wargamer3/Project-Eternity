using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// An area of the world where one kind of creature lives. The creatures are only there while a sorcerer is close enough to see them, and never appear before their eyes.
    /// </summary>
    public sealed class WildHabitat
    {
        // They come in between these two distances from the sorcerer, and leave past the last one.
        private const float NearestArrival = 45f * PracticeMath.UnitsPerMeter;
        private const float FarthestArrival = 90f * PracticeMath.UnitsPerMeter;
        private const float FarthestSight = 110f * PracticeMath.UnitsPerMeter;
        private const double LookSeconds = 1d;
        private const int PlaceChoiceCount = 8;

        public readonly WildKind Kind;
        public readonly HabitatRun Run;
        private readonly WorldArea Area;
        private readonly List<WildCreature> ListCreature;
        // The hours before each empty place is taken again. The sorcerer saves them.
        private readonly List<double> ListReturnHours;
        private double LookDelay;

        public WildHabitat(WildKind Kind, WorldArea Area, HabitatRun Run, List<double> ListReturnHours)
        {
            this.Kind = Kind;
            this.Area = Area;
            this.Run = Run;
            this.ListReturnHours = ListReturnHours;
            ListCreature = new List<WildCreature>();
        }

        // The same in every game, for the save of the sorcerer.
        public static string GetSaveName(WildKind Kind, WorldArea Area)
        {
            return Area.Name + "/" + Kind.BestiaryPath;
        }

        public IReadOnlyList<WildCreature> GetCreatures()
        {
            return ListCreature;
        }

        public void Update(NavMapGameManager MapManager, PlayerCharacter Visitor, CepterRank.Ranks VisitorRank, double Seconds, double Hours)
        {
            for (int H = ListReturnHours.Count - 1; H >= 0; H--)
            {
                ListReturnHours[H] -= Hours;
                if (ListReturnHours[H] <= 0d)
                {
                    ListReturnHours.RemoveAt(H);
                }
            }

            foreach (WildCreature LivingCreature in ListCreature)
            {
                LivingCreature.Update(Seconds, Visitor);
            }

            LookDelay -= Seconds;
            if (LookDelay > 0d)
            {
                return;
            }

            LookDelay = LookSeconds;
            bool ComesOut = VisitorRank >= Kind.NeededRank && IsOut(MapManager);
            RemoveUnseen(Visitor, ComesOut);
            if (ComesOut && ListCreature.Count + ListReturnHours.Count < Kind.CreatureCount)
            {
                BringCreature(MapManager, Visitor);
            }
        }

        // Another one takes its place later.
        public void LoseCreature()
        {
            ListReturnHours.Add(Kind.ReturnHours);
        }

        public void Empty()
        {
            foreach (WildCreature LeavingCreature in ListCreature)
            {
                LeavingCreature.LeaveWorld();
            }

            ListCreature.Clear();
        }

        private bool IsOut(NavMapGameManager MapManager)
        {
            if (!Kind.IsOutAt(MapManager.Clock.Hour))
            {
                return false;
            }

            Vector2 Center = Area.GetCenter();
            TimePeriod Weather = Forecast.At(MapManager, Center.X, Center.Y);
            switch (Kind.Sky)
            {
                case WildKind.Skies.Clear:
                    return !Forecast.Cloudy(Weather) && !Forecast.Falls(Weather, false);

                case WildKind.Skies.Cloudy:
                    return Forecast.Cloudy(Weather);

                case WildKind.Skies.Rain:
                    return Forecast.Falls(Weather, false);

                case WildKind.Skies.Fog:
                    return Weather.VisibilityType == TimePeriod.VisibilityTypes.FogOfWar;

                default:
                    return true;
            }
        }

        private void RemoveUnseen(PlayerCharacter Visitor, bool ComesOut)
        {
            for (int C = ListCreature.Count - 1; C >= 0; C--)
            {
                WildCreature LivingCreature = ListCreature[C];
                float Distance = LivingCreature.GetDistance(Visitor);
                bool IsUnseen = Distance > FarthestSight || (!ComesOut && Distance > NearestArrival);
                if (!LivingCreature.IsFighting() && (IsUnseen || LivingCreature.IsGone(Visitor)))
                {
                    LivingCreature.LeaveWorld();
                    ListCreature.RemoveAt(C);
                }
            }
        }

        private void BringCreature(NavMapGameManager MapManager, PlayerCharacter Visitor)
        {
            Vector3 VisitorPoint = ArenaGround.GetWorldPosition(Visitor);
            for (int P = 0; P < PlaceChoiceCount; P++)
            {
                Vector2 Place = GetRandomPlace();
                float Distance = Vector2.Distance(Place, new Vector2(VisitorPoint.X, VisitorPoint.Y));
                MapInfo Chunk = AwakeGround.GetChunkAt(MapManager, Place);
                if (Distance < NearestArrival || Distance > FarthestArrival || Chunk == null)
                {
                    continue;
                }

                Vector3 Ground;
                ArenaGround.GetChunkAt(Place, out Ground);
                if (!OpenGround.IsUnderWater(Chunk, Ground))
                {
                    ListCreature.Add(new WildCreature(Kind, Area, MapManager, Chunk, Ground));
                    return;
                }
            }
        }

        private Vector2 GetRandomPlace()
        {
            float FirstShare = Convert.ToSingle(RandomHelper.NextDouble());
            float SecondShare = Convert.ToSingle(RandomHelper.NextDouble());
            if (Area.Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Rectangle)
            {
                return Area.Shape.Position + new Vector2(Area.Shape.Size.X * FirstShare, Area.Shape.Size.Y * SecondShare);
            }

            float Heading = FirstShare * MathHelper.TwoPi;
            return Area.Shape.Position + new Vector2(MathF.Cos(Heading), MathF.Sin(Heading)) * Area.Shape.Radius * MathF.Sqrt(SecondShare);
        }
    }
}
