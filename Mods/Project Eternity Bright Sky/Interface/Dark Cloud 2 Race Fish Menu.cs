using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The choice of the fish that races (_GOTO_MENU 15): the fish of the aquarium's first tank by their names, and the board of the one the hand is on.
    /// </summary>
    public class DarkCloud2RaceFishMenu
    {
        /// <summary>
        /// The menus' message that asks for the fish of the first heat, before those of the others.
        /// </summary>
        private const int FirstTitle = 1900;
        private const int TitleTop = 8;
        private const int TitleShift = -12;
        private const int ListLeft = 156;
        private const int ListTop = 90;
        private const int BoardLeft = 101;
        private const int BoardTop = 306;
        private const int TextGrey = 128;

        private readonly BrightSky2Interface Interface;
        private readonly MenuMessageBank Messages;
        private readonly DarkCloud2FishBoard Board;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly ActionCommandWindow NameList;
        private string Title;

        /// <summary>
        /// The fish that can race: the electric one cannot.
        /// </summary>
        public readonly List<PartyBagSlot> ListFish;

        public DarkCloud2RaceFishMenu(BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, DarkCloud2FishBoard Board, DarkCloud2ItemTable ItemTable,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Messages = Messages;
            this.Board = Board;
            this.ItemTable = ItemTable;
            NameList = new ActionCommandWindow(Interface, Window, ListLoadError);
            ListFish = new List<PartyBagSlot>();
            Title = string.Empty;
        }

        public bool IsOpen
        {
            get
            {
                return NameList.IsOpen;
            }
        }

        public void Open(DarkCloud2PartyFishing Fishing, int Heat)
        {
            Title = Messages.GetText(FirstTitle + Heat);
            ListFish.Clear();
            List<DarkCloud2ItemCommand> ListName = new List<DarkCloud2ItemCommand>();
            foreach (PartyBagSlot ActiveSlot in Fishing.ArrayTank[DarkCloud2PartyFishing.TankFirst])
            {
                if (!ActiveSlot.IsEmpty && !ActiveSlot.Fish.HasFlag(DarkCloud2Fish.FlagElectric))
                {
                    ListName.Add(new DarkCloud2ItemCommand(ListFish.Count, DarkCloud2Aquarium.GetFishName(ActiveSlot, ItemTable)));
                    ListFish.Add(ActiveSlot);
                }
            }

            if (ListFish.Count > 0)
            {
                NameList.OpenCommandsAt(ListName, ListLeft, ListTop, 0);
            }
        }

        public ActionCommandWindow.WindowResults Update(VillageMenuPad Pad)
        {
            return NameList.Update(Pad.IsUpPressed, Pad.IsDownPressed, false, false, Pad.IsConfirmPressed, Pad.IsCancelPressed);
        }

        public PartyBagSlot GetChosenFish()
        {
            return ListFish[NameList.Cursor];
        }

        /// <summary>
        /// The answers for the class: each class the fish has not won yet (the last one has no limit).
        /// </summary>
        public static int GetOpenClasses(DarkCloud2Fish RaceFish)
        {
            int OpenClasses = 1 << (DarkCloud2FishPrizes.ClassCount - 1);
            for (int C = 0; C < DarkCloud2FishPrizes.ClassCount - 1; ++C)
            {
                if (!RaceFish.HasFlag(DarkCloud2Fish.FlagFirstClassWon << C))
                {
                    OpenClasses |= 1 << C;
                }
            }

            return OpenClasses;
        }

        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            int TitleLeft = (BrightSky2Interface.ScreenWidth - Interface.Font.GetTextWidth(Title)) / 2 + TitleShift;
            Interface.Font.DrawText(g, Title, TitleLeft, TitleTop, TextGrey, TextGrey, TextGrey, TextGrey);
            PartyBagSlot ShownSlot = GetChosenFish();
            Board.Draw(g, BoardLeft, BoardTop, ShownSlot.Fish, DarkCloud2Aquarium.GetFishName(ShownSlot, ItemTable));
            g.End();
            NameList.Draw(g);
        }
    }
}
