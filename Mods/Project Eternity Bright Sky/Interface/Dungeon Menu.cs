using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The dungeon menu's icon bar (BattleMenuCursor and BattleMenuDraw in dungeon mode): Item, Weapon, Allies, GeoramaParts, Leave dungeon
    /// and Options, then the Manuals once Toan has the Manual (IsManualOwned). The icons slide in from the left while the scene darkens to half.
    /// Up or Left and Down or Right move the hand, Confirm opens the icon's page and Cancel slides the icons out. A page sends the other icons
    /// off the left edge and lifts the chosen one to its corner; closing it brings them back. GeoramaParts shows the Atla board of the dungeon's
    /// town, whose chips may be set there but whose parts are only placed in the town. The dungeon waits while the menu shows.
    /// </summary>
    public class DungeonMenu
    {
        public enum MenuStates { Closed, Appear, Main, PageOpen, Page, PageClose, Exit }

        public enum MenuPages { Item, Weapon, Allies, GeoramaParts, LeaveDungeon, Options, Move, Save, Manual, Quests }

        /// <summary>
        /// The dungeon's six slots; the town has seven (BtlDrawTbl: Item, Weapon, Allies, GeoramaParts, Move, Save, Options), and both one more
        /// for the Manuals (GetGameFlagForManualMenu). The notebook of the villagers' quests comes last. BattleMenuAppear and ToFromSelect count the icons as arrived once six have.
        /// </summary>
        public const int IconCount = 6;
        public const int MaximumSlotCount = 9;
        private const int ArrivedIconCount = 6;

        private const float AppearStartX = -150f;
        private const int AppearStartY = 0x30;
        private const int IconSpacing = 0x28;
        private const float AppearEaseX = 4f;
        private const float AppearEaseY = 4.2f;
        private const float AppearSnap = 3.4f;
        private const float AppearMaximumTicks = 19f;
        private const float ExitX = -198f;
        private const float ExitTicks = 20f;
        private const float SlideEase = 4f;
        private const float SlideSnap = 2f;
        private const float HiddenX = -258f;
        private const int HiddenY = 0x48;
        private const int IconFadeStep = 10;
        private const int SceneBrightness = 0x40;
        private const int SceneFadeStep = 4;
        private const int HelpAlphaRise = 9;
        private const int HelpAlphaFall = 8;
        private const int ItemPageTicks = 0x11;
        private const int MovePageTicks = 0x14;
        private const int MovePageOpenAlphaStep = 6;
        private const int MovePageCloseAlphaStep = 8;
        private const float CursorEase = 4f;
        private const int CursorOffsetX = 0x2C;
        private const int MainStartCursorX = 64;
        private const int MainStartCursorY = 54;
        private const int BackCursorOffsetX = 40;
        private const int BackCursorOffsetY = 20;
        private const int IconWidth = 0x30;
        private const int IconHeight = 0x20;
        private const int SelectedIconWidth = 0x38;
        private const int SelectedIconHeight = 0x28;
        private const int SelectedIconShift = 10;
        private const int LabelOffsetX = 0x40;
        private const int SelectedLabelOffsetX = 0x44;
        private const int BracketOffsetX = 18;
        private const int BracketOffsetY = 8;
        private const int BracketExtraWidth = 0x4A;
        private const int BracketHeight = 0x22;
        private const int HelpWindowX = 318;
        private const int HelpWindowY = 320;
        private const float HelpWindowColumns = 15.6f;
        private const float HelpWindowRows = 2.7f;
        private const int HelpTextX = HelpWindowX + 20;
        private const int HelpTextY = HelpWindowY + 12;
        private const int HelpRows = 4;
        private const int LimitTextX = 0x44;
        private const int LimitTextY = 0x156;
        private const int LimitRows = 3;

        /// <summary>
        /// MenuIcon[LANG_USA] for the dungeon's icons 0, 1, 2, 3, 7 and 4 (0x2945A0 in the executable): where each icon is taken from the
        /// stay frame sheet when selected and when not, and its label's rectangle.
        /// </summary>
        private static readonly int[] ArrayIconSelectedU;
        private static readonly int[] ArrayIconSelectedV;
        private static readonly int[] ArrayIconU;
        private static readonly int[] ArrayIconV;
        private static readonly int[] ArrayLabelU;
        private static readonly int[] ArrayLabelV;
        private static readonly int[] ArrayLabelWidth;
        private static readonly int[] ArrayLabelHeight;

        /// <summary>
        /// ToFromSelect: where the chosen icon waits while its page shows.
        /// </summary>
        private static readonly int[] ArrayPageIconX;
        private static readonly int[] ArrayPageIconY;

        /// <summary>
        /// The help messages of allmenu.mes the icons show (MenuIcon's help_mes_no); Leave dungeon shows 0x1B, 0x1C or 0xF by how Toan would
        /// leave (DrawBattleMain).
        /// </summary>
        private static readonly string[] ArrayHelp;
        private static readonly string[] ArrayLeaveHelp;

        /// <summary>
        /// The town's Move help inside a house (allmenu.mes 0x13) and its question (0x137).
        /// </summary>
        private const string InteriorOutHelp = "\"Go outside\"\nLeave this building.";
        private const string InteriorOutQuestion = "Go outside the \nbuilding?";
        private const int InteriorOutArt = 9;

        /// <summary>
        /// The notebook has the Manuals' book, and its name in the game's letters.
        /// </summary>
        private const string QuestLabel = "Quests";
        private const int QuestLabelShiftY = 7;

        private static readonly MenuPages[] ArrayDungeonSlot = { MenuPages.Item, MenuPages.Weapon, MenuPages.Allies, MenuPages.GeoramaParts,
            MenuPages.LeaveDungeon, MenuPages.Options };
        private static readonly MenuPages[] ArrayTownSlot = { MenuPages.Item, MenuPages.Weapon, MenuPages.Allies, MenuPages.GeoramaParts, MenuPages.Move,
            MenuPages.Save, MenuPages.Options };
        private static readonly MenuPages[] ArrayDungeonManualSlot = { MenuPages.Item, MenuPages.Weapon, MenuPages.Allies, MenuPages.GeoramaParts,
            MenuPages.LeaveDungeon, MenuPages.Options, MenuPages.Manual };
        private static readonly MenuPages[] ArrayTownManualSlot = { MenuPages.Item, MenuPages.Weapon, MenuPages.Allies, MenuPages.GeoramaParts, MenuPages.Move,
            MenuPages.Save, MenuPages.Options, MenuPages.Manual };

        private readonly BrightSkyInterface Interface;
        private readonly PlayerPad Pad;
        private readonly ItemMenu ItemPage;
        private readonly WeaponMenu WeaponPage;
        private readonly EscapeMenu LeavePage;
        private readonly AlliesMenu AlliesPage;
        private readonly OptionMenu OptionPage;

        /// <summary>
        /// The town's Save page (InitMenuSave(SAVE)) and GeoramaParts page (the Atla board in warning mode); the screen writes the save.
        /// </summary>
        public readonly SaveBoardMenu SaveBoard;
        public readonly AtlaBoard AtlaPage;

        /// <summary>
        /// The Manuals page, whose messages the screen gives.
        /// </summary>
        public readonly ManualPage Manual;

        /// <summary>
        /// The quests' notebook, with the quests and whether there is one, both given by the screen before the menu opens.
        /// </summary>
        public readonly QuestPage Quests;
        public bool HasQuests;
        public List<VillagerQuestEntry> ListQuest;

        /// <summary>
        /// The town's Move page outside a house: the world map, with what the screen gave it to show (PrepareWorldMap).
        /// </summary>
        public readonly WorldMapPage WorldMap;
        private CharacterModel WorldMapModel;
        private int WorldMapCurrentMap;
        private bool[] ArrayWorldMapVisited;
        private bool[] ArrayWorldMapReachable;

        /// <summary>
        /// allmenu.mes (the options' and the board's help), atrames.bin and the part names' SystemMes, given by the screen.
        /// </summary>
        public byte[] ArrayMenuMessage;
        public byte[] ArrayBoardMessage;
        public byte[] ArraySystemMessage;

        /// <summary>
        /// WeaponRules' story flag, given by the screen before the menu opens.
        /// </summary>
        public bool IsSerpentSwordFree;

        /// <summary>
        /// Whether Toan has the Manual, given by the screen before the menu opens.
        /// </summary>
        public bool IsManualOwned;
        private MenuPages[] ArraySlotPage;
        private bool IsTown;

        /// <summary>
        /// Whether an ally can take Toan's place in town, which the game never lets.
        /// </summary>
        public bool CanChangeInTown;
        private bool IsInInterior;
        private GeoramaGround Ground;
        private GraphicsDevice Device;

        /// <summary>
        /// The picture under the menu, which the weapon page fades into toward its sides; the screen gives it each frame.
        /// </summary>
        public Texture2D Scene;
        private readonly float[] ArrayIconX;
        private readonly float[] ArrayIconY;

        private DungeonPlayer Player;
        private DungeonPartyMember[] ArrayMember;
        private int CurrentMember;
        private int MonsterCount;
        private DungeonLimitZone.LimitZones LimitZone;
        private MenuPages Page;
        private float EffectTicks;
        private int PageTicks;
        private int HelpAlpha;
        private bool IsHelpReady;
        private bool IsLeavePageAsking;
        private int BracketPhase;

        public MenuStates State;
        public int Selected;
        public Vector2 CursorPosition;
        public int VibeTicks;

        /// <summary>
        /// Set when Yes was chosen on the Leave dungeon page: the menu closes at once and Toan leaves the dungeon.
        /// </summary>
        public bool IsLeaving;

        /// <summary>
        /// Set when the Allies page changed character: the menu closes at once and ChangedMember takes over (BtMenuLoadChara, ExitBattleMenu(1)).
        /// </summary>
        public bool IsChangingCharacter;
        public int ChangedMember;

        static DungeonMenu()
        {
            //By MenuPages: icons 0, 1, 2, 3, 7 (Leave dungeon), 4 (Options), 8 (Move, the world map's), 5 (Save) and 6 (Manuals); the Move icon
            //inside a house is 0xC (Go outside), the last entry.
            ArrayIconSelectedU = new int[] { 0x246, 0x20C, 0x1D2, 0x198, 0x78, 0x124, 0x40, 0x15E, 0xA0, 0x108 };
            ArrayIconSelectedV = new int[] { 0, 0, 0, 0, 0, 0, 0, 0, 0x84, 0xAC };
            ArrayIconU = new int[] { 0x250, 0x220, 0x1F0, 0x1C0, 0xD0, 0x160, 0xA0, 0x190, 0x1A, 0xD8 };
            ArrayIconV = new int[] { 0x28, 0x28, 0x28, 0x28, 0x28, 0x28, 0x28, 0x28, 0x48, 0xA4 };
            ArrayLabelU = new int[] { 0x1E0, 0x1E0, 0x22E, 0x1E0, 0x1E0, 0x170, 0x140, 0x170, 0x1F1, 0x210 };
            ArrayLabelV = new int[] { 0x48, 0x66, 0x66, 0xA2, 0xC0, 0x66, 0x84, 0x48, 0x84, 0x48 };
            ArrayLabelWidth = new int[] { 0x30, 0x4E, 0x4B, 0x8E, 0x98, 0x4B, 0xAA, 0x35, 0x5C, 0x70 };
            ArrayLabelHeight = new int[] { 0x1E, 0x1E, 0x1E, 0x1E, 0x1E, 0x1E, 0x1E, 0x1E, 0x1E, 0x1E };

            //ToFromSelect's home[], by slot.
            ArrayPageIconX = new int[] { 70, 100, 86, 50, 90, 94, 80, 70, 70 };
            ArrayPageIconY = new int[] { 28, 48, 38, 40, 40, 30, 40, 28, 28 };

            //allmenu.mes 0x0B to 0x10, 0x11, 0x18 and 0x1A, with its colour codes as GaijiFont's marks.
            ArrayHelp = new string[]
            {
                "\"Item\"\nUse current item or\nSet active items.",
                "\"Weapon\"\nChange and customize\nweapons.",
                "\"Allies\"\nChange controllable\ncharacter.",
                "\"GeoramaParts\"\nCheck acquired\ngeorama parts.",
                "\"Leave dungeon\"\n~4available~0\nEscape from dungeon.",
                "\"Options\"\nChange game\nconfigurations.",
                "\"Go to other areas\"\nMove to other areas\non the map.",
                "\"Save\"\nSave game progress.",
                "\"Manuals\"\nInstruction on controls.",
                "\"Quests\"\nSee what the villagers\nasked for.",
            };

            //By EscapeMenu.EscapeModes: allmenu.mes 0x1B, 0x1C and 0x0F.
            ArrayLeaveHelp = new string[]
            {
                "\"Leave Dungeon\"\n~3Call Fairy King,leave\nDungeon~4(pay 1/2 the $)~0",
                "\"Leave Dungeon\"~4Powder\n~3Use \"EscapePowder\" &\nleave Dungeon.~0",
                ArrayHelp[(int)MenuPages.LeaveDungeon],
            };
        }

        /// <summary>
        /// Set when Yes was chosen on the town's Go outside page: the menu closes at once and Toan leaves the house.
        /// </summary>
        public bool IsLeavingInterior;

        /// <summary>
        /// Set when a place was chosen on the world map: the menu ends at once and the town jumps to JumpMap (the game's map number).
        /// </summary>
        public bool IsJumping;
        public int JumpMap;

        public DungeonMenu(BrightSkyInterface Interface, PlayerPad Pad, ItemMenu ItemPage, WeaponMenu WeaponPage, EscapeMenu LeavePage, AlliesMenu AlliesPage, OptionMenu OptionPage)
        {
            CanChangeInTown = false;
            this.Pad = Pad;
            this.Interface = Interface;
            this.ItemPage = ItemPage;
            this.WeaponPage = WeaponPage;
            this.LeavePage = LeavePage;
            this.AlliesPage = AlliesPage;
            this.OptionPage = OptionPage;
            SaveBoard = new SaveBoardMenu(Interface);
            AtlaPage = new AtlaBoard(Interface);
            Manual = new ManualPage(Interface);
            Quests = new QuestPage(Interface);
            HasQuests = false;
            ListQuest = new List<VillagerQuestEntry>();
            WorldMap = new WorldMapPage(Interface);
            WorldMapModel = null;
            ArrayWorldMapVisited = new bool[WorldMapPage.PlaceCount];
            ArrayWorldMapReachable = new bool[WorldMapPage.PlaceCount];
            ArraySlotPage = ArrayDungeonSlot;
            ArrayMember = new DungeonPartyMember[0];
            CurrentMember = 0;
            ArrayIconX = new float[MaximumSlotCount];
            ArrayIconY = new float[MaximumSlotCount];
            State = MenuStates.Closed;
            CursorPosition = Vector2.Zero;
        }

        public bool IsOpen
        {
            get
            {
                return State != MenuStates.Closed;
            }
        }

        /// <summary>
        /// The menu goes at once, what its pages hold put back, as the game takes the player away from it.
        /// </summary>
        public void CloseAtOnce()
        {
            if (ItemPage.IsOpen)
            {
                ItemPage.Close();
            }

            WeaponPage.CloseAtOnce();
            State = MenuStates.Closed;
        }

        /// <summary>
        /// BattleMenuInit: the icons wait off the left edge, one row apart, and the hand starts on Item. MonsterCount is how many monsters
        /// are left on the floor, which decides how Toan may leave. ArrayMember is the party by character index, CurrentMember the one controlled.
        /// LimitZone is the floor's zone, which the bar names and which may keep the Allies page or the weapon from changing.
        /// </summary>
        public void Open(DungeonPlayer Player, int MonsterCount, DungeonPartyMember[] ArrayMember, int CurrentMember, DungeonLimitZone.LimitZones LimitZone)
        {
            IsTown = false;
            IsInInterior = false;
            Ground = null;
            ArraySlotPage = ArrayDungeonSlot;
            if (IsManualOwned)
            {
                ArraySlotPage = ArrayDungeonManualSlot;
            }

            Begin(Player, MonsterCount, ArrayMember, CurrentMember, LimitZone);
        }

        /// <summary>
        /// The Atla board of the dungeon's town (cur_georama) for the menu just opened in a dungeon; null keeps GeoramaParts refused.
        /// </summary>
        public void SetDungeonBoard(GeoramaGround Board, GraphicsDevice Device)
        {
            Ground = Board;
            this.Device = Device;
        }

        /// <summary>
        /// Whether the dungeon's Atla board shows, whose memories change the music while the dungeon waits.
        /// </summary>
        public bool IsDungeonBoardShown
        {
            get
            {
                return !IsTown && IsPageShown(MenuPages.GeoramaParts);
            }
        }

        /// <summary>
        /// BattleMenuInit in town mode (from the town's Triangle): the town's seven slots, its Move page by whether Toan is in a house, and the
        /// ground of the town whose Atla board the GeoramaParts page opens on.
        /// </summary>
        public void OpenTown(DungeonPlayer Player, DungeonPartyMember[] ArrayMember, int CurrentMember, bool IsInInterior, GeoramaGround Ground,
            GraphicsDevice Device)
        {
            IsTown = true;
            this.IsInInterior = IsInInterior;
            this.Ground = Ground;
            this.Device = Device;
            ArraySlotPage = ArrayTownSlot;
            if (IsManualOwned)
            {
                ArraySlotPage = ArrayTownManualSlot;
            }

            SaveBoard.LoadSheets(Device, new List<string>());
            Begin(Player, 0, ArrayMember, CurrentMember, DungeonLimitZone.LimitZones.None);
        }

        /// <summary>
        /// The world map's region model, the map Toan stands on (the game's number) and, by place, whether it was visited and whether Bright Sky
        /// can go there; a null model keeps the Move icon refused outside a house.
        /// </summary>
        public void PrepareWorldMap(CharacterModel Model, int CurrentMap, bool[] ArrayVisited, bool[] ArrayReachable)
        {
            WorldMapModel = Model;
            WorldMapCurrentMap = CurrentMap;
            Array.Copy(ArrayVisited, ArrayWorldMapVisited, WorldMapPage.PlaceCount);
            Array.Copy(ArrayReachable, ArrayWorldMapReachable, WorldMapPage.PlaceCount);
        }

        /// <summary>
        /// Whether the screen draws the world map's 3D model under the page's sprites.
        /// </summary>
        public bool IsWorldMapShown
        {
            get
            {
                return IsOpen && Page == MenuPages.Move && !IsInInterior && WorldMap.IsMapShown;
            }
        }

        /// <summary>
        /// Whether the screen draws the 3D weapons of the weapon page under the page's front sprites.
        /// </summary>
        public bool IsWeaponPageShown
        {
            get
            {
                return IsPageShown(MenuPages.Weapon);
            }
        }

        /// <summary>
        /// How many icons the bar shows.
        /// </summary>
        public int SlotCount
        {
            get
            {
                return ArraySlotPage.Length;
            }
        }

        /// <summary>
        /// These slots, with the notebook's after them when there is one.
        /// </summary>
        private MenuPages[] AddQuestSlot(MenuPages[] ArrayGameSlot)
        {
            if (!HasQuests)
            {
                return ArrayGameSlot;
            }

            MenuPages[] ArraySlot = new MenuPages[ArrayGameSlot.Length + 1];
            Array.Copy(ArrayGameSlot, ArraySlot, ArrayGameSlot.Length);
            ArraySlot[ArrayGameSlot.Length] = MenuPages.Quests;
            return ArraySlot;
        }

        private void Begin(DungeonPlayer Player, int MonsterCount, DungeonPartyMember[] ArrayMember, int CurrentMember, DungeonLimitZone.LimitZones LimitZone)
        {
            this.Player = Player;
            this.MonsterCount = MonsterCount;
            this.LimitZone = LimitZone;
            this.ArrayMember = ArrayMember;
            this.CurrentMember = CurrentMember;
            ArraySlotPage = AddQuestSlot(ArraySlotPage);
            IsChangingCharacter = false;
            IsLeavingInterior = false;
            IsJumping = false;
            ChangedMember = CurrentMember;
            LeavePage.Open(Player, MonsterCount, Vector2.Zero);
            for (int I = 0; I < SlotCount; ++I)
            {
                ArrayIconX[I] = AppearStartX;
                ArrayIconY[I] = I * IconSpacing + AppearStartY;
            }

            State = MenuStates.Appear;
            Selected = 0;
            EffectTicks = 0f;
            HelpAlpha = 0;
            IsHelpReady = false;
            IsLeaving = false;
            IsLeavePageAsking = false;
        }

        /// <summary>
        /// GetMenuIconPos: the icons rest on an arc, each 40 below the last, moving right for the first five and back left after.
        /// </summary>
        public static Vector2 GetIconRestPosition(int Icon)
        {
            int Next = Icon + 1;
            int X = Next * 16 + 80;
            if (Next > 4)
            {
                X -= ((Icon - 4) << 5) + 16;
            }

            return new Vector2(X, Icon * 40 + 54);
        }

        public void Update()
        {
            ++VibeTicks;
            switch (State)
            {
                case MenuStates.Appear:
                    UpdateAppear();
                    break;

                case MenuStates.Main:
                    UpdateMain();
                    break;

                case MenuStates.PageOpen:
                    UpdatePageOpen();
                    break;

                case MenuStates.Page:
                    UpdatePage();
                    break;

                case MenuStates.PageClose:
                    UpdatePageClose();
                    break;

                case MenuStates.Exit:
                    UpdateExit();
                    break;
            }

            if ((Page == MenuPages.LeaveDungeon || Page == MenuPages.Move) && (State == MenuStates.PageOpen || State == MenuStates.Page || State == MenuStates.PageClose))
            {
                LeavePage.UpdateCursor();
            }

            UpdateHelpAlpha();
        }

        /// <summary>
        /// BattleMenuAppear: the icons ease a quarter of the way to their rest each frame (vertically a 4.2th) and snap within 3.4; the hand
        /// shows once all six have arrived.
        /// </summary>
        private void UpdateAppear()
        {
            int ArrivedCount = 0;
            for (int I = 0; I < SlotCount; ++I)
            {
                Vector2 Rest = GetIconRestPosition(I);
                float DistanceX = Rest.X - ArrayIconX[I];
                ArrayIconX[I] += DistanceX / AppearEaseX;
                ArrayIconY[I] += (Rest.Y - ArrayIconY[I]) / AppearEaseY;
                if (DistanceX < AppearSnap)
                {
                    ArrayIconX[I] = Rest.X;
                    ++ArrivedCount;
                }
            }

            EffectTicks = Math.Min(EffectTicks + 1f, AppearMaximumTicks);
            if (ArrivedCount >= Math.Min(SlotCount, ArrivedIconCount))
            {
                IsHelpReady = true;
                EffectTicks = 0f;
                State = MenuStates.Main;
                Selected = 0;
                CursorPosition = new Vector2(MainStartCursorX, MainStartCursorY);
            }
        }

        /// <summary>
        /// BattleMenuExit: the icons ease toward -198 and the menu closes after 20 frames.
        /// </summary>
        private void UpdateExit()
        {
            for (int I = 0; I < SlotCount; ++I)
            {
                ArrayIconX[I] += (ExitX - ArrayIconX[I]) / SlideEase;
            }

            EffectTicks += 1f;
            if (EffectTicks > ExitTicks)
            {
                State = MenuStates.Closed;
            }
        }

        /// <summary>
        /// BattleMenuSelect: the hand wraps around the icons; Cancel closes the menu.
        /// </summary>
        private void UpdateMain()
        {
            int PreviousSelected = Selected;
            if (Pad.InputUpPressed() || Pad.InputLeftPressed())
            {
                Selected = (Selected + SlotCount - 1) % SlotCount;
            }

            if (Pad.InputRightPressed() || Pad.InputDownPressed())
            {
                Selected = (Selected + 1) % SlotCount;
            }

            if (PreviousSelected != Selected)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }

            Vector2 Rest = GetIconRestPosition(Selected);
            CursorPosition += (new Vector2(Rest.X - CursorOffsetX, Rest.Y) - CursorPosition) / CursorEase;

            if (Pad.InputConfirmPressed())
            {
                OpenPage(ArraySlotPage[Selected]);
            }
            else if (Pad.InputCancelPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                State = MenuStates.Exit;
            }
        }

        private void OpenPage(MenuPages NewPage)
        {
            switch (NewPage)
            {
                case MenuPages.GeoramaParts:
                    if (Ground == null)
                    {
                        Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                        return;
                    }
                    break;

                case MenuPages.Move:
                    if (!IsInInterior && WorldMapModel == null)
                    {
                        Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                        return;
                    }
                    break;

                //BattleMenuSelect: a zone for one character refuses the Allies page.
                case MenuPages.Allies:
                    if (!IsTown && DungeonLimitZone.IsSingleCharacter(LimitZone))
                    {
                        Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                        return;
                    }
                    break;
            }

            Page = NewPage;
            PageTicks = 0;
            if (Page == MenuPages.LeaveDungeon)
            {
                PageTicks = 1;
                LeavePage.Open(Player, MonsterCount, CursorPosition);
            }
            else if (Page == MenuPages.Move && IsInInterior)
            {
                PageTicks = 1;
                LeavePage.OpenTownQuestion(Player, InteriorOutQuestion, CursorPosition);
            }
            else if (Page == MenuPages.Move)
            {
                WorldMap.Open(WorldMapModel, WorldMapCurrentMap, ArrayWorldMapVisited, ArrayWorldMapReachable, ArraySystemMessage, ArrayMenuMessage, false);
            }
            else if (Page == MenuPages.Allies)
            {
                AlliesPage.Open(Player, ArrayMember, CurrentMember);
                AlliesPage.IsViewOnly = IsTown && !CanChangeInTown;
            }
            else if (Page == MenuPages.Options)
            {
                OptionPage.Open();
            }
            else if (Page == MenuPages.Save)
            {
                SaveBoard.Open(SaveBoardMenu.MenuModes.Save, BrightSkySaveFile.ReadAll(), BrightSkySaveFile.ReadLastSlot(), ArrayMenuMessage);
            }
            else if (Page == MenuPages.Manual)
            {
                Manual.Open(Device, new List<string>());
            }
            else if (Page == MenuPages.Quests)
            {
                Quests.Open(ListQuest);
            }
            else if (Page == MenuPages.GeoramaParts)
            {
                AtlaBoard.OpenModes OpenMode = AtlaBoard.OpenModes.View;
                if (IsTown)
                {
                    OpenMode = AtlaBoard.OpenModes.Warn;
                }

                AtlaPage.Open(Device, Ground, OpenMode, ArrayBoardMessage, ArrayMenuMessage, ArraySystemMessage, new List<string>());
            }
            else if (Page == MenuPages.Weapon)
            {
                WeaponPage.Open(ArrayMember, CurrentMember, LimitZone, IsSerpentSwordFree);
            }

            IsLeavePageAsking = false;
            State = MenuStates.PageOpen;
            EffectTicks = 0f;
            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        /// <summary>
        /// The item page waits until the icons have moved and 17 frames have passed (ITEM_MENU_STATE_OPEN); the Leave dungeon page fades in
        /// over 20 (MENU_MOVE_STATE_OPEN).
        /// </summary>
        private void UpdatePageOpen()
        {
            EffectTicks += 1f;
            bool IsArrived = SlideIcons(false);
            if (IsBoardPage())
            {
                UpdateBoardPage(0, IsArrived);
                if (IsArrived)
                {
                    State = MenuStates.Page;
                    EffectTicks = 0f;
                    PageTicks = 0;
                }

                return;
            }

            if (Page == MenuPages.LeaveDungeon || Page == MenuPages.Move)
            {
                if (IsArrived && PageTicks > MovePageTicks)
                {
                    State = MenuStates.Page;
                    IsLeavePageAsking = true;
                    EffectTicks = 0f;
                    PageTicks = 0;
                    return;
                }

                ++PageTicks;
                return;
            }

            if (Page == MenuPages.Allies)
            {
                AlliesPage.Update();
                if (IsArrived && AlliesPage.IsOpened)
                {
                    State = MenuStates.Page;
                    EffectTicks = 0f;
                    PageTicks = 0;
                    AlliesPage.StartSelect();
                }

                return;
            }

            if (Page == MenuPages.Weapon)
            {
                WeaponPage.Update();
                if (IsArrived && WeaponPage.State == WeaponMenu.PageStates.Opened)
                {
                    State = MenuStates.Page;
                    EffectTicks = 0f;
                    PageTicks = 0;
                    WeaponPage.StartSelect();
                }

                return;
            }

            ++PageTicks;
            if (IsArrived && PageTicks >= ItemPageTicks)
            {
                State = MenuStates.Page;
                EffectTicks = 0f;
                PageTicks = 0;
                ItemPage.IsSerpentSwordFree = IsSerpentSwordFree;
                ItemPage.Open(Player, ArrayMember, CurrentMember);
            }
        }

        private void UpdatePage()
        {
            if (IsBoardPage())
            {
                UpdateBoardPage(ShopBoardMenu.GetPressedPadBits(Pad), true);
                if (Page == MenuPages.Move && WorldMap.Result == WorldMapPage.PageResults.Jump)
                {
                    WorldMap.Result = WorldMapPage.PageResults.None;
                    IsJumping = true;
                    JumpMap = WorldMap.ResultMap;
                    State = MenuStates.Closed;
                    return;
                }

                if (IsBoardClosing())
                {
                    StartPageClose();
                }

                return;
            }

            if (Page == MenuPages.LeaveDungeon || Page == MenuPages.Move)
            {
                switch (LeavePage.Update())
                {
                    case EscapeMenu.PageResults.Leave:
                        if (Page == MenuPages.Move)
                        {
                            IsLeavingInterior = true;
                        }
                        else
                        {
                            IsLeaving = true;
                        }

                        State = MenuStates.Closed;
                        break;

                    case EscapeMenu.PageResults.Back:
                        StartPageClose();
                        break;
                }

                return;
            }

            if (Page == MenuPages.Allies)
            {
                switch (AlliesPage.Update())
                {
                    case AlliesMenu.PageResults.Change:
                        IsChangingCharacter = true;
                        ChangedMember = AlliesPage.ChosenMember;
                        State = MenuStates.Closed;
                        break;

                    case AlliesMenu.PageResults.Back:
                        StartPageClose();
                        break;
                }

                return;
            }

            if (Page == MenuPages.Weapon)
            {
                WeaponPage.Update();
                if (WeaponPage.State == WeaponMenu.PageStates.Closing)
                {
                    StartPageClose();
                }

                return;
            }

            ItemPage.Update();
            if (!ItemPage.IsOpen)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                StartPageClose();
            }
        }

        /// <summary>
        /// The pages that run while the icons move and close by themselves: Options, Save, the Manuals and the town's Atla board.
        /// </summary>
        private bool IsBoardPage()
        {
            return Page == MenuPages.Options || Page == MenuPages.Save || Page == MenuPages.Manual || Page == MenuPages.Quests || Page == MenuPages.GeoramaParts
                || (Page == MenuPages.Move && !IsInInterior);
        }

        /// <summary>
        /// BattleMenuOptionKey, BattleMenuSaveKey, BattleManualKey and BattleMenuAtoraKey: the page's own frame, its sound passed on.
        /// </summary>
        private void UpdateBoardPage(int PadBits, bool AreIconsArrived)
        {
            int Sound = SaveBoardMenu.NoSound;
            if (Page == MenuPages.Move)
            {
                WorldMap.Update(PadBits, AreIconsArrived);
                Sound = WorldMap.SoundToPlay;
                WorldMap.SoundToPlay = SaveBoardMenu.NoSound;
            }
            else if (Page == MenuPages.Options)
            {
                OptionPage.Update(PadBits);
                Sound = OptionPage.SoundToPlay;
                OptionPage.SoundToPlay = SaveBoardMenu.NoSound;
            }
            else if (Page == MenuPages.Save)
            {
                SaveBoard.Update(PadBits);
                Sound = SaveBoard.SoundToPlay;
                SaveBoard.SoundToPlay = SaveBoardMenu.NoSound;
            }
            else if (Page == MenuPages.Manual)
            {
                Manual.Update(PadBits);
                Sound = Manual.SoundToPlay;
                Manual.SoundToPlay = SaveBoardMenu.NoSound;
            }
            else if (Page == MenuPages.Quests)
            {
                Quests.Update(PadBits);
                Sound = Quests.SoundToPlay;
                Quests.SoundToPlay = SaveBoardMenu.NoSound;
            }
            else
            {
                AtlaPage.Update(PadBits);
                Sound = AtlaPage.SoundToPlay;
                AtlaPage.SoundToPlay = SaveBoardMenu.NoSound;
            }

            if (Sound != SaveBoardMenu.NoSound)
            {
                Player.Sounds.Play(Sound);
            }
        }

        /// <summary>
        /// OptionMenuFadeOutStart, SaveMenuEffectFadeOut, ATORA_SELECT_CLOSE: the page has begun to close and the icons come back.
        /// </summary>
        private bool IsBoardClosing()
        {
            if (Page == MenuPages.Options)
            {
                return OptionPage.IsFadingOut || !OptionPage.IsOpen;
            }

            if (Page == MenuPages.Save)
            {
                return SaveBoard.IsFadingOut || !SaveBoard.IsOpen;
            }

            if (Page == MenuPages.Manual)
            {
                return Manual.IsClosing;
            }

            if (Page == MenuPages.Quests)
            {
                return Quests.IsClosing;
            }

            if (Page == MenuPages.Move)
            {
                return WorldMap.IsClosing;
            }

            return AtlaPage.Result == AtlaBoard.BoardResults.Close;
        }

        private void StartPageClose()
        {
            State = MenuStates.PageClose;
            IsLeavePageAsking = false;
            EffectTicks = 0f;
            PageTicks = 0;
        }

        /// <summary>
        /// The icons go back to their arc; the hand returns beside the chosen one (ForBackMenu) once they arrive and the page's frames
        /// have passed: more than 17 for the item page (ITEM_MENU_STATE_CLOSE), more than 20 for the Leave dungeon page.
        /// </summary>
        private void UpdatePageClose()
        {
            EffectTicks += 1f;
            bool IsArrived = SlideIcons(true);
            bool IsDone;
            if (IsBoardPage())
            {
                UpdateBoardPage(0, IsArrived);
                IsDone = IsArrived && (Page != MenuPages.Options || !OptionPage.IsOpen) && (Page != MenuPages.Move || !WorldMap.IsOpen);
                if (IsDone && Page == MenuPages.Save)
                {
                    SaveBoard.Close();
                }
            }
            else if (Page == MenuPages.LeaveDungeon || Page == MenuPages.Move)
            {
                IsDone = IsArrived && PageTicks > MovePageTicks;
                ++PageTicks;
            }
            else if (Page == MenuPages.Allies)
            {
                AlliesPage.Update();
                ++PageTicks;
                IsDone = IsArrived && PageTicks > MovePageTicks;
            }
            else if (Page == MenuPages.Weapon)
            {
                WeaponPage.Update();
                ++PageTicks;
                IsDone = IsArrived && PageTicks > MovePageTicks;
                if (IsDone)
                {
                    WeaponPage.Close();
                }
            }
            else
            {
                ++PageTicks;
                IsDone = IsArrived && PageTicks > ItemPageTicks;
            }

            if (IsDone)
            {
                Vector2 Rest = GetIconRestPosition(Selected);
                CursorPosition = new Vector2(Rest.X - BackCursorOffsetX, Rest.Y + BackCursorOffsetY);
                EffectTicks = 0f;
                State = MenuStates.Main;
            }
        }

        /// <summary>
        /// ToFromSelect: each icon eases a quarter of the way each frame and snaps within 2, toward its arc when returning, else toward the
        /// page's corner for the chosen icon and off the left edge for the others. True once all six have arrived on both axes.
        /// </summary>
        private bool SlideIcons(bool IsReturning)
        {
            int ArrivedCount = 0;
            for (int I = 0; I < SlotCount; ++I)
            {
                Vector2 Target = GetIconRestPosition(I);
                if (!IsReturning)
                {
                    if (I == Selected)
                    {
                        Target = new Vector2(ArrayPageIconX[I], ArrayPageIconY[I]);
                    }
                    else
                    {
                        Target = new Vector2(HiddenX, I * IconSpacing + HiddenY);
                    }
                }

                float DistanceX = Target.X - ArrayIconX[I];
                float DistanceY = Target.Y - ArrayIconY[I];
                ArrayIconX[I] += DistanceX / SlideEase;
                ArrayIconY[I] += DistanceY / SlideEase;
                int ArrivedAxes = 0;
                if (Math.Abs((int)DistanceX) < SlideSnap)
                {
                    ArrayIconX[I] = Target.X;
                    ++ArrivedAxes;
                }

                if (Math.Abs((int)DistanceY) < SlideSnap)
                {
                    ArrayIconY[I] = Target.Y;
                    ++ArrivedAxes;
                }

                if (ArrivedAxes >= 2)
                {
                    ++ArrivedCount;
                }
            }

            return ArrivedCount >= Math.Min(SlotCount, ArrivedIconCount);
        }

        /// <summary>
        /// The help window fades in by 9 a frame once the icons have arrived, and out by 8 while they leave.
        /// </summary>
        private void UpdateHelpAlpha()
        {
            if (!IsHelpReady)
            {
                return;
            }

            if (State == MenuStates.Exit)
            {
                HelpAlpha = Math.Max(0, HelpAlpha - HelpAlphaFall);
            }
            else
            {
                HelpAlpha = Math.Min(BrightSkyInterface.FullIntensity, HelpAlpha + HelpAlphaRise);
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            DrawBackground(g);
            DrawFront(g);
        }

        /// <summary>
        /// BattleMenuDraw's frame image: the scene at half brightness, brighter while the icons come in and go out.
        /// </summary>
        public void DrawBackground(CustomSpriteBatch g)
        {
            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight,
                BrightSkyInterface.GetColor(0, 0, 0, BrightSkyInterface.FullIntensity - GetSceneBrightness()));
        }

        /// <summary>
        /// The weapon page's sprites under its 3D weapons.
        /// </summary>
        public void DrawWeaponPageBack(CustomSpriteBatch g)
        {
            WeaponPage.DrawBack(g, Scene);
        }

        /// <summary>
        /// Whether the item page shows, with its member's 3D figure between its two layers.
        /// </summary>
        public bool IsItemPageShown
        {
            get
            {
                return State == MenuStates.Page && Page == MenuPages.Item;
            }
        }

        /// <summary>
        /// The item page's sprites under the figure.
        /// </summary>
        public void DrawItemPageBack(CustomSpriteBatch g)
        {
            ItemPage.DrawBack(g);
        }

        /// <summary>
        /// The world map alone, as a town's way out opens it (_WORLD_MAP), with what PrepareWorldMap gave it. False without its model.
        /// </summary>
        public bool OpenDirectWorldMap()
        {
            if (WorldMapModel == null)
            {
                return false;
            }

            WorldMap.Open(WorldMapModel, WorldMapCurrentMap, ArrayWorldMapVisited, ArrayWorldMapReachable, ArraySystemMessage, ArrayMenuMessage, true);
            return true;
        }

        public void DrawDirectWorldMap(CustomSpriteBatch g)
        {
            WorldMap.Draw(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpTextX, HelpTextY);
        }

        /// <summary>
        /// The page, the help window and the icons, over the background (and the world map's 3D model, which the screen draws between).
        /// </summary>
        public void DrawFront(CustomSpriteBatch g)
        {
            switch (State)
            {
                case MenuStates.Main:
                    DrawMain(g);
                    DrawLimitMessage(g);
                    break;

                case MenuStates.PageOpen:
                case MenuStates.Page:
                case MenuStates.PageClose:
                    DrawPage(g);
                    break;
            }

            // BtlMenuDrawSpecialFlag: a memory hides the icons and the help.
            if (IsPageShown(MenuPages.GeoramaParts) && AtlaPage.IsMemoryRunning)
            {
                return;
            }

            if (State == MenuStates.Main || State == MenuStates.Exit)
            {
                DrawHelp(g);
            }
            else if (Page == MenuPages.Options)
            {
                DrawOptionHelp(g);
            }
            else if (Page == MenuPages.GeoramaParts)
            {
                DrawBoardHelp(g);
            }
            else if (IsWeaponPageShown)
            {
                Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpAlpha);
                DrawHelpLines(g, WeaponPage.GetHelpLines());
            }
            else if (IsPageShown(MenuPages.Item))
            {
                Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpAlpha);
                if (IsItemPageShown)
                {
                    DrawHelpLines(g, ItemPage.GetHelpLines());
                }
            }
            else if (IsPageShown(MenuPages.Allies))
            {
                if (!AlliesPage.IsHelpShown)
                {
                    return;
                }

                DrawAlliesHelp(g);
            }

            DrawIcons(g);
        }

        /// <summary>
        /// BattleMenuDraw redraws the scene at half its brightness, brighter while the icons come in and go out (4 a frame).
        /// </summary>
        private int GetSceneBrightness()
        {
            switch (State)
            {
                case MenuStates.Appear:
                    return Math.Max(SceneBrightness, BrightSkyInterface.FullIntensity - (int)(SceneFadeStep * EffectTicks));

                case MenuStates.Exit:
                    return Math.Min(BrightSkyInterface.FullIntensity, SceneBrightness + (int)(SceneFadeStep * EffectTicks));
            }

            return SceneBrightness;
        }

        /// <summary>
        /// DrawBattleMain: brackets around the chosen icon and its label, and the hand beside it.
        /// </summary>
        private void DrawMain(CustomSpriteBatch g)
        {
            Interface.DrawMenuBrackets(g, ArrayIconX[Selected] - BracketOffsetX, ArrayIconY[Selected] - BracketOffsetY,
                ArrayLabelWidth[GetIconArt(Selected)] + BracketExtraWidth,
                BracketHeight, BracketPhase, BrightSkyInterface.FullIntensity);
            BracketPhase = (BracketPhase + 1) % BrightSkyInterface.BracketCycle;
            Interface.DrawHand(g, (int)CursorPosition.X, (int)CursorPosition.Y, VibeTicks, BrightSkyInterface.PointingHandU);
        }

        /// <summary>
        /// DrawBattleMain: in a zone, its line stays at the bottom left (GetLimmitMsg, CommonMenuMes1 at 0x44, 0x156) in
        /// its frame, in the middle of 3 rows.
        /// </summary>
        private void DrawLimitMessage(CustomSpriteBatch g)
        {
            string LimitMessage = DungeonLimitZone.GetMenuMessage(LimitZone);
            if (LimitMessage != null)
            {
                List<string> ListLine = new List<string>(LimitMessage.Split('\n'));
                Interface.DrawFramedLines(g, ListLine, LimitTextX, LimitTextY + GaijiFont.MenuStyle.CharHeight * (LimitRows - ListLine.Count) / 2);
            }
        }

        private bool IsPageShown(MenuPages ShownPage)
        {
            return Page == ShownPage && (State == MenuStates.PageOpen || State == MenuStates.Page || State == MenuStates.PageClose);
        }

        private void DrawPage(CustomSpriteBatch g)
        {
            if (Page == MenuPages.Options)
            {
                OptionPage.Draw(g);
                return;
            }

            if (Page == MenuPages.Save)
            {
                SaveBoard.Draw(g);
                return;
            }

            if (Page == MenuPages.Manual)
            {
                Manual.Draw(g);
                return;
            }

            if (Page == MenuPages.Quests)
            {
                Quests.Draw(g);
                return;
            }

            if (Page == MenuPages.GeoramaParts)
            {
                AtlaPage.Draw(g);
                return;
            }

            if (Page == MenuPages.Move && !IsInInterior)
            {
                WorldMap.Draw(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpTextX, HelpTextY);
                return;
            }

            if (Page == MenuPages.Allies)
            {
                AlliesPage.Draw(g, VibeTicks);
                return;
            }

            if (Page == MenuPages.LeaveDungeon || Page == MenuPages.Move)
            {
                int PageAlpha = BrightSkyInterface.FullIntensity;
                if (State == MenuStates.PageOpen)
                {
                    PageAlpha = PageTicks * MovePageOpenAlphaStep;
                }
                else if (State == MenuStates.PageClose)
                {
                    PageAlpha = BrightSkyInterface.FullIntensity - PageTicks * MovePageCloseAlphaStep;
                }

                PageAlpha = Math.Max(0, Math.Min(BrightSkyInterface.FullIntensity, PageAlpha));
                LeavePage.Draw(g, PageAlpha, IsLeavePageAsking, VibeTicks);
                return;
            }

            if (Page == MenuPages.Weapon)
            {
                WeaponPage.DrawFront(g, Scene);
                return;
            }

            if (State == MenuStates.Page)
            {
                ItemPage.DrawFront(g);
            }
        }

        private void DrawHelp(CustomSpriteBatch g)
        {
            Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpAlpha);

            MenuPages SelectedPage = ArraySlotPage[Selected];
            string Text = ArrayHelp[(int)SelectedPage];
            if (SelectedPage == MenuPages.LeaveDungeon)
            {
                Text = ArrayLeaveHelp[(int)LeavePage.Mode];
            }
            else if (SelectedPage == MenuPages.Move && IsInInterior)
            {
                Text = InteriorOutHelp;
            }

            DrawHelpText(g, Text);
        }

        /// <summary>
        /// The Options page keeps the bar's help window: the icon's help while the screen fades in, then the row's (CommonMenuMes2).
        /// </summary>
        private void DrawOptionHelp(CustomSpriteBatch g)
        {
            List<string> ListAddedHelp = OptionPage.GetAddedHelp();
            if (ListAddedHelp.Count > 0)
            {
                Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpAlpha);
                DrawHelpLines(g, ListAddedHelp);
                return;
            }

            int Message = OptionPage.HelpMessage;
            if (Message == OptionMenu.NoHelp || !DrawMessageHelp(g, ArrayMenuMessage, Message))
            {
                DrawHelp(g);
            }
        }

        /// <summary>
        /// The town's Atla board keeps the bar's help window with the board's help (the part's, a chip's, allmenu's "???").
        /// </summary>
        private void DrawBoardHelp(CustomSpriteBatch g)
        {
            bool IsMenuMessage;
            int Message = AtlaPage.GetHelpMessage(out IsMenuMessage);
            byte[] ArrayMessage = ArrayBoardMessage;
            if (IsMenuMessage)
            {
                ArrayMessage = ArrayMenuMessage;
            }

            if (!DrawMessageHelp(g, ArrayMessage, Message))
            {
                Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpAlpha);
            }
        }

        /// <summary>
        /// The help window with a message of a .mes file, its lines centred in four rows; false when the message is missing.
        /// </summary>
        private bool DrawMessageHelp(CustomSpriteBatch g, byte[] ArrayMessage, int Message)
        {
            if (ArrayMessage == null || Message <= 0)
            {
                return false;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, Message);
            if (ArrayCode == null)
            {
                return false;
            }

            DungeonEventMessage HelpMessage = new DungeonEventMessage(ArrayCode, string.Empty, CharacterNameTag.GetNames(Interface.ArrayMember));
            if (HelpMessage.ListPage.Count == 0)
            {
                return false;
            }

            Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpAlpha);
            List<string> ListLine = new List<string>();
            foreach (DungeonEventLine ActiveLine in HelpMessage.ListPage[0])
            {
                ListLine.Add(ActiveLine.MarkedText);
            }

            DrawHelpLines(g, ListLine);
            return true;
        }

        private void DrawHelpLines(CustomSpriteBatch g, List<string> ListLine)
        {
            Interface.DrawHelpLines(g, ListLine, HelpTextX, HelpTextY, HelpAlpha);
        }

        private void DrawHelpText(CustomSpriteBatch g, string Text)
        {
            //CommonMenuMes2 centres its lines in its 4 rows.
            int LineCount = Text.Split('\n').Length;
            int CentreY = GaijiFont.MenuStyle.CharHeight * (HelpRows - LineCount) / 2;
            Interface.DrawText(g, Text, HelpTextX, HelpTextY + CentreY, GaijiFont.MenuStyle, HelpAlpha);
        }

        /// <summary>
        /// The Allies page keeps the bar's help window, which shows the front member's name and description (CommonMenuMes2); the window and the
        /// icons hide while the page changes character (BtlMenuDrawSpecialFlag).
        /// </summary>
        private void DrawAlliesHelp(CustomSpriteBatch g)
        {
            Interface.DrawHelpWindow(g, HelpWindowX, HelpWindowY, HelpWindowColumns, HelpWindowRows, HelpAlpha);

            string Text = AlliesPage.GetHelpText();
            int LineCount = Text.Split('\n').Length;
            int CentreY = GaijiFont.MenuStyle.CharHeight * (HelpRows - LineCount) / 2;
            Interface.DrawText(g, Text, HelpTextX, HelpTextY + CentreY, GaijiFont.MenuStyle, HelpAlpha);
        }

        /// <summary>
        /// DrawBtlMenuBar and DrawMainMenuIcon: the chosen icon is drawn larger, 10 to the left and a row higher; the others fade by 10 a
        /// frame while a page opens or the menu closes, and hide while a page shows.
        /// </summary>
        private void DrawIcons(CustomSpriteBatch g)
        {
            int Alpha = BrightSkyInterface.FullIntensity;
            if (State == MenuStates.PageOpen || State == MenuStates.Exit)
            {
                Alpha = Math.Max(0, BrightSkyInterface.FullIntensity - (int)(IconFadeStep * EffectTicks));
            }

            for (int I = 0; I < SlotCount; ++I)
            {
                int IconAlpha = Alpha;
                if (State == MenuStates.Page)
                {
                    IconAlpha = 0;
                }

                bool IsSelected = I == Selected;
                int X = (int)ArrayIconX[I];
                int Y = (int)(ArrayIconY[I] + 3f);
                if (IsSelected)
                {
                    X = (int)(ArrayIconX[I] - SelectedIconShift);
                    Y = (int)(ArrayIconY[I] - 1f);
                    IconAlpha = BrightSkyInterface.FullIntensity;
                }

                DrawIcon(g, I, X, Y, IsSelected, IconAlpha);
            }
        }

        /// <summary>
        /// The place of a slot's icon in the pictures' lists: its page's, or the Go outside one inside a house.
        /// </summary>
        private int GetIconArt(int Slot)
        {
            if (ArraySlotPage[Slot] == MenuPages.Move && IsInInterior)
            {
                return InteriorOutArt;
            }

            if (ArraySlotPage[Slot] == MenuPages.Quests)
            {
                return (int)MenuPages.Manual;
            }

            return (int)ArraySlotPage[Slot];
        }

        private void DrawIcon(CustomSpriteBatch g, int Slot, int X, int Y, bool IsSelected, int Alpha)
        {
            if (Alpha <= 0)
            {
                return;
            }

            int Icon = GetIconArt(Slot);
            Color IconColor = BrightSkyInterface.GetAlpha(Alpha);
            if (IsSelected)
            {
                Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(X, Y, SelectedIconWidth, SelectedIconHeight - 1), ArrayIconSelectedU[Icon],
                    ArrayIconSelectedV[Icon], SelectedIconWidth, SelectedIconHeight, IconColor);
                X += SelectedLabelOffsetX;
                Y += 1;
            }
            else
            {
                Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(X, Y, IconWidth, IconHeight - 1), ArrayIconU[Icon], ArrayIconV[Icon], IconWidth,
                    IconHeight, IconColor);
                X += LabelOffsetX;
                Y -= 1;
            }

            if (ArraySlotPage[Slot] == MenuPages.Quests)
            {
                Interface.DrawText(g, QuestLabel, X, Y + QuestLabelShiftY, GaijiFont.WeaponNameStyle, Alpha);
                return;
            }

            Interface.DrawStretchedSprite(g, Interface.StayFrameSheet, new Rectangle(X, Y, ArrayLabelWidth[Icon], ArrayLabelHeight[Icon] - 1), ArrayLabelU[Icon],
                ArrayLabelV[Icon], ArrayLabelWidth[Icon], ArrayLabelHeight[Icon], IconColor);
        }
    }
}
