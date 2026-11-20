using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.Core.Magic
{
    class MagicElementSelectionPanel : ActionPanel
    {
        MagicEditor Editor;

        List<MagicElement> ListAllMagicElementChoice;
        private int MenuMaxVisibleHeight;
        private int MenuOffset;
        private int ElementSize;
        int MaxOffset;
        int MaxNumberVisibleElement;
        private int SpellBoxX = Constants.Width - 200;

        public MagicElementSelectionPanel(MagicEditor Editor)
            : base("Magic Elements", Editor.ListActionMenuChoice, true)
        {
            ListAllMagicElementChoice = new List<MagicElement>();
            this.Editor = Editor;
            ListAllMagicElementChoice = new List<MagicElement>();
            ListAllMagicElementChoice.AddRange(MagicElement.LoadAllMagicElements().Values);
            foreach (MagicElement ActiveMagicElement in ListAllMagicElementChoice)
            {
                ActiveMagicElement.InitGraphics(Editor.Content);
            }

            MenuOffset = 0;
            ElementSize = 75;
            MenuMaxVisibleHeight = Constants.Height - 50;
            MaxNumberVisibleElement = ((MenuMaxVisibleHeight - 40) / ElementSize) * 2;
            MaxOffset = (int)Math.Ceiling((ListAllMagicElementChoice.Count - MaxNumberVisibleElement) / 2d);
            SpellBoxX = Constants.Width - 200;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Editor.CursorPosition.X >= SpellBoxX && Editor.CursorPosition.Y > 30)
            {
                if (MouseHelper.InputLeftButtonPressed())
                {
                    int X = (int)Math.Floor((Editor.CursorPosition.X - SpellBoxX) / ElementSize);
                    int Y = (int)Math.Floor((Editor.CursorPosition.Y - 30 + MenuOffset * 2) / ElementSize);
                    int SelectedIndex = X + (Y + MenuOffset) * 2;

                    if (SelectedIndex < ListAllMagicElementChoice.Count)
                    {
                        Editor.ListMagicElement.Add(ListAllMagicElementChoice[SelectedIndex]);
                        RemoveFromPanelList(this);
                    }
                }
                else if (MouseHelper.MouseStateCurrent.ScrollWheelValue != MouseHelper.MouseStateLast.ScrollWheelValue)
                {
                    MenuOffset += (MouseHelper.MouseStateLast.ScrollWheelValue - MouseHelper.MouseStateCurrent.ScrollWheelValue) / 120;
                    MenuOffset = Math.Max(0, Math.Min(MaxOffset, MenuOffset));
                }
            }
        }

        public override void DoRead(ByteReader BR)
        {
            throw new NotImplementedException();
        }

        public override void DoWrite(ByteWriter BW)
        {
            throw new NotImplementedException();
        }

        protected override ActionPanel Copy()
        {
            throw new NotImplementedException();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            GameScreen.DrawBox(g, new Vector2(SpellBoxX, 30), 200, MenuMaxVisibleHeight, Color.White);

            for (int A = MenuOffset * 2, J = 0; A < ListAllMagicElementChoice.Count && J < MaxNumberVisibleElement; ++A, ++J)
            {
                int VisibleElementIndex = (A / 2) - MenuOffset;
                int X = SpellBoxX + 10 + (A % 2) * ElementSize;
                int Y = 40 + VisibleElementIndex * ElementSize;

                MagicElement ActiveElement = ListAllMagicElementChoice[A];
                g.Draw(Editor.sprMagicCircle, new Rectangle(X, Y, ElementSize, ElementSize), Color.White);
                TextHelper.DrawTextMiddleAligned(g, ActiveElement.ToString(), new Vector2(X + 38, Y + ElementSize), Color.White);
            }
        }

        public override void OnSelect()
        {
        }

        protected override void OnCancelPanel()
        {
        }
    }
}
