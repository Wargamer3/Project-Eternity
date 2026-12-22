using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The menu at the door of a house of the village (CRemovalMenu): go in, or give the house to someone of the train and take it back. The Chinese Stand
    /// has no inside.
    /// </summary>
    public class VillageHouseMenu
    {
        public enum MenuResults { None, Closed, Enter }

        private enum Steps { Command, List, MoveAsk, ReturnAsk, Refusal, Empty }

        private const int CommandEnter = 0;
        private const int CommandLeft = 54;
        private const int CommandTop = 146;
        private const float SlideRate = 4f;

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;

        /// <summary>
        /// The menu's messages, and the system's for each townsperson.
        /// </summary>
        private const int MessageCommands = 2400;
        private const int MessageResidentCommands = 2402;
        private const int MessageStandOffset = 30;
        private const int MessageMoveAsk = 2403;
        private const int MessageReturnAsk = 2405;
        private const int MessageNobody = 2406;

        /// <summary>
        /// The place the message bank leaves for the house's name.
        /// </summary>
        private const string EmptyName = "\"\"";

        private static readonly Rectangle TitleSource = new Rectangle(120, 636, 178, 24);
        private static readonly Rectangle ListTitleSource = new Rectangle(380, 674, 124, 18);
        private const int ListTitleLeft = 62;
        private const int TitleLeft = 30;
        private const int TitleTop = 24;
        private static readonly Vector2 ListInPlace = new Vector2(14f, 60f);
        private static readonly Vector2 ListOutPlace = new Vector2(-280f, 60f);
        private static readonly Vector2 HouseInPlace = new Vector2(248f, 68f);
        private static readonly Vector2 HouseOutPlace = new Vector2(540f, 68f);
        private static readonly Vector2 CultureInPlace = new Vector2(241f, 298f);
        private static readonly Vector2 CultureOutPlace = new Vector2(540f, 298f);
        private static readonly Vector2 PersonInPlace = new Vector2(240f, 26f);
        private static readonly Vector2 PersonOutPlace = new Vector2(540f, 26f);

        /// <summary>
        /// The person's window (npcwd): its pieces on the sheet, drawn as wide and high as the window.
        /// </summary>
        private const int FrameLeft = 193;
        private static readonly int[] ArrayFrameSourceWidth = { 36, 8, 34 };
        private static readonly int[] ArrayFrameSourceHeight = { 75, 6, 19, 6, 31 };
        private static readonly int[] ArrayFrameWidth = { 36, 190, 34 };
        private static readonly int[] ArrayFrameHeight = { 75, 140, 19, 110, 31 };
        private const int NameCenter = 130;
        private const int NameTop = 23;
        private const int AbilityLeft = 20;
        private const int AbilityTop = 240;
        private const int LineHeight = 24;

        /// <summary>
        /// The person turning in the window.
        /// </summary>
        private static readonly Rectangle PersonPlace = new Rectangle(14, 52, 236, 170);
        private const string StandMotion = "立ち";
        private const float PersonFieldOfView = 0.4f;
        private const float PersonRoom = 1.15f;
        private const float PersonTurnSpeed = 0.02f;

        private readonly BrightSky2Interface Interface;
        private readonly VillageEditMenu EditMenu;
        private readonly VillageMap Map;
        private readonly VillageResidents Residents;
        private readonly DarkCloud2Townspeople Townspeople;
        private readonly MenuMessageBank PeopleMessages;
        private readonly Texture2D FrameSheet;
        private readonly VillageMenuList List;
        private readonly List<DarkCloud2Townsperson> ListWaiting;

        private VillagePlacedPart House;
        private Steps Step;
        private Vector2 HousePosition;
        private Vector2 CulturePosition;
        private Vector2 PersonPosition;
        private StoryEventCharacter Person;
        private float PersonHeight;
        private float PersonTurn;
        private int UpdateCount;

        public bool IsOpen;

        /// <summary>
        /// Who the window shows, 0 for nobody: the screen gives their model with SetPerson.
        /// </summary>
        public int ShownResident;

        /// <summary>
        /// The system's sounds the update asks for.
        /// </summary>
        public readonly List<int> ListSound;

        public VillageHouseMenu(GraphicsDevice Device, BrightSky2Interface Interface, VillageEditMenu EditMenu, VillageMap Map, VillageResidents Residents,
            DarkCloud2Townspeople Townspeople, MenuMessageBank PeopleMessages, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.EditMenu = EditMenu;
            this.Map = Map;
            this.Residents = Residents;
            this.Townspeople = Townspeople;
            this.PeopleMessages = PeopleMessages;
            FrameSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder,
                BrightSky2Content.CharacterMenuPictureName), ListLoadError);
            List = new VillageMenuList(string.Empty, ListTitleSource, ListTitleLeft, 0, false);
            List.InPlace = ListInPlace;
            List.OutPlace = ListOutPlace;
            ListWaiting = new List<DarkCloud2Townsperson>();
            ListSound = new List<int>();
            IsOpen = false;
            ShownResident = VillagePlacedPart.NoResident;
        }

        public void Open(VillagePlacedPart NewHouse)
        {
            House = NewHouse;
            IsOpen = true;
            UpdateCount = 0;
            ListSound.Clear();
            List.Position = ListOutPlace;
            HousePosition = HouseOutPlace;
            CulturePosition = CultureOutPlace;
            PersonPosition = PersonOutPlace;
            Person = null;
            ShownResident = VillagePlacedPart.NoResident;
            OpenCommands(0);
        }

        /// <summary>
        /// The model of ShownResident.
        /// </summary>
        public void SetPerson(StoryEventCharacter NewPerson)
        {
            Person = NewPerson;
            PersonTurn = 0f;
            if (Person == null)
            {
                return;
            }

            PersonHeight = Person.GetRestHeight();
            Person.SetPosition(Vector3.Zero);
            Person.SetRotation(Vector3.Zero);
            Person.SetMotion(StandMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
        }

        private bool IsStand
        {
            get
            {
                return House.Part.Number == VillagePart.ChineseStand;
            }
        }

        private void OpenCommands(int StartCursor)
        {
            Step = Steps.Command;
            int MessageNumber = MessageCommands;
            if (House.Resident != VillagePlacedPart.NoResident)
            {
                MessageNumber = MessageResidentCommands;
            }

            if (IsStand)
            {
                MessageNumber += MessageStandOffset;
                StartCursor = 0;
            }

            List<DarkCloud2ItemCommand> ListCommand = new List<DarkCloud2ItemCommand>();
            foreach (string Line in EditMenu.Messages.GetText(MessageNumber).Split('\n'))
            {
                ListCommand.Add(new DarkCloud2ItemCommand(ListCommand.Count, Line));
            }

            EditMenu.Commands.OpenCommandsAt(ListCommand, CommandLeft, CommandTop, StartCursor);
        }

        private void OpenList()
        {
            ListWaiting.Clear();
            ListWaiting.AddRange(Residents.GetWaiting());
            if (ListWaiting.Count == 0)
            {
                Step = Steps.Empty;
                EditMenu.Commands.OpenNotice(EditMenu.Messages.GetText(MessageNobody));
                return;
            }

            Step = Steps.List;
            List.Clear();
            foreach (DarkCloud2Townsperson ActiveTownsperson in ListWaiting)
            {
                List.Add(ActiveTownsperson.Name, VillageMenuList.NoCount);
            }

            List.Move(0);
            EditMenu.Commands.Close();
            ShownResident = ListWaiting[List.Cursor].Number;
        }

        /// <summary>
        /// One update of the menu, and what the party chose with it.
        /// </summary>
        public MenuResults Update(VillageMenuPad Pad)
        {
            ++UpdateCount;
            ListSound.Clear();
            MenuResults Result = MenuResults.None;
            switch (Step)
            {
                case Steps.Command:
                    Result = UpdateCommand(Pad);
                    break;

                case Steps.List:
                    UpdateList(Pad);
                    break;

                case Steps.MoveAsk:
                    Result = UpdateMoveAsk(Pad);
                    break;

                case Steps.ReturnAsk:
                    Result = UpdateReturnAsk(Pad);
                    break;

                default:
                    if (UpdateWindow(Pad) == ActionCommandWindow.WindowResults.Closed)
                    {
                        ListSound.Add(SoundDecide);
                        CloseNotice();
                    }
                    break;
            }

            StepBoards();
            if (Result != MenuResults.None)
            {
                IsOpen = false;
                EditMenu.Commands.Close();
            }

            return Result;
        }

        private void CloseNotice()
        {
            if (Step == Steps.Empty)
            {
                OpenCommands(1);
                return;
            }

            Step = Steps.List;
        }

        private ActionCommandWindow.WindowResults UpdateWindow(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults WindowResult = EditMenu.Commands.Update(Pad.IsUpPressed, Pad.IsDownPressed, Pad.IsLeftPressed, Pad.IsRightPressed,
                Pad.IsConfirmPressed, Pad.IsCancelPressed);
            if (WindowResult == ActionCommandWindow.WindowResults.Cursor)
            {
                ListSound.Add(SoundCursor);
            }

            return WindowResult;
        }

        private MenuResults UpdateCommand(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults WindowResult = UpdateWindow(Pad);
            if (WindowResult == ActionCommandWindow.WindowResults.Cancelled)
            {
                ListSound.Add(SoundCancel);
                return MenuResults.Closed;
            }

            if (WindowResult != ActionCommandWindow.WindowResults.Chosen)
            {
                return MenuResults.None;
            }

            ListSound.Add(SoundDecide);
            if (EditMenu.Commands.Cursor == CommandEnter && !IsStand)
            {
                return MenuResults.Enter;
            }

            if (House.Resident == VillagePlacedPart.NoResident)
            {
                OpenList();
                return MenuResults.None;
            }

            Step = Steps.ReturnAsk;
            DarkCloud2Townsperson Resident = Townspeople.GetTownsperson(House.Resident);
            EditMenu.Commands.OpenAsk(ActionCommandWindow.Fill(EditMenu.Messages.GetText(MessageReturnAsk), Resident.Name, 0), 1);
            return MenuResults.None;
        }

        private void UpdateList(VillageMenuPad Pad)
        {
            if (List.Move(Pad.GetLineStep(VillageMenuList.ShownLineCount)))
            {
                ListSound.Add(SoundCursor);
                ShownResident = ListWaiting[List.Cursor].Number;
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                OpenCommands(1);
                return;
            }

            if (!Pad.IsConfirmPressed)
            {
                return;
            }

            DarkCloud2Townsperson Chosen = ListWaiting[List.Cursor];
            if (!Residents.IsAccepted(House, Chosen.Number))
            {
                ListSound.Add(SoundCancel);
                Step = Steps.Refusal;
                EditMenu.Commands.OpenNotice(PeopleMessages.GetText(DarkCloud2Townsperson.GetMessageNumber(Chosen.Number, DarkCloud2Townsperson.MessageRefusal)));
                return;
            }

            ListSound.Add(SoundDecide);
            Step = Steps.MoveAsk;
            string Text = ActionCommandWindow.Fill(EditMenu.Messages.GetText(MessageMoveAsk), Chosen.Name, 0);
            EditMenu.Commands.OpenAsk(Text.Replace(EmptyName, "\"" + House.Part.Name + "\""), 1);
        }

        private MenuResults UpdateMoveAsk(VillageMenuPad Pad)
        {
            switch (UpdateWindow(Pad))
            {
                case ActionCommandWindow.WindowResults.Yes:
                    ListSound.Add(SoundDecide);
                    Map.SetResident(House, ListWaiting[List.Cursor].Number);
                    return MenuResults.Closed;

                case ActionCommandWindow.WindowResults.No:
                    ListSound.Add(SoundCancel);
                    Step = Steps.List;
                    break;
            }

            return MenuResults.None;
        }

        private MenuResults UpdateReturnAsk(VillageMenuPad Pad)
        {
            switch (UpdateWindow(Pad))
            {
                case ActionCommandWindow.WindowResults.Yes:
                    ListSound.Add(SoundDecide);
                    Map.SetResident(House, VillagePlacedPart.NoResident);
                    return MenuResults.Closed;

                case ActionCommandWindow.WindowResults.No:
                    ListSound.Add(SoundCancel);
                    OpenCommands(1);
                    break;
            }

            return MenuResults.None;
        }

        private bool IsListShown()
        {
            return Step == Steps.List || Step == Steps.MoveAsk || Step == Steps.Refusal;
        }

        private void StepBoards()
        {
            bool IsListIn = IsListShown();
            List.Step(IsListIn);
            Vector2 HouseTarget = HouseInPlace;
            Vector2 CultureTarget = CultureInPlace;
            Vector2 PersonTarget = PersonOutPlace;
            if (IsListIn)
            {
                HouseTarget = HouseOutPlace;
                CultureTarget = CultureOutPlace;
                PersonTarget = PersonInPlace;
            }

            HousePosition += (HouseTarget - HousePosition) / SlideRate;
            CulturePosition += (CultureTarget - CulturePosition) / SlideRate;
            PersonPosition += (PersonTarget - PersonPosition) / SlideRate;
            PersonTurn = MathHelper.WrapAngle(PersonTurn + PersonTurnSpeed);
        }

        /// <summary>
        /// One tick of the person's motion.
        /// </summary>
        public void StepPerson(ActionSounds Sounds)
        {
            if (Person != null)
            {
                Person.SetRotation(new Vector3(0f, PersonTurn, 0f));
                Person.Step(Sounds);
            }
        }

        public void Draw(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect, DungeonLighting Lighting)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            EditMenu.DrawBack(g, UpdateCount);
            g.End();
            EditMenu.Boards.DrawList(g, List, Step == Steps.List);
            EditMenu.DrawHouse(g, House, HousePosition, CulturePosition, VillageAnalysis.GetCulturePoint(Map, House), 0f);
            DrawPersonWindow(g);
            if (Person != null)
            {
                DrawPerson(g.GraphicsDevice, gameTime, ModelEffect, Lighting);
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Texture2D Sheet = EditMenu.Painter.GetSheet(BrightSky2Content.VillageMenuPictureName);
            if (Sheet != null)
            {
                g.Draw(Sheet, new Rectangle(TitleLeft, TitleTop, TitleSource.Width, TitleSource.Height), TitleSource, Color.White);
            }

            if (Step == Steps.List)
            {
                Point HandPlace = VillageEditMenu.GetListHandPlace(List);
                EditMenu.Window.DrawSelectCursor(g, HandPlace.X, HandPlace.Y, UpdateCount, 128);
            }

            g.End();
            EditMenu.Commands.Draw(g);
        }

        private void DrawPersonWindow(CustomSpriteBatch g)
        {
            if (FrameSheet == null || PersonPosition.X >= BrightSky2Interface.ScreenWidth || ShownResident == VillagePlacedPart.NoResident)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            int Y = (int)PersonPosition.Y;
            int SourceY = 0;
            for (int R = 0; R < ArrayFrameHeight.Length; ++R)
            {
                int X = (int)PersonPosition.X;
                int SourceX = FrameLeft;
                for (int C = 0; C < ArrayFrameWidth.Length; ++C)
                {
                    g.Draw(FrameSheet, new Rectangle(X, Y, ArrayFrameWidth[C], ArrayFrameHeight[R]),
                        new Rectangle(SourceX, SourceY, ArrayFrameSourceWidth[C], ArrayFrameSourceHeight[R]), Color.White);
                    X += ArrayFrameWidth[C];
                    SourceX += ArrayFrameSourceWidth[C];
                }

                Y += ArrayFrameHeight[R];
                SourceY += ArrayFrameSourceHeight[R];
            }

            string Name = Townspeople.GetTownsperson(ShownResident).Name;
            DrawText(g, Name, (int)PersonPosition.X + NameCenter - Interface.Font.GetTextWidth(Name) / 2, (int)PersonPosition.Y + NameTop);
            string[] ArrayLine = PeopleMessages.GetText(DarkCloud2Townsperson.GetMessageNumber(ShownResident, DarkCloud2Townsperson.MessageAbility)).Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                DrawText(g, ArrayLine[L], (int)PersonPosition.X + AbilityLeft, (int)PersonPosition.Y + AbilityTop + L * LineHeight);
            }

            g.End();
        }

        private void DrawText(CustomSpriteBatch g, string Text, int X, int Y)
        {
            Interface.Font.DrawText(g, Text, X, Y, 128, 128, 128, 128);
        }

        private void DrawPerson(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, DungeonLighting Lighting)
        {
            Viewport ScreenView = g.Viewport;
            float ScaleX = ScreenView.Width / (float)BrightSky2Interface.ScreenWidth;
            float ScaleY = ScreenView.Height / (float)BrightSky2Interface.MenuHeight;
            Rectangle Place = new Rectangle(ScreenView.X + (int)((PersonPosition.X + PersonPlace.X) * ScaleX), ScreenView.Y + (int)((PersonPosition.Y + PersonPlace.Y) * ScaleY),
                (int)(PersonPlace.Width * ScaleX), (int)(PersonPlace.Height * ScaleY));
            if (Place.Right > ScreenView.X + ScreenView.Width || PersonHeight <= 0f)
            {
                return;
            }

            Vector3 Middle = new Vector3(0f, PersonHeight / 2f, 0f);
            float Distance = PersonHeight / 2f * PersonRoom / (float)Math.Tan(PersonFieldOfView / 2f);
            Matrix View = Matrix.CreateLookAt(Middle + new Vector3(0f, 0f, Distance), Middle, Vector3.Up);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(PersonFieldOfView, ScreenView.AspectRatio / BrightSky2Interface.ScreenWidth * BrightSky2Interface.MenuHeight
                * PersonPlace.Width / PersonPlace.Height, Distance / 10f, Distance * 4f);

            g.Viewport = new Viewport(Place);
            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.Default;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearWrap;
            Person.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
            g.Viewport = ScreenView;
        }
    }
}
