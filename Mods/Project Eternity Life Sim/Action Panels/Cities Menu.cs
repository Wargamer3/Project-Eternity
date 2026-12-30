using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The towns, the people on the road between them, and what the character can do in the town they stand in.
    /// </summary>
    public class ActionPanelCities : ActionPanelScrollingMenu
    {
        // What the map marks for a line, written when the line is added. A line may have nothing to mark.
        private readonly Dictionary<ActionPanel, TownRecord> DicTownByChoice;
        private readonly Dictionary<ActionPanel, TownPerson> DicTravelerByChoice;

        public ActionPanelCities(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("Cities", Owner, MapManager, ListActionMenuChoice)
        {
            DicTownByChoice = new Dictionary<ActionPanel, TownRecord>();
            DicTravelerByChoice = new Dictionary<ActionPanel, TownPerson>();
        }

        public override void OnSelect()
        {
            ClearChoices();
            DicTownByChoice.Clear();
            DicTravelerByChoice.Clear();
            TownLife.Collect(MapManager);
            TownBook Book = TownLife.Book;
            if (Book == null || Book.Towns.Count == 0)
            {
                AddChoiceToCurrentPanel(new ActionPanelCityLine(Owner, MapManager, ListActionMenuChoice, "No towns"));
                return;
            }

            for (int T = 0; T < Book.Towns.Count; T++)
            {
                TownRecord Town = Book.Towns[T];
                int ResidentCount = Book.GetPlayableResidents(T).Count;
                ActionPanel TownChoice;
                if (ResidentCount > 0)
                {
                    TownChoice = new ActionPanelCityTown(Owner, MapManager, ListActionMenuChoice, Town, T, ResidentCount);
                }
                else
                {
                    TownChoice = new ActionPanelCityAim(Owner, MapManager, ListActionMenuChoice, Town.X, Town.Z, Town.Name, Town.Name);
                }

                AddChoiceToCurrentPanel(TownChoice);
                DicTownByChoice.Add(TownChoice, Town);
            }

            AddChoiceToCurrentPanel(new ActionPanelCityReputation(Owner, MapManager, ListActionMenuChoice));

            foreach (TownPerson Traveler in Book.OnTheRoad())
            {
                if (Traveler.Playable)
                {
                    ActionPanel TravelerChoice = new ActionPanelCityPerson(Owner, MapManager, ListActionMenuChoice, Traveler, "Traveling: " + Traveler.Name);
                    AddChoiceToCurrentPanel(TravelerChoice);
                    DicTravelerByChoice.Add(TravelerChoice, Traveler);
                }
            }

            PlayerCharacter Who;
            if (Owner.Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Owner.Session.Controlled;
            }
            if (Who == null || Who.CityId < 0 || Who.CityId >= Book.Towns.Count || TownLife.Riding(Who))
            {
                return;
            }

            AddChoiceToCurrentPanel(new ActionPanelCityGather(Owner, MapManager, ListActionMenuChoice));
            AddChoiceToCurrentPanel(new ActionPanelCityCarryPeople(Owner, MapManager, ListActionMenuChoice, Who.CityId));
            AddChoiceToCurrentPanel(new ActionPanelCityMailTowns(Owner, MapManager, ListActionMenuChoice, Who.CityId));
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCities(Owner, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanel HighlightedChoice = GetHighlightedChoice();
            int MenuRight = BaseMenuX + ActionMenuWidth;
            if (DicTownByChoice.ContainsKey(HighlightedChoice))
            {
                TownRecord Town = DicTownByChoice[HighlightedChoice];
                DrawMap(g, Owner, MenuRight, Town.X, Town.Z, true, Town.Name, Town.Reputation.GetLabel());
            }
            else if (DicTravelerByChoice.ContainsKey(HighlightedChoice))
            {
                TownPerson Traveler = DicTravelerByChoice[HighlightedChoice];
                DrawMap(g, Owner, MenuRight, Traveler.X, Traveler.Z, true, Traveler.Name, string.Empty);
            }
            else
            {
                DrawMap(g, Owner, MenuRight, 0f, 0f, false, string.Empty, string.Empty);
            }

            base.Draw(g);
        }

        // The map to the right of a menu of the towns. The note is written under the name of the marked place, such as what a town thinks of the household.
        public static void DrawMap(CustomSpriteBatch g, PlayerOverseer Owner, int MenuRight, float MarkX, float MarkZ, bool Marked, string MarkName, string MarkNote)
        {
            PlayerCharacter Who;
            if (Owner.Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Owner.Session.Controlled;
            }

            IslandMap.Draw(g, IslandMap.Sheet(g.GraphicsDevice.Viewport, MenuRight), Who, MarkX, MarkZ, Marked, MarkName, MarkNote);
        }
    }

    /// <summary>
    /// What to do about a town: ride there, or choose one of the people in it.
    /// </summary>
    public class ActionPanelCityTown : ActionPanelScrollingMenu
    {
        readonly TownRecord Town;
        readonly int TownIndex;
        readonly int ResidentCount;
        private readonly Dictionary<ActionPanel, TownPerson> DicResidentByChoice;

        public ActionPanelCityTown(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, TownRecord Town, int TownIndex, int ResidentCount)
            : base("CityTown", Owner, MapManager, ListActionMenuChoice)
        {
            this.Town = Town;
            this.TownIndex = TownIndex;
            this.ResidentCount = ResidentCount;
            DicResidentByChoice = new Dictionary<ActionPanel, TownPerson>();
        }

        public override void OnSelect()
        {
            ClearChoices();
            DicResidentByChoice.Clear();
            AddChoiceToCurrentPanel(new ActionPanelCityAim(Owner, MapManager, ListActionMenuChoice, Town.X, Town.Z, Town.Name, "Ride there"));
            foreach (TownRequest ActiveRequest in TownFavors.GetRequests(TownIndex))
            {
                TownPerson AskingResident = TownLife.Book.Find(ActiveRequest.PersonId);
                string RequestText = AskingResident.Name + " needs " + ActiveRequest.Count + " " + ActiveRequest.Item + " within " + WorldTimeText.GetText(ActiveRequest.HoursLeft);
                ActionPanel RequestChoice = new ActionPanelCityAim(Owner, MapManager, ListActionMenuChoice, AskingResident.X, AskingResident.Z, AskingResident.Name, RequestText);
                AddChoiceToCurrentPanel(RequestChoice);
                DicResidentByChoice.Add(RequestChoice, AskingResident);
            }

            foreach (TownPerson Resident in TownLife.Book.GetPlayableResidents(TownIndex))
            {
                ActionPanel ResidentChoice = new ActionPanelCityPerson(Owner, MapManager, ListActionMenuChoice, Resident, Resident.Name);
                AddChoiceToCurrentPanel(ResidentChoice);
                DicResidentByChoice.Add(ResidentChoice, Resident);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityTown(Owner, MapManager, ListActionMenuChoice, Town, TownIndex, ResidentCount);
        }

        public override string ToString()
        {
            return Town.Name + " (" + ResidentCount + ") >";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanel HighlightedChoice = GetHighlightedChoice();
            int MenuRight = BaseMenuX + ActionMenuWidth;
            if (DicResidentByChoice.ContainsKey(HighlightedChoice))
            {
                TownPerson Resident = DicResidentByChoice[HighlightedChoice];
                ActionPanelCities.DrawMap(g, Owner, MenuRight, Resident.X, Resident.Z, true, Resident.Name, string.Empty);
            }
            else
            {
                ActionPanelCities.DrawMap(g, Owner, MenuRight, Town.X, Town.Z, true, Town.Name, Town.Reputation.GetLabel());
            }

            base.Draw(g);
        }
    }

    public class ActionPanelCityLine : ActionPanelLifeSimPlayer
    {
        readonly string Label;

        public ActionPanelCityLine(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Label)
            : base("CityLine", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Label = Label;
        }

        public override void OnSelect()
        {
            CloseMenus();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityLine(Owner, MapManager, ListActionMenuChoice, Label);
        }

        public override string ToString()
        {
            return Label;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelCityPerson : ActionPanelScrollingMenu
    {
        readonly TownPerson Person;
        readonly string Label;

        public ActionPanelCityPerson(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, TownPerson Person, string Label)
            : base("CityPerson", Owner, MapManager, ListActionMenuChoice)
        {
            this.Person = Person;
            this.Label = Label;
        }

        public override void OnSelect()
        {
            ClearChoices();
            AddChoiceToCurrentPanel(new ActionPanelCityRide(Owner, MapManager, ListActionMenuChoice, Person.Id));
            AddChoiceToCurrentPanel(new ActionPanelCityControl(Owner, MapManager, ListActionMenuChoice, Person.Id));
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityPerson(Owner, MapManager, ListActionMenuChoice, Person, Label);
        }

        public override string ToString()
        {
            return Label;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelCities.DrawMap(g, Owner, BaseMenuX + ActionMenuWidth, Person.X, Person.Z, true, Person.Name, string.Empty);
            base.Draw(g);
        }
    }

    public class ActionPanelCityAim : ActionPanelLifeSimPlayer
    {
        readonly float X;
        readonly float Z;
        // The name of the place in the riding directions. The line itself can say something else.
        readonly string Called;
        readonly string Label;

        public ActionPanelCityAim(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, float X, float Z, string Called, string Label)
            : base("CityAim", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.X = X;
            this.Z = Z;
            this.Label = Label;
            if (Called != null)
            {
                this.Called = Called;
            }
            else
            {
                this.Called = string.Empty;
            }
        }

        public override void OnSelect()
        {
            PlayerCharacter Who;
            if (Owner.Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Owner.Session.Controlled;
            }
            if (RideGuide.Aim(Who, X, Z, Called))
            {
                CloseMenus();
                return;
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityAim(Owner, MapManager, ListActionMenuChoice, X, Z, Called, Label);
        }

        public override string ToString()
        {
            return Label;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelCityRide : ActionPanelLifeSimPlayer
    {
        readonly string Id;

        public ActionPanelCityRide(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Id)
            : base("CityRide", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Id = Id;
        }

        public override void OnSelect()
        {
            TownPerson Person;
            if (TownLife.Book == null)
            {
                Person = null;
            }
            else
            {
                Person = TownLife.Book.Find(Id);
            }
            PlayerCharacter Who;
            if (Owner.Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Owner.Session.Controlled;
            }
            if (Person != null && RideGuide.Aim(Who, Person.X, Person.Z, Person.Name))
            {
                CloseMenus();
                return;
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityRide(Owner, MapManager, ListActionMenuChoice, Id);
        }

        public override string ToString()
        {
            return "Ride there";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelCityControl : ActionPanelLifeSimPlayer
    {
        readonly string Id;

        public ActionPanelCityControl(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Id)
            : base("CityControl", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Id = Id;
        }

        public override void OnSelect()
        {
            PlayerCharacter Who = TownLife.Possess(MapManager, Id);
            if (Who == null)
            {
                CloseMenus();
                return;
            }

            RemoveAllSubActionPanels();
            Owner.ControlCharacter(Who);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityControl(Owner, MapManager, ListActionMenuChoice, Id);
        }

        public override string ToString()
        {
            return "Control";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelCityGather : ActionPanelLifeSimPlayer
    {
        public ActionPanelCityGather(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("CityGather", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            PlayerCharacter Who;
            if (Owner.Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Owner.Session.Controlled;
            }
            TownLife.Gather(Who);
            CloseMenus();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityGather(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Gather";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelCityCarryPeople : ActionPanelScrollingMenu
    {
        readonly int Town;

        public ActionPanelCityCarryPeople(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, int Town)
            : base("CityCarryPeople", Owner, MapManager, ListActionMenuChoice)
        {
            this.Town = Town;
        }

        public override void OnSelect()
        {
            ClearChoices();
            TownBook Book = TownLife.Book;
            if (Book == null)
            {
                return;
            }

            List<TownPerson> ListResident = Book.GetPlayableResidents(Town);
            foreach (TownPerson Resident in ListResident)
            {
                AddChoiceToCurrentPanel(new ActionPanelCityCarryTowns(Owner, MapManager, ListActionMenuChoice, Resident.Id, Town));
            }

            if (ListResident.Count == 0)
            {
                AddChoiceToCurrentPanel(new ActionPanelCityLine(Owner, MapManager, ListActionMenuChoice, "Nobody here"));
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityCarryPeople(Owner, MapManager, ListActionMenuChoice, Town);
        }

        public override string ToString()
        {
            return "Carry";
        }
    }

    public class ActionPanelCityCarryTowns : ActionPanelScrollingMenu
    {
        readonly string Id;
        readonly int From;

        public ActionPanelCityCarryTowns(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Id, int From)
            : base("CityCarryTowns", Owner, MapManager, ListActionMenuChoice)
        {
            this.Id = Id;
            this.From = From;
        }

        public override void OnSelect()
        {
            ClearChoices();
            TownBook Book = TownLife.Book;
            if (Book == null)
            {
                return;
            }

            for (int T = 0; T < Book.Towns.Count; T++)
            {
                if (T == From)
                {
                    continue;
                }

                AddChoiceToCurrentPanel(new ActionPanelCityCarryGoods(Owner, MapManager, ListActionMenuChoice, Id, From, T));
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityCarryTowns(Owner, MapManager, ListActionMenuChoice, Id, From);
        }

        public override string ToString()
        {
            TownPerson Person;
            if (TownLife.Book == null)
            {
                Person = null;
            }
            else
            {
                Person = TownLife.Book.Find(Id);
            }
            if (Person == null)
            {
                return "Carry";
            }
            else
            {
                return Person.Name;
            }
        }
    }

    public class ActionPanelCityCarryGoods : ActionPanelScrollingMenu
    {
        readonly string Id;
        readonly int From;
        readonly int Destination;

        public ActionPanelCityCarryGoods(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Id, int From, int Destination)
            : base("CityCarryGoods", Owner, MapManager, ListActionMenuChoice)
        {
            this.Id = Id;
            this.From = From;
            this.Destination = Destination;
        }

        public override void OnSelect()
        {
            ClearChoices();
            TownBook Book = TownLife.Book;
            if (Book == null)
            {
                return;
            }

            Dictionary<string, int> DicPile = Book.Pile(From, MapManager.Home.Pantry);
            bool Any = false;
            if (DicPile != null)
            {
                foreach (KeyValuePair<string, int> CargoStack in DicPile)
                {
                    if (CargoStack.Value <= 0)
                    {
                        continue;
                    }

                    Any = true;
                    AddChoiceToCurrentPanel(new ActionPanelCityCarrySend(Owner, MapManager, ListActionMenuChoice, Id, Destination, CargoStack.Key, CargoStack.Value));
                }
            }

            if (!Any)
            {
                AddChoiceToCurrentPanel(new ActionPanelCityLine(Owner, MapManager, ListActionMenuChoice, "Nothing stored"));
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityCarryGoods(Owner, MapManager, ListActionMenuChoice, Id, From, Destination);
        }

        public override string ToString()
        {
            TownBook Book = TownLife.Book;
            if (Book == null || Destination < 0 || Destination >= Book.Towns.Count)
            {
                return "To";
            }

            return Book.Towns[Destination].Name;
        }
    }

    public class ActionPanelCityCarrySend : ActionPanelLifeSimPlayer
    {
        readonly string Id;
        readonly int Destination;
        readonly string Item;
        readonly int Count;

        public ActionPanelCityCarrySend(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Id, int Destination, string Item, int Count)
            : base("CityCarrySend", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Id = Id;
            this.Destination = Destination;
            this.Item = Item;
            this.Count = Count;
        }

        public override void OnSelect()
        {
            TownLife.Send(Id, Destination, Item, Count);
            CloseMenus();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityCarrySend(Owner, MapManager, ListActionMenuChoice, Id, Destination, Item, Count);
        }

        public override string ToString()
        {
            return Item + " " + Count.ToString();
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelCityMailTowns : ActionPanelScrollingMenu
    {
        readonly int From;

        public ActionPanelCityMailTowns(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, int From)
            : base("CityMailTowns", Owner, MapManager, ListActionMenuChoice)
        {
            this.From = From;
        }

        public override void OnSelect()
        {
            ClearChoices();
            TownBook Book = TownLife.Book;
            if (Book == null)
            {
                return;
            }

            for (int T = 0; T < Book.Towns.Count; T++)
            {
                if (T == From)
                {
                    continue;
                }

                AddChoiceToCurrentPanel(new ActionPanelCityMailGoods(Owner, MapManager, ListActionMenuChoice, From, T));
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityMailTowns(Owner, MapManager, ListActionMenuChoice, From);
        }

        public override string ToString()
        {
            return "Mail";
        }
    }

    public class ActionPanelCityMailGoods : ActionPanelScrollingMenu
    {
        readonly int From;
        readonly int Destination;

        public ActionPanelCityMailGoods(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, int From, int Destination)
            : base("CityMailGoods", Owner, MapManager, ListActionMenuChoice)
        {
            this.From = From;
            this.Destination = Destination;
        }

        public override void OnSelect()
        {
            ClearChoices();
            TownBook Book = TownLife.Book;
            if (Book == null)
            {
                return;
            }

            Dictionary<string, int> DicPile = Book.Pile(From, MapManager.Home.Pantry);
            bool Any = false;
            if (DicPile != null)
            {
                foreach (KeyValuePair<string, int> MailStack in DicPile)
                {
                    if (MailStack.Value <= 0)
                    {
                        continue;
                    }

                    Any = true;
                    AddChoiceToCurrentPanel(new ActionPanelCityMailSend(Owner, MapManager, ListActionMenuChoice, From, Destination, MailStack.Key, MailStack.Value));
                }
            }

            if (!Any)
            {
                AddChoiceToCurrentPanel(new ActionPanelCityLine(Owner, MapManager, ListActionMenuChoice, "Nothing stored"));
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityMailGoods(Owner, MapManager, ListActionMenuChoice, From, Destination);
        }

        public override string ToString()
        {
            TownBook Book = TownLife.Book;
            if (Book == null || Destination < 0 || Destination >= Book.Towns.Count)
            {
                return "To";
            }

            return Book.Towns[Destination].Name;
        }
    }

    public class ActionPanelCityMailSend : ActionPanelLifeSimPlayer
    {
        readonly int From;
        readonly int Destination;
        readonly string Item;
        readonly int Count;

        public ActionPanelCityMailSend(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, int From, int Destination, string Item, int Count)
            : base("CityMailSend", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.From = From;
            this.Destination = Destination;
            this.Item = Item;
            this.Count = Count;
        }

        public override void OnSelect()
        {
            TownLife.Post(From, Destination, Item, Count);
            CloseMenus();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCityMailSend(Owner, MapManager, ListActionMenuChoice, From, Destination, Item, Count);
        }

        public override string ToString()
        {
            return Item + " " + Count.ToString();
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
