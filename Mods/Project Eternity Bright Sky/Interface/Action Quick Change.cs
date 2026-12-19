using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The quick change of L3 in the dungeon (MENU_OPEN_MAIN_CHARA_BG_DUNGEON: InitMainCharaBG, KeyMainCharaBG, DrawMainCharaBG): the screen stands
    /// still while the partner loads, and the partner's row of change_logo (256 by 64) crosses it at 180 from the left. It moves 12 a frame (20
    /// for the Ridepod and the monster), stops at 128 until the partner is in (ReadMainCharaBG's phases, one a frame here), then moves 12 more a
    /// frame and the change ends once it has left the screen.
    /// </summary>
    public class ActionQuickChange
    {
        private const int StartX = -0x100;
        private const int MoveStep = 0xC;
        private const int LargeCharacterStep = 8;
        private const int LoadedStep = 0xC;
        private const int MaximumX = 0x208;
        private const int LoadingMaximumX = 0x80;
        private const int LogoY = 180;
        private const int RowHeight = 0x40;
        private const int LogoWidth = 0x100;
        private const int LargeCharacter = 2;

        /// <summary>
        /// ReadMainCharaBG: phase 0 checks the model, 1 starts the sounds, 2 sets the partner in place and lets the strip go on, 3 is done.
        /// </summary>
        private const int MovingReadPhase = 2;
        private const int DoneReadPhase = 3;

        private readonly Texture2D Sheet;
        private int ReadPhase;
        private int MovePhase;
        private int MoveX;

        public bool IsActive;
        public int CharacterNumber;

        public ActionQuickChange(GraphicsDevice Device, List<string> ListLoadError)
        {
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, BrightSky2Content.ChangeLogoPicture),
                ListLoadError);
            IsActive = false;
            CharacterNumber = 0;
        }

        /// <summary>
        /// InitMainCharaBG for the partner's number: the strip off the left of the screen.
        /// </summary>
        public void Start(int CharacterNumber)
        {
            this.CharacterNumber = CharacterNumber;
            IsActive = true;
            ReadPhase = 0;
            MovePhase = 0;
            MoveX = StartX;
        }

        /// <summary>
        /// KeyMainCharaBG, one frame: true once the partner is in and the strip has left the screen.
        /// </summary>
        public bool Update()
        {
            bool IsRead = ReadPhase >= DoneReadPhase;
            if (ReadPhase == MovingReadPhase)
            {
                MovePhase = 1;
            }

            if (ReadPhase < DoneReadPhase)
            {
                ++ReadPhase;
            }

            MoveX += MoveStep;
            if (CharacterNumber >= LargeCharacter)
            {
                MoveX += LargeCharacterStep;
            }

            if (MovePhase > 0)
            {
                MoveX += LoadedStep;
            }

            if (MoveX > MaximumX)
            {
                MoveX = MaximumX;
            }

            if (MovePhase == 0 && MoveX > LoadingMaximumX)
            {
                MoveX = LoadingMaximumX;
            }

            if (IsRead && MoveX >= BrightSky2Interface.ScreenWidth)
            {
                IsActive = false;
                return true;
            }

            return false;
        }

        /// <summary>
        /// DrawMainCharaBG's strip, over the still screen the caller drew.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface)
        {
            if (Sheet == null)
            {
                return;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Rectangle Source = new Rectangle(0, CharacterNumber * RowHeight, LogoWidth, RowHeight);
            g.Draw(Sheet, new Rectangle(MoveX, LogoY, LogoWidth, RowHeight), Source, BrightSkyInterface.GetAlpha(0x80));
            g.End();
        }
    }
}
