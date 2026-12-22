using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The name board a town's script opens as a character joins (_NAME_REGISTRY, ED_MENU_NAME_REGISTRY): the event goes on for the ticks the
    /// menu takes to start (EdInitModeFinish), then holds still behind the board until the name is given.
    /// </summary>
    public class AllyNaming
    {
        private const int StartTicks = 4;

        private NameEntry Naming;
        private NameEntryBoard Board;
        private int TicksWaited;
        private int WaitingPad;

        /// <summary>
        /// The pads held as of the last update (NameEntry's bits).
        /// </summary>
        private int HeldPad;

        public AllyNaming()
        {
            Close();
        }

        /// <summary>
        /// Whether the board is up, over the still event.
        /// </summary>
        public bool IsOpen
        {
            get
            {
                return Board != null;
            }
        }

        /// <summary>
        /// The menu sound of the last tick, or NameEntry.NoSound.
        /// </summary>
        public int Sound
        {
            get
            {
                if (Naming == null)
                {
                    return NameEntry.NoSound;
                }

                return Naming.Sound;
            }
        }

        public bool IsDone
        {
            get
            {
                return Naming != null && Naming.IsDone;
            }
        }

        public string Name
        {
            get
            {
                return Naming.Name;
            }
        }

        /// <summary>
        /// A tick of the event while the menu starts. True once the board is to open.
        /// </summary>
        public bool WaitStart()
        {
            ++TicksWaited;
            return TicksWaited >= StartTicks;
        }

        /// <summary>
        /// InitNameRegist: the board opens on the character's own name, refusing those the characters before it have. ArrayCharacterName holds
        /// everyone's names now.
        /// </summary>
        public void Open(GraphicsDevice g, BrightSkyInterface Interface, int CharacterNumber, string DefaultName, string[] ArrayCharacterName,
            byte[] ArraySystemMessage, List<string> ListLoadError)
        {
            List<string> ListTakenName = new List<string>();
            for (int C = 0; C < CharacterNumber; ++C)
            {
                ListTakenName.Add(ArrayCharacterName[C]);
            }

            Naming = new NameEntry(CharacterNumber, DefaultName, ListTakenName);
            Board = NewGameStory.CreateBoard(g, Interface, Naming, ArraySystemMessage, ArrayCharacterName, ListLoadError);
            WaitingPad = 0;
            // The button that closed the last message writes nothing until it is let go.
            HeldPad = ~0;
        }

        /// <summary>
        /// The pads held now and those pressed since the last update, which wait for the next tick.
        /// </summary>
        public void AddPads(int Pad, int PressedPad)
        {
            HeldPad = Pad;
            WaitingPad |= PressedPad;
        }

        public void Step()
        {
            Naming.Step(HeldPad | WaitingPad);
            WaitingPad = 0;
        }

        public void Close()
        {
            Naming = null;
            Board = null;
            TicksWaited = 0;
            WaitingPad = 0;
            HeldPad = 0;
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (IsOpen)
            {
                Board.Draw(g);
            }
        }
    }
}
