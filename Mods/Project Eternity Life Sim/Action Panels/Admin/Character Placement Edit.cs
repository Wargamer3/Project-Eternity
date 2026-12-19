using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class CharacterPlacementEdit : WorldEdit
    {
        readonly NavMapGameManager Manager;
        readonly TownBook Book;
        readonly string Template;
        readonly bool MoveResident;
        readonly Vector3 Destination;
        Vector3 Previous;
        bool Placed;
        TownPerson Resident;
        internal PlayerCharacter Character;

        internal CharacterPlacementEdit(NavMapGameManager Manager, string Template, Vector3 Destination, TownPerson Resident)
            : base(Template)
        {
            this.Manager = Manager;
            this.Template = Template;
            this.Destination = Destination;
            this.Resident = Resident;
            MoveResident = Resident != null;
            Book = TownLife.Book;
        }

        internal override bool Switch()
        {
            if (Book == null || Book != TownLife.Book || Manager != TownLife.Game)
            {
                return false;
            }
            if (MoveResident)
            {
                if (Book.Find(Resident.Id) != Resident || Resident.Traveling)
                {
                    return false;
                }
                Character = TownLife.BodyForPlacement(Manager, Resident);
                if (!TownLife.CanPlace(Character))
                {
                    return false;
                }
                Vector3 Next = Destination;
                if (Placed)
                {
                    Next = Previous;
                }
                else
                {
                    MapInfo Home = Character.Movement.ResidentChunk;
                    Previous = Character.Position + new Vector3(Home.MapMapContainer.OffsetX, Home.MapMapContainer.OffsetY, 0f);
                }
                if (!TownLife.PlaceAt(Manager, Resident, Character, Next))
                {
                    return false;
                }
            }
            else if (Placed)
            {
                if (Book.Find(Resident.Id) != Resident || !TownLife.WithdrawPlacement(Resident))
                {
                    return false;
                }
            }
            else
            {
                MapInfo Home = ChunkCross.At(Destination.X, Destination.Y);
                if (Home == null)
                {
                    Home = WorldStream.ChunkAt(ConvertCell(Destination.X), ConvertCell(Destination.Y), true);
                }
                if (Home == null || Home.Kind == GroundKind.None)
                {
                    return false;
                }
                if (Resident == null)
                {
                    Character = new PlayerCharacter(Template, Manager.Content, Manager, Home);
                    int Town = Book.At(Destination.X, Destination.Y);
                    Character.CityId = Town;
                    Character.AI.AIControlled = true;
                    Character.Movement.Body.CanJump = true;
                    Character.Movement.Body.CanWallRun = true;
                    Character.Movement.SetPosition(Destination - new Vector3(Home.MapMapContainer.OffsetX, Home.MapMapContainer.OffsetY, 0f));
                    Character.AI.SeedBelief();
                    Character.Init();
                    Resident = Book.AdmitAt(Character.Name, Town, Destination.X, Destination.Y, true);
                    Resident.Template = Template;
                    Character.TownPersonId = Resident.Id;
                }
                else
                {
                    if (Book.Find(Resident.Id) != null)
                    {
                        return false;
                    }
                    Book.People.Add(Resident);
                }
                TownLife.ReturnPlacement(Home, Character, Resident, Destination);
            }
            Placed = !Placed;
            return true;
        }

        static int ConvertCell(float Position)
        {
            return System.Convert.ToInt32(System.Math.Floor(Position / WorldStream.Slot.ChunkSize));
        }
    }
}

