using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The native weapon widget for the watched player: one icon of the held weapon per ammo, up to MaxIcons, each moved to the right of the one before
    /// by IconOffsetShare of the widget's width. The last icon is drawn first, so the first covers the others.
    /// The icon is the weapon's part of the weapon icons picture; its overheat blend has no trigger in the original and stays at none.
    /// </summary>
    public class WeaponHud
    {
        private const int MaxIcons = 13;
        private const float IconOffsetShare = 0.1f;

        private static readonly Vector2 WidgetCenter = new Vector2(1062.8436f, 493.8048f);
        private static readonly Vector2 WidgetSize = new Vector2(91.9264f, 91.9264f);

        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt, RaceProgress WatchedProgress)
        {
            RacingWeapon HeldWeapon = WatchedProgress.Ship.Weapon;
            if (WatchedProgress.IsBot || HeldWeapon == null || HeldWeapon.Ammo <= 0)
            {
                return;
            }

            Vector4 IconCoordinates = HeldWeapon.HudIconCoordinates;
            int PictureWidth = HudArt.sprWeaponIcons.Width;
            int PictureHeight = HudArt.sprWeaponIcons.Height;
            Rectangle IconSource = new Rectangle((int)(IconCoordinates.X * PictureWidth + 0.5f), (int)(IconCoordinates.Y * PictureHeight + 0.5f), (int)(IconCoordinates.Z * PictureWidth + 0.5f), (int)(IconCoordinates.W * PictureHeight + 0.5f));

            if (IconSource.Width <= 0 || IconSource.Height <= 0)
            {
                return;
            }

            int IconCount = HeldWeapon.Ammo;
            if (IconCount > MaxIcons)
            {
                IconCount = MaxIcons;
            }

            HudArt.UsePlain();
            for (int I = IconCount - 1; I >= 0; --I)
            {
                Vector2 IconCenter = WidgetCenter + new Vector2(WidgetSize.X * IconOffsetShare * I, 0f);
                RaceHudArt.DrawCentered(g, HudArt.sprWeaponIcons, IconSource, IconCenter, WidgetSize, 0f, Color.White);
            }
        }
    }
}
