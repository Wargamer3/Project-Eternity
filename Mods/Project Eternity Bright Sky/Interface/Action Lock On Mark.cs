using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CLockOnModel: what marks the player's target. Free, the yellow diamond of cursor.mds (dungeon/articles/pack01_*.chr) turns over
    /// the monster's target entry, 5 plus 10 times the entry's size above it; locked on, four red corners of the frame picture close round
    /// the entry, a square 20 times its size across. The monster's name stands over it either way (DrawMess, 48 above the point at the
    /// monster's body height, 85 at most). Only a monster within its clip distance and not faded away is marked.
    /// </summary>
    public class ActionLockOnMark
    {
        /// <summary>
        /// The diamond turns 4 degrees a tick.
        /// </summary>
        private const float TurnStep = 4f * MathHelper.Pi / 180f;
        private const float ModelLift = 5f;
        private const float ModelLiftBySize = 10f;
        private const float CornerSizeBySize = 20f;
        private const float NameHeightLimit = 85f;
        private const int NameLift = 48;

        /// <summary>
        /// MonsterMess (ClsMes preset 2): no frame, the default text colour 0x80686A6B on the PS2 scale.
        /// </summary>
        private const int NameRed = 0x6B;
        private const int NameGreen = 0x6A;
        private const int NameBlue = 0x68;
        private const int NameAlpha = 0x80;

        /// <summary>
        /// The corners of TEX_SystenFrame: 18 by 18 on the screen, from (0xC0, 0x16), (0xD2, 0x16), (0xC0, 0x26) (20 high, as the game
        /// reads it) and (0xD2, 0x28).
        /// </summary>
        private const int CornerSize = 18;
        private static readonly Rectangle TopLeftCorner = new Rectangle(0xC0, 0x16, 18, 18);
        private static readonly Rectangle TopRightCorner = new Rectangle(0xD2, 0x16, 18, 18);
        private static readonly Rectangle BottomLeftCorner = new Rectangle(0xC0, 0x26, 18, 20);
        private static readonly Rectangle BottomRightCorner = new Rectangle(0xD2, 0x28, 18, 18);

        public float Angle;

        public ActionLockOnMark()
        {
            Angle = 0f;
        }

        public void Step()
        {
            Angle += TurnStep;
            if (Angle > MathHelper.Pi)
            {
                Angle -= MathHelper.TwoPi;
            }
        }

        /// <summary>
        /// The monster CLockOnModel::Draw marks for TargetNumber, with its target entry and that entry's size, or null.
        /// </summary>
        public static ActionMonster GetMarkedMonster(ActionMonsters Monsters, int TargetNumber, out Vector3 EntryPosition, out float EntrySize)
        {
            EntryPosition = Vector3.Zero;
            EntrySize = 0f;
            if (TargetNumber == -1)
            {
                return null;
            }

            ActionMonster Target = Monsters.GetMonster(TargetNumber);
            if (Target == null || !(Target.TargetDistance <= Target.ClipDistance) || Target.DrawAlpha <= 0f)
            {
                return null;
            }

            if (!Target.GetEntryObjectPosition(ActionEntryObject.GroupTarget, 0, out EntryPosition, out EntrySize))
            {
                return null;
            }

            return Target;
        }

        /// <summary>
        /// Where the diamond stands, turned by Angle.
        /// </summary>
        public Matrix GetModelWorld(Vector3 EntryPosition, float EntrySize)
        {
            Vector3 ModelPosition = EntryPosition + new Vector3(0f, ModelLift + ModelLiftBySize * EntrySize, 0f);
            return Matrix.CreateRotationY(Angle) * Matrix.CreateTranslation(ModelPosition);
        }

        /// <summary>
        /// The locked corners (mgTransWorldPrim3DSprite of a 20 x size square at the entry), each 18 pixels, the right and bottom ones
        /// inside the square's far edges.
        /// </summary>
        public void DrawCorners(CustomSpriteBatch g, BrightSky2Interface Interface, Matrix View, Matrix Projection, Vector3 EntryPosition, float EntrySize)
        {
            Vector4 Clip = Vector4.Transform(new Vector4(EntryPosition, 1f), View * Projection);
            if (Clip.W < 1f)
            {
                return;
            }

            Vector3 Center = BrightSky2Interface.ProjectToScreen(EntryPosition, View, Projection);
            float Width = CornerSizeBySize * EntrySize * Projection.M11 * 0.5f * BrightSky2Interface.ScreenWidth / Clip.W;
            float Height = CornerSizeBySize * EntrySize * Projection.M22 * 0.5f * BrightSky2Interface.ScreenHeight / Clip.W;
            int Left = (int)(Center.X - 0.5f * Width);
            int Top = (int)(Center.Y - 0.5f * Height);
            int Right = (int)(Center.X + 0.5f * Width) - CornerSize;
            int Bottom = (int)(Center.Y + 0.5f * Height) - CornerSize;

            Color White = BrightSkyInterface.GetAlpha(0x80);
            Interface.Begin(g, false);
            DrawCorner(g, Interface, Left, Top, TopLeftCorner, White);
            DrawCorner(g, Interface, Right, Top, TopRightCorner, White);
            DrawCorner(g, Interface, Left, Bottom, BottomLeftCorner, White);
            DrawCorner(g, Interface, Right, Bottom, BottomRightCorner, White);
            g.End();
        }

        private static void DrawCorner(CustomSpriteBatch g, BrightSky2Interface Interface, int X, int Y, Rectangle Source, Color White)
        {
            Interface.DrawStretch(g, Interface.FrameSheet, X, Y, CornerSize, CornerSize, Source.X, Source.Y, Source.Width, Source.Height, White);
        }

        /// <summary>
        /// The monster's name over it in the message font (MakeAnd3DPosSet, then DrawMesWin of MonsterMess): one line centred 48 above the
        /// entry raised by the body height (85 at most), not shown when it would cross an edge of the screen.
        /// </summary>
        public void DrawName(CustomSpriteBatch g, BrightSky2Interface Interface, Matrix View, Matrix Projection, ActionMonster Target, Vector3 EntryPosition)
        {
            Vector3 NamePosition = EntryPosition + new Vector3(0f, Math.Min(Target.BodyHeight, NameHeightLimit), 0f);
            Vector4 Clip = Vector4.Transform(new Vector4(NamePosition, 1f), View * Projection);
            if (Clip.W < 1f)
            {
                return;
            }

            Vector3 Screen = BrightSky2Interface.ProjectToScreen(NamePosition, View, Projection);
            int CentreX = (int)Screen.X;
            int CentreY = (int)Screen.Y - NameLift;
            int TextWidth = Interface.Font.GetTextWidth(Target.Definition.Name);
            int TextHeight = MessageFont.LineHeight;
            int Left = CentreX - TextWidth / 2;
            int Top = CentreY - TextHeight / 2;
            if (Left < 0 || CentreX + TextWidth / 2 > BrightSky2Interface.ScreenWidth || Top < 0 || CentreY + TextHeight / 2 > BrightSky2Interface.ScreenHeight)
            {
                return;
            }

            Interface.Begin(g, false);
            Interface.Font.DrawText(g, Target.Definition.Name, Left, Top, NameRed, NameGreen, NameBlue, NameAlpha);
            g.End();
        }
    }
}
