using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The font and the pictures the subtitles of the scenes of Dark Cloud 2 are drawn with, read once for each graphics device.
    /// </summary>
    public static class StorySubtitlePictures
    {
        private static GraphicsDevice Device;
        private static BrightSky2Interface Interface;
        private static MessageWindow Window;
        private static Texture2D Sheet;

        public static StoryEventMessage CreateMessage(GraphicsDevice NewDevice)
        {
            if (Device != NewDevice)
            {
                Device = NewDevice;
                List<string> ListLoadError = new List<string>();
                Interface = new BrightSky2Interface(Device, ListLoadError);
                Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.WindowPicture), ListLoadError);
                Window = new MessageWindow(Interface, Sheet);
            }

            return new StoryEventMessage(Interface, Window, Sheet, StoryEventMessage.TalkDrawSpeed);
        }
    }
}
