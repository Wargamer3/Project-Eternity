using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CharaStatusMsgDraw: the label of the battle status sheet for a member's ailment, bobbing 4 up and down, on the Allies page and the item page.
    /// </summary>
    public class AilmentLabel
    {
        private const int LabelWidth = 0x44;
        private const int LabelHeight = 0x24;
        private const int LabelScreenHeight = 0x23;
        private const int LabelU = 0x78;
        private const int LabelV = 0x14;
        private const int LabelRowCount = 3;
        private const int Bob = 4;
        private const float BobStep = MathHelper.Pi / 50f;
        private const int NoIcon = -1;
        private const int FallenIcon = 0;
        private const int StaminaIcon = 1;
        private const int CurseIcon = 2;
        private const int FreezeIcon = 3;
        private const int PoisonIcon = 4;
        private const int GooIcon = 5;

        private readonly BrightSkyInterface Interface;
        private float Phase;

        public AilmentLabel(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
        }

        public void Step()
        {
            Phase += BobStep;
        }

        /// <summary>
        /// When several apply the last of goo, curse, poison, stamina and freeze wins, and a fallen member shows "knocked out".
        /// </summary>
        private static int GetIcon(DungeonPlayer Status)
        {
            if (Status.HP <= 0)
            {
                return FallenIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Freeze))
            {
                return FreezeIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Stamina))
            {
                return StaminaIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Poison))
            {
                return PoisonIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Curse))
            {
                return CurseIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Goo))
            {
                return GooIcon;
            }

            return NoIcon;
        }

        public void Draw(CustomSpriteBatch g, int X, int Y, DungeonPlayer Status, int Alpha)
        {
            int Icon = GetIcon(Status);
            if (Icon == NoIcon)
            {
                return;
            }

            int BobY = Y + (int)(Bob * Math.Sin(Phase));
            Interface.DrawStretchedSprite(g, Interface.BattleStatusSheet, new Rectangle(X, BobY, LabelWidth, LabelScreenHeight),
                (Icon / LabelRowCount) * LabelWidth + LabelU, (Icon % LabelRowCount) * LabelHeight + LabelV, LabelWidth, LabelHeight,
                BrightSkyInterface.GetAlpha(Alpha));
        }
    }
}
