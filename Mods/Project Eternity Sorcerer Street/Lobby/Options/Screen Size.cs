using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ScreenSize
    {
        public readonly int Width;
        public readonly int Height;

        public ScreenSize(int Width, int Height)
        {
            this.Width = Width;
            this.Height = Height;
        }

        public string GetName()
        {
            return Width + " x " + Height;
        }

        public bool FitsInWindow(DisplayMode MonitorMode)
        {
            return Width < MonitorMode.Width && Height < MonitorMode.Height;
        }

        public bool FillsMonitor(DisplayMode MonitorMode)
        {
            return Width == MonitorMode.Width && Height == MonitorMode.Height;
        }
    }
}
