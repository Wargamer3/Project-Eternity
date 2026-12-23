using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelPracticeMenu : ActionPanelLifeSimPlayer
    {
        public ActionPanelPracticeMenu(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("Practice", Owner, MapManager, ListActionMenuChoice, false)
        {
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            AddChoiceToCurrentPanel(new ActionPanelPracticeStride(Owner, MapManager, ListActionMenuChoice));
            AddChoiceToCurrentPanel(new ActionPanelPracticeStrike(Owner, MapManager, ListActionMenuChoice));
            foreach (string VersatileType in GetVersatileTypes())
            {
                AddChoiceToCurrentPanel(new ActionPanelPracticeTypedStrike(Owner, MapManager, ListActionMenuChoice, VersatileType));
            }

            AddChoiceToCurrentPanel(new ActionPanelPracticeEndTurn(Owner, MapManager, ListActionMenuChoice));
            AddChoiceToCurrentPanel(new ActionPanelPracticeLog(Owner, MapManager, ListActionMenuChoice));
            AddChoiceToCurrentPanel(new ActionPanelPracticeLeave(Owner, MapManager, ListActionMenuChoice));
            if (ActionMenuCursor >= ListNextChoice.Count)
            {
                ActionMenuCursor = 0;
            }

            Watch();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.TakeToolKeys(this))
            {
                return;
            }

            if (Owner.Session == null || Owner.Session.Practice == null)
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Watch();
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }

            Owner.EndKeys();
        }

        private List<string> GetVersatileTypes()
        {
            if (Owner.Session == null || Owner.Session.Practice == null || Owner.Session.Practice.Fighter == null)
            {
                return new List<string>();
            }

            return PracticeMath.GetVersatileTypes(Owner.Session.Practice.Fighter, Owner.Session.Practice.Fighter.Combat.EquippedWeapon());
        }

        void Watch()
        {
            if (Owner.Session != null && Owner.Session.Practice != null)
            {
                Owner.Session.WatchFight(Owner.Session.Practice.Fighter);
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
            return new ActionPanelPracticeMenu(Owner, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            PracticeEncounter Fight;
            if (Owner.Session == null)
            {
                Fight = null;
            }
            else
            {
                Fight = Owner.Session.Practice;
            }
            if (Fight == null)
            {
                return;
            }

            string Line = "Actions " + Fight.ActionsLeft + "    Dummy " + Fight.HP + "/" + PracticeEncounter.StartingHP;
            if (!string.IsNullOrEmpty(Fight.LastResult))
            {
                Line += "    " + Fight.LastResult;
            }

            TextHelper.DrawText(g, Line, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Up/Down choose    Enter confirm", new Vector2(40, 76), Color.LightGray);
            DrawNextChoice(g);
        }
    }

    public class ActionPanelPracticeStride : ActionPanelLifeSimPlayer
    {
        public ActionPanelPracticeStride(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("PracticeStride", Owner, MapManager, ListActionMenuChoice, false)
        {
        }

        public override void OnSelect()
        {
            PracticeEncounter Fight;
            if (Owner.Session == null)
            {
                Fight = null;
            }
            else
            {
                Fight = Owner.Session.Practice;
            }
            if (Fight == null)
            {
                RemoveFromPanelList(this);
                return;
            }

            if (Fight.ActionsLeft <= 0)
            {
                Fight.LastResult = "No actions left.";
                RemoveFromPanelList(this);
                return;
            }

            if (PracticeMath.Busy(Fight.Fighter))
            {
                Fight.LastResult = "Still moving.";
                RemoveFromPanelList(this);
                return;
            }

            Fight.LastResult = "Choose a place to stride.";
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.TakeToolKeys(this))
            {
                return;
            }

            PracticeEncounter Fight;
            if (Owner.Session == null)
            {
                Fight = null;
            }
            else
            {
                Fight = Owner.Session.Practice;
            }
            ActionPanelLifeCursor Cursor = ListActionMenuChoice.GetMainPanel() as ActionPanelLifeCursor;
            if (Fight == null || Cursor == null)
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Fight.Fighter);
            Cursor.MoveAim(gameTime);
            if (ActiveInputManager.InputCancelPressed() || Owner.KeyPressed(Keys.Back))
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                TryStride(Fight, Cursor);
                RemoveFromPanelList(this);
            }

            Owner.EndKeys();
        }

        void TryStride(PracticeEncounter Fight, ActionPanelLifeCursor Cursor)
        {
            if (Fight.ActionsLeft <= 0)
            {
                Fight.LastResult = "No actions left.";
                return;
            }

            if (PracticeMath.Busy(Fight.Fighter))
            {
                Fight.LastResult = "Still moving.";
                return;
            }

            if (!Cursor.HasTarget)
            {
                Fight.LastResult = "No surface under pointer.";
                return;
            }

            MapInfo Map = Owner.Cursor.CurrentMapInfo;
            Vector3 Spot = Cursor.WalkTarget();
            if (!GiveStrideOrder(Fight.Fighter, Spot, Map, Fight.Dummy))
            {
                Fight.LastResult = "Can't stride there.";
                return;
            }

            Fight.ActionsLeft--;
            Fight.LastResult = "Stride. " + Fight.ActionsLeft + " actions left.";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPracticeStride(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Stride";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            PracticeEncounter Fight;
            if (Owner.Session == null)
            {
                Fight = null;
            }
            else
            {
                Fight = Owner.Session.Practice;
            }
            string Line = "Enter strides. Cancel returns.";
            if (Fight != null && !string.IsNullOrEmpty(Fight.LastResult))
            {
                Line += "  " + Fight.LastResult;
            }

            TextHelper.DrawText(g, Line, new Vector2(40, 48), Color.LightGray);
        }

        // Orders the fighter to walk to the spot when the path fits in one stride.
        private static bool GiveStrideOrder(PlayerCharacter Fighter, Vector3 Spot, MapInfo Map, FurnitureItem Dummy)
        {
            if (Fighter == null || Map == null)
            {
                return false;
            }

            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!CharacterJourney.AppendTravelSteps(Fighter, Map, Spot, ListSteps, FurnitureUse.GetFurnitureNavigationCuts(Dummy, Map)))
            {
                return false;
            }

            if (!PracticeMath.StrideFits(PracticeMath.PathLength(ListSteps), PracticeMath.StrideUnits(Fighter)))
            {
                return false;
            }

            Fighter.Orders.GiveOrder("Stride", ListSteps);
            return true;
        }
    }

    public class ActionPanelPracticeStrike : ActionPanelLifeSimPlayer
    {
        public ActionPanelPracticeStrike(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("PracticeStrike", Owner, MapManager, ListActionMenuChoice, false)
        {
        }

        public override void OnSelect()
        {
            if (Owner.Session != null)
            {
                Owner.Session.StrikePractice();
            }

            if (Owner.Session == null || Owner.Session.Practice != null)
            {
                RemoveFromPanelList(this);
            }
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelPracticeStrike(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Strike";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelPracticeTypedStrike : ActionPanelLifeSimPlayer
    {
        readonly string RequestedType;

        public ActionPanelPracticeTypedStrike(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string RequestedType)
            : base("PracticeTypedStrike", Owner, MapManager, ListActionMenuChoice, false)
        {
            this.RequestedType = RequestedType;
        }

        public override void OnSelect()
        {
            if (Owner.Session != null)
            {
                Owner.Session.StrikePractice(RequestedType);
            }

            if (Owner.Session == null || Owner.Session.Practice != null)
            {
                RemoveFromPanelList(this);
            }
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelPracticeTypedStrike(Owner, MapManager, ListActionMenuChoice, RequestedType);
        }

        public override string ToString()
        {
            if (string.IsNullOrEmpty(RequestedType))
            {
                return "Strike";
            }

            return char.ToUpper(RequestedType[0]) + RequestedType.Substring(1);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelPracticeEndTurn : ActionPanelLifeSimPlayer
    {
        public ActionPanelPracticeEndTurn(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("PracticeEndTurn", Owner, MapManager, ListActionMenuChoice, false)
        {
        }

        public override void OnSelect()
        {
            if (Owner.Session != null)
            {
                Owner.Session.EndPracticeTurn();
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelPracticeEndTurn(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "End Turn";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelPracticeLog : ActionPanelLifeSimPlayer
    {
        public ActionPanelPracticeLog(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("PracticeLog", Owner, MapManager, ListActionMenuChoice, false)
        {
        }

        public override void OnSelect()
        {
            PlayerCharacter Who;
            if (Owner.Session != null && Owner.Session.Practice != null)
            {
                Who = Owner.Session.Practice.Fighter;
            }
            else
            {
                Who = null;
            }
            if (Who != null)
            {
                AddToPanelListAndSelect(new ActionPanelViewLogs(Owner, MapManager, ListActionMenuChoice, Who, null, null, ActionPanelViewLogs.LogViews.Journal));
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelPracticeLog(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Log";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelPracticeLeave : ActionPanelLifeSimPlayer
    {
        public ActionPanelPracticeLeave(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("PracticeLeave", Owner, MapManager, ListActionMenuChoice, false)
        {
        }

        public override void OnSelect()
        {
            if (Owner.Session != null)
            {
                Owner.Session.EndPractice();
            }
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelPracticeLeave(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Leave";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
