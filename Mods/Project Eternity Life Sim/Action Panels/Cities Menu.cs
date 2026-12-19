using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelCities : ActionPanelLifeSimPlayer
    {
        public ActionPanelCities(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("Cities", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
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
                AddChoiceToCurrentPanel(new ActionPanelCityAim(Owner, MapManager, ListActionMenuChoice, Town.X, Town.Z, Town.Name));
                List<TownPerson> ListHere = Book.Group(T);
                for (int H = 0; H < ListHere.Count; H++)
                {
                    if (!ListHere[H].Playable)
                    {
                        continue;
                    }

                    string Label = Book.Towns[T].Name + ": " + ListHere[H].Name;
                    AddChoiceToCurrentPanel(new ActionPanelCityPerson(Owner, MapManager, ListActionMenuChoice, ListHere[H].Id, Label));
                }
            }

            List<TownPerson> ListRoad = Book.OnTheRoad();
            for (int R = 0; R < ListRoad.Count; R++)
            {
                if (!ListRoad[R].Playable)
                {
                    continue;
                }

                AddChoiceToCurrentPanel(new ActionPanelCityPerson(Owner, MapManager, ListActionMenuChoice, ListRoad[R].Id, "Traveling: " + ListRoad[R].Name));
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

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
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
            return new ActionPanelCities(Owner, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float MarkX = 0f;
            float MarkZ = 0f;
            string MarkName = null;
            bool Marked = false;
            if (ActionMenuCursor >= 0 && ActionMenuCursor < ListNextChoice.Count)
            {
                Marked = Spot(ListNextChoice[ActionMenuCursor], out MarkX, out MarkZ, out MarkName);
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
            IslandMap.Draw(g, IslandMap.Sheet(g.GraphicsDevice.Viewport, FinalMenuX + ActionMenuWidth), Who, MarkX, MarkZ, Marked, MarkName);
            DrawNextChoice(g);
        }

        internal static bool Spot(ActionPanel Row, out float X, out float Z, out string Name)
        {
            X = 0f;
            Z = 0f;
            Name = null;
            ActionPanelCityAim Town = Row as ActionPanelCityAim;
            if (Town != null)
            {
                X = Town.X;
                Z = Town.Z;
                Name = Town.Called;
                return true;
            }

            ActionPanelCityPerson Person = Row as ActionPanelCityPerson;
            if (Person == null || TownLife.Book == null)
            {
                return false;
            }

            TownPerson Found = TownLife.Book.Find(Person.PersonId);
            if (Found == null)
            {
                return false;
            }

            X = Found.X;
            Z = Found.Z;
            Name = Found.Name;
            return true;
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
            RemoveAllSubActionPanels();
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

    public class ActionPanelCityPerson : ActionPanelLifeSimPlayer
    {
        readonly string Id;
        readonly string Label;

        public string PersonId
        {
            get
            {
                return Id;
            }
        }

        public ActionPanelCityPerson(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Id, string Label)
            : base("CityPerson", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Id = Id;
            this.Label = Label;
        }

        public override void OnSelect()
        {
            AddChoiceToCurrentPanel(new ActionPanelCityRide(Owner, MapManager, ListActionMenuChoice, Id));
            AddChoiceToCurrentPanel(new ActionPanelCityControl(Owner, MapManager, ListActionMenuChoice, Id));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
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
            return new ActionPanelCityPerson(Owner, MapManager, ListActionMenuChoice, Id, Label);
        }

        public override string ToString()
        {
            return Label;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float MarkX;
            float MarkZ;
            string MarkName;
            bool Marked = ActionPanelCities.Spot(this, out MarkX, out MarkZ, out MarkName);
            PlayerCharacter Who;
            if (Owner.Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Owner.Session.Controlled;
            }
            IslandMap.Draw(g, IslandMap.Sheet(g.GraphicsDevice.Viewport, FinalMenuX + ActionMenuWidth), Who, MarkX, MarkZ, Marked, MarkName);
            DrawNextChoice(g);
        }
    }

    public class ActionPanelCityAim : ActionPanelLifeSimPlayer
    {
        public readonly float X;
        public readonly float Z;
        public readonly string Called;

        public ActionPanelCityAim(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, float X, float Z, string Called)
            : base("CityAim", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.X = X;
            this.Z = Z;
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
                RemoveAllSubActionPanels();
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
            return new ActionPanelCityAim(Owner, MapManager, ListActionMenuChoice, X, Z, Called);
        }

        public override string ToString()
        {
            return Called;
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
                RemoveAllSubActionPanels();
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
            RemoveAllSubActionPanels();
            if (Who != null)
            {
                Owner.ControlCharacter(Who);
            }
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
            RemoveAllSubActionPanels();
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

    public class ActionPanelCityCarryPeople : ActionPanelLifeSimPlayer
    {
        readonly int Town;

        public ActionPanelCityCarryPeople(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, int Town)
            : base("CityCarryPeople", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Town = Town;
        }

        public override void OnSelect()
        {
            TownBook Book = TownLife.Book;
            if (Book == null)
            {
                return;
            }

            List<TownPerson> ListHere = Book.Group(Town);
            for (int H = 0; H < ListHere.Count; H++)
            {
                if (!ListHere[H].Playable)
                {
                    continue;
                }

                AddChoiceToCurrentPanel(new ActionPanelCityCarryTowns(Owner, MapManager, ListActionMenuChoice, ListHere[H].Id, Town));
            }

            if (ListHere.Count == 0)
            {
                AddChoiceToCurrentPanel(new ActionPanelCityLine(Owner, MapManager, ListActionMenuChoice, "Nobody here"));
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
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
            return new ActionPanelCityCarryPeople(Owner, MapManager, ListActionMenuChoice, Town);
        }

        public override string ToString()
        {
            return "Carry";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            DrawNextChoice(g);
        }
    }

    public class ActionPanelCityCarryTowns : ActionPanelLifeSimPlayer
    {
        readonly string Id;
        readonly int From;

        public ActionPanelCityCarryTowns(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Id, int From)
            : base("CityCarryTowns", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Id = Id;
            this.From = From;
        }

        public override void OnSelect()
        {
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

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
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

        public override void Draw(CustomSpriteBatch g)
        {
            DrawNextChoice(g);
        }
    }

    public class ActionPanelCityCarryGoods : ActionPanelLifeSimPlayer
    {
        readonly string Id;
        readonly int From;
        readonly int Destination;

        public ActionPanelCityCarryGoods(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Id, int From, int Destination)
            : base("CityCarryGoods", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Id = Id;
            this.From = From;
            this.Destination = Destination;
        }

        public override void OnSelect()
        {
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

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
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

        public override void Draw(CustomSpriteBatch g)
        {
            DrawNextChoice(g);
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
            RemoveAllSubActionPanels();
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

    public class ActionPanelCityMailTowns : ActionPanelLifeSimPlayer
    {
        readonly int From;

        public ActionPanelCityMailTowns(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, int From)
            : base("CityMailTowns", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.From = From;
        }

        public override void OnSelect()
        {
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

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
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
            return new ActionPanelCityMailTowns(Owner, MapManager, ListActionMenuChoice, From);
        }

        public override string ToString()
        {
            return "Mail";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            DrawNextChoice(g);
        }
    }

    public class ActionPanelCityMailGoods : ActionPanelLifeSimPlayer
    {
        readonly int From;
        readonly int Destination;

        public ActionPanelCityMailGoods(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, int From, int Destination)
            : base("CityMailGoods", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.From = From;
            this.Destination = Destination;
        }

        public override void OnSelect()
        {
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

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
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

        public override void Draw(CustomSpriteBatch g)
        {
            DrawNextChoice(g);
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
            TownLife.Post(From, Destination, Item, Count, TownLife.Now(MapManager));
            RemoveAllSubActionPanels();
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
