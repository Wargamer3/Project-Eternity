using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hours someone asks from door to door for a place to sleep.
    public sealed class FindLodgingActivity : TimedActivity
    {
        private readonly double StayHours;

        public FindLodgingActivity(double SearchHours, double StayHours)
            : base("Looking for a place to stay", SearchHours)
        {
            this.StayHours = StayHours;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return TownLife.GetTownAround(Character) >= 0;
        }

        public override void Complete(PlayerCharacter Character)
        {
            List<TownPerson> ListHost = new List<TownPerson>();
            foreach (TownPerson Resident in TownLife.Book.Group(TownLife.GetTownAround(Character)))
            {
                if (Resident.HomeLotId != 0 && WorldStream.Lots.Find(Resident.HomeLotId) != null)
                {
                    ListHost.Add(Resident);
                }
            }

            string News = "Nobody has room for " + Character.Name + ".";
            if (ListHost.Count > 0)
            {
                TownPerson Host = ListHost[RandomHelper.Next(ListHost.Count)];
                BuildingZone Home = WorldStream.Lots.Find(Host.HomeLotId);
                Vector3 Corner = ChunkOrigin.Shift(Character.SharedMapContex.CurrentMapInfo);
                Vector2 Offset = new Vector2(System.Convert.ToSingle(Home.OriginX) - Character.Position.X - Corner.X, System.Convert.ToSingle(Home.OriginY) - Character.Position.Y - Corner.Z);
                Character.Lodging.Receive(Host.HomeLotId, StayHours);
                News = Host.Name + " takes you in, " + WorldDirections.GetText(Offset, true) + ".";
            }

            Character.Logs.AddLog(News);
            TownLife.ShowMessage(Character, News);
        }
    }
}
