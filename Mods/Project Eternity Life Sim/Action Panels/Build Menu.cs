using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelBuildMenu : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "BuildMenu";
        private const int SaveGameOption = 3;

        int Tab;
        int Cursor;
        int Category;
        int Focus;
        int Assign;
        readonly string[] ArrayTabLabel;
        readonly string[] ArrayPauseOption;
        readonly string[] ArrayDeviceLabel;
        readonly string[] ArraySplitSideLabel;
        int Side;
        readonly PlayerOneDevices[] ArrayDeviceChoice;

        public ActionPanelBuildMenu(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            ArrayTabLabel = new string[] { "Pause", "Buy", "Build", "Character" };
            ArrayPauseOption = new string[] { "Resume", "Player assignation", "Split side", "Save Game" };
            ArrayDeviceLabel = new string[] { "Keyboard", "Gamepad 1", "Keyboard and Gamepad 1" };
            ArraySplitSideLabel = new string[] { "Second player on the right", "Second player on the left" };
            ArrayDeviceChoice = new PlayerOneDevices[] { PlayerOneDevices.Keyboard, PlayerOneDevices.Pad1, PlayerOneDevices.KeyboardAndPad1 };
        }

        public override void OnSelect()
        {
            Owner.Session.BuildOpen = true;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.BuildPressed())
            {
                Owner.Session.CloseBuild();
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (ActiveInputManager.InputCancelPressed() && (Tab == 1 || Tab == 2) && Focus != 0)
            {
                Focus = 0;
                Owner.EndKeys();
                return;
            }

            if (ActiveInputManager.InputCancelPressed() && Focus == 0)
            {
                Owner.Session.CloseBuild();
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.F1) || Owner.EditorPressed())
            {
                Owner.Session.ApplyKey(Microsoft.Xna.Framework.Input.Keys.F1);
                if (Owner.Session.AdminOpen)
                {
                    AddToPanelListAndSelect(ActionPanelAdminMenu.Open(Owner, MapManager, ListActionMenuChoice));
                }

                Owner.EndKeys();
                return;
            }

            if (Tab == 1 || Tab == 2)
            {
                if (BrowseCatalog())
                {
                    Owner.EndKeys();
                    return;
                }
            }
            else if (Tab == 0)
            {
                BrowsePause();
                Owner.EndKeys();
                return;
            }

            if (ActiveInputManager.InputLeftPressed())
            {
                Tab--;
                if (Tab < 0)
                {
                    Tab = ArrayTabLabel.Length - 1;
                }

                Cursor = 0;
                Category = 0;
                Focus = 0;
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                Tab = (Tab + 1) % ArrayTabLabel.Length;
                Cursor = 0;
                Category = 0;
                Focus = 0;
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                if (Cursor > 0)
                {
                    Cursor--;
                }
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                int Last;
                if (Tab == 3)
                {
                    Last = CharacterPage.Lines(Owner.Session.InformationCharacter).Count - 1;
                }
                else
                {
                    Last = 0;
                }
                if (Cursor < Last)
                {
                    Cursor++;
                }
            }
            else if (Chose())
            {
                Confirm();
            }

            Owner.EndKeys();
        }

        void BrowsePause()
        {
            if (Focus == 3)
            {
                if (ActiveInputManager.InputCancelPressed())
                {
                    Focus = 1;
                    Cursor = 2;
                    return;
                }

                if (ActiveInputManager.InputUpPressed() && Side > 0)
                {
                    Side--;
                }
                else if (ActiveInputManager.InputDownPressed() && Side < ArraySplitSideLabel.Length - 1)
                {
                    Side++;
                }
                else if (Chose())
                {
                    MapManager.SecondPlayerOnLeft = Side == 1;
                    Focus = 1;
                    Cursor = 2;
                }

                return;
            }

            if (Focus == 2)
            {
                if (ActiveInputManager.InputCancelPressed())
                {
                    Focus = 1;
                    Cursor = 1;
                    return;
                }

                if (ActiveInputManager.InputUpPressed() && Assign > 0)
                {
                    Assign--;
                }
                else if (ActiveInputManager.InputDownPressed() && Assign < ArrayDeviceChoice.Length - 1)
                {
                    Assign++;
                }
                else if (Chose())
                {
                    MapManager.SetPlayerOne(ArrayDeviceChoice[Assign]);
                    Focus = 1;
                    Cursor = 1;
                }

                return;
            }

            if (Focus == 0)
            {
                if (ActiveInputManager.InputLeftPressed())
                {
                    Tab--;
                    if (Tab < 0)
                    {
                        Tab = ArrayTabLabel.Length - 1;
                    }

                    Cursor = 0;
                    Focus = 0;
                }
                else if (ActiveInputManager.InputRightPressed())
                {
                    Tab = (Tab + 1) % ArrayTabLabel.Length;
                    Cursor = 0;
                    Focus = 0;
                }
                else if (ActiveInputManager.InputDownPressed() || Chose())
                {
                    Focus = 1;
                    Cursor = 0;
                }

                return;
            }

            if (ActiveInputManager.InputCancelPressed())
            {
                Focus = 0;
                return;
            }

            if (ActiveInputManager.InputUpPressed())
            {
                if (Cursor > 0)
                {
                    Cursor--;
                }
                else
                {
                    Focus = 0;
                }

                return;
            }

            if (ActiveInputManager.InputDownPressed())
            {
                if (Cursor < ArrayPauseOption.Length - 1)
                {
                    Cursor++;
                }

                return;
            }

            if (Chose())
            {
                if (Cursor == SaveGameOption)
                {
                    MapManager.RequestManualSave();
                    return;
                }

                if (Cursor <= 0)
                {
                    Owner.Session.CloseBuild();
                    RemoveFromPanelList(this);
                    return;
                }

                if (Cursor == 2)
                {
                    Focus = 3;
                    if (MapManager.SecondPlayerOnLeft)
                    {
                        Side = 1;
                    }
                    else
                    {
                        Side = 0;
                    }
                    return;
                }

                Focus = 2;
                Assign = 0;
                for (int A = 0; A < ArrayDeviceChoice.Length; A++)
                {
                    if (ArrayDeviceChoice[A] == MapManager.PlayerOneChoice)
                    {
                        Assign = A;
                    }
                }
            }
        }

        bool BrowseCatalog()
        {
            bool Surfaces = Tab == 2;
            int PageCount;
            if (Surfaces)
            {
                PageCount = WallCatalog.Pages.Length;
            }
            else
            {
                PageCount = BuildCatalog.HouseholdPages.Length;
            }
            if (Category < 0 || Category >= PageCount)
            {
                Category = 0;
            }

            int Last;
            if (Surfaces)
            {
                Last = WallCatalog.In(WallCatalog.Pages[Category]).Count - 1;
            }
            else
            {
                Last = BuildCatalog.In(BuildCatalog.HouseholdPages[Category], MapManager.Home).Count - 1;
            }
            if (Cursor > Last)
            {
                if (Last < 0)
                {
                    Cursor = 0;
                }
                else
                {
                    Cursor = Last;
                }
            }

            if (ActiveInputManager.InputLeftPressed())
            {
                if (Focus == 0)
                {
                    return false;
                }

                Category--;
                if (Category < 0)
                {
                    Category = PageCount - 1;
                }

                Cursor = 0;
                Focus = 1;
                return true;
            }

            if (ActiveInputManager.InputRightPressed())
            {
                if (Focus == 0)
                {
                    return false;
                }

                Category = (Category + 1) % PageCount;
                Cursor = 0;
                Focus = 1;
                return true;
            }

            if (ActiveInputManager.InputUpPressed())
            {
                if (Focus == 3)
                {
                    Focus = 2;
                }
                else if (Focus == 2 && Cursor > 0)
                {
                    Cursor--;
                }
                else
                {
                    Focus = 0;
                    return true;
                }

                return true;
            }

            if (ActiveInputManager.InputDownPressed())
            {
                if (Focus == 0)
                {
                    Focus = 1;
                }
                else if (Focus == 1)
                {
                    Focus = 2;
                }
                else if (Focus == 2 && Cursor < Last)
                {
                    Cursor++;
                }
                else
                {
                    Focus = 3;
                }

                return true;
            }

            if (Chose())
            {
                if (Focus == 3)
                {
                    OpenCursor(null, !Surfaces, Surfaces);
                }
                else if (Focus >= 1 && Last >= 0)
                {
                    OpenCursor(Chosen(Surfaces), false, false);
                }
                else
                {
                    Focus = 1;
                }

                return true;
            }

            if (Focus != 0 && Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.G))
            {
                OpenCursor(null, !Surfaces, Surfaces);
                return true;
            }

            return Focus != 0;
        }

        bool Chose()
        {
            return ActiveInputManager.InputConfirmPressed() || Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.Enter);
        }

        void Confirm()
        {
            if (Tab == 0)
            {
                Owner.Session.CloseBuild();
                RemoveFromPanelList(this);
                return;
            }

            if (Tab == 1 || Tab == 2)
            {
                Focus = 1;
                return;
            }

            string[] ArrayPage = PageOf(Tab);
            if (ArrayPage == null || ArrayPage.Length == 0)
            {
                return;
            }

            if (Cursor < 0)
            {
                Cursor = 0;
            }
            else if (Cursor >= ArrayPage.Length)
            {
                Cursor = ArrayPage.Length - 1;
            }

            AddToPanelListAndSelect(new ActionPanelBuildCursor(Owner, MapManager, ListActionMenuChoice, ArrayPage[Cursor]));
        }

        string Chosen(bool Surfaces)
        {
            if (Surfaces)
            {
                List<SurfaceItem> ListStock = WallCatalog.In(WallCatalog.Pages[Category]);
                if (Cursor < 0 || Cursor >= ListStock.Count)
                {
                    return null;
                }

                return ListStock[Cursor].Name;
            }

            List<CatalogItem> ListCards = BuildCatalog.In(BuildCatalog.HouseholdPages[Category], MapManager.Home);
            if (Cursor < 0 || Cursor >= ListCards.Count)
            {
                return null;
            }

            return ListCards[Cursor].Name;
        }

        void OpenCursor(string Item, bool Grabbing, bool Deleting)
        {
            AddToPanelListAndSelect(new ActionPanelBuildCursor(Owner, MapManager, ListActionMenuChoice, Item, Grabbing, Deleting));
        }

        string[] PageOf(int Index)
        {
            return null;
        }

        protected override void OnCancelPanel()
        {
            Owner.Session.CloseBuild();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBuildMenu(Owner, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int X = 40;
            for (int T = 0; T < ArrayTabLabel.Length; T++)
            {
                Color Ink;
                if (T == Tab)
                {
                    Ink = Color.Yellow;
                }
                else
                {
                    Ink = Color.White;
                }
                TextHelper.DrawText(g, ArrayTabLabel[T], new Vector2(X, 20), Ink);
                X += 140;
            }

            string[] ArrayPage = PageOf(Tab);
            int Funds;
            if (Owner.Session == null)
            {
                Funds = 0;
            }
            else
            {
                Funds = Owner.Session.Funds;
            }
            if (Tab == 1 && Focus != 0)
            {
                BuildCatalog.Draw(g, BuildCatalog.HouseholdPages[Category], Cursor, Focus == 3, Funds, false);
                TextHelper.DrawText(g, "Left Right categories    Up Down items    Enter buy    G grab    Cancel back", new Vector2(80, 40), Color.White);
                return;
            }

            if (Tab == 2 && Focus != 0)
            {
                WallCatalog.Draw(g, WallCatalog.Pages[Category], Cursor, Focus == 3, Funds);
                TextHelper.DrawText(g, "Left Right categories    Up Down items    Enter place    G delete    Cancel back", new Vector2(80, 40), Color.White);
                return;
            }

            if (Tab == 1 || Tab == 2)
            {
                string SelectedText;

                if (Tab == 1)
                {
                    SelectedText = "Buy";
                }
                else
                {
                    SelectedText = "Build";
                }

                TextHelper.DrawText(g, SelectedText, new Vector2(40, 70), Color.White);
                TextHelper.DrawText(g, "Enter opens the catalog", new Vector2(40, 98), Color.LightGray);
            }
            else             if (Tab == 0)
            {
                if (Focus == 3)
                {
                    int Y = 70;
                    for (int S = 0; S < ArraySplitSideLabel.Length; S++)
                    {
                        string Line;
                        if (S == Side)
                        {
                            Line = "> " + ArraySplitSideLabel[S];
                        }
                        else
                        {
                            Line = ArraySplitSideLabel[S];
                        }
                        TextHelper.DrawText(g, Line, new Vector2(40, Y), Color.White);
                        Y += 28;
                    }

                    TextHelper.DrawText(g, "Enter applies it", new Vector2(40, Y + 12), Color.LightGray);
                }
                else if (Focus == 2)
                {
                    int Y = 70;
                    for (int A = 0; A < ArrayDeviceLabel.Length; A++)
                    {
                        string Line;
                        if (A == Assign)
                        {
                            Line = "> " + ArrayDeviceLabel[A];
                        }
                        else
                        {
                            Line = ArrayDeviceLabel[A];
                        }
                        TextHelper.DrawText(g, Line, new Vector2(40, Y), Color.White);
                        Y += 28;
                    }

                    TextHelper.DrawText(g, "Enter applies it", new Vector2(40, Y + 12), Color.LightGray);
                }
                else
                {
                    int Y = 70;
                    for (int P = 0; P < ArrayPauseOption.Length; P++)
                    {
                        string Line;
                        if (Focus != 0 && P == Cursor)
                        {
                            Line = "> " + ArrayPauseOption[P];
                        }
                        else
                        {
                            Line = ArrayPauseOption[P];
                        }
                        TextHelper.DrawText(g, Line, new Vector2(40, Y), Color.White);
                        Y += 28;
                    }
                }
            }
            else if (ArrayPage != null)
            {
                int Y = 70;
                for (int P = 0; P < ArrayPage.Length; P++)
                {
                    string Line;
                    if (P == Cursor)
                    {
                        Line = "> " + ArrayPage[P];
                    }
                    else
                    {
                        Line = ArrayPage[P];
                    }
                    TextHelper.DrawText(g, Line, new Vector2(40, Y), Color.White);
                    Y += 28;
                }

                TextHelper.DrawText(g, "Enter aims it from above", new Vector2(40, Y + 12), Color.LightGray);
            }
            else
            {
                List<string> ListLines = CharacterPage.Lines(Owner.Session.InformationCharacter);
                int Visible = System.Math.Max(1, (g.GraphicsDevice.Viewport.Height - 120) / 24);
                Cursor = System.Math.Min(Cursor, System.Math.Max(0, ListLines.Count - Visible));
                TextHelper.DrawText(g, "Up/Down scroll    Hold Tab / D-pad Up in play for needs", new Vector2(40, 46), Color.LightGray);
                int Y = 70;
                for (int L = Cursor; L < ListLines.Count && L < Cursor + Visible; L++)
                {
                    TextHelper.DrawText(g, ListLines[L], new Vector2(40, Y), Color.White);
                    Y += 24;
                }

                if (ListLines.Count > Visible)
                {
                    TextHelper.DrawText(g, (Cursor + 1) + "-" + System.Math.Min(ListLines.Count, Cursor + Visible) + " / " + ListLines.Count, new Vector2(40, g.GraphicsDevice.Viewport.Height - 30), Color.LightGray);
                }
            }
        }
    }
}
