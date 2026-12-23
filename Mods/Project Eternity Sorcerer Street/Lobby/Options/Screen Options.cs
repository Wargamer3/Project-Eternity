using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The size the match and the lobby are shown at. Everything is laid out in 1920 x 1080 and enlarged to this size when it is drawn.
    /// </summary>
    public static class ScreenOptions
    {
        private const string OptionsFolder = "User data/Profiles/Sorcerer Street/";
        private const string OptionsFileName = "Options.ini";
        private const string ScreenHeader = "Screen";
        private const string SizeField = "Size";

        private static readonly ScreenSize[] ArrayScreenSize = new ScreenSize[] { new ScreenSize(1920, 1080), new ScreenSize(2560, 1440), new ScreenSize(3840, 2160) };
        public static ScreenSize SelectedScreenSize = ArrayScreenSize[0];

        public static bool CanChooseScreenSize()
        {
#if WINDOWS_UAP
            return false;
#else
            return true;
#endif
        }

        /// <summary>
        /// The first size is always available. The others need a monitor that can show them.
        /// </summary>
        public static List<ScreenSize> GetAvailableScreenSizes()
        {
            DisplayMode MonitorMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            List<ScreenSize> ListAvailableScreenSize = new List<ScreenSize>();
            foreach (ScreenSize KnownScreenSize in ArrayScreenSize)
            {
                if (KnownScreenSize == ArrayScreenSize[0] || KnownScreenSize.FitsInWindow(MonitorMode) || KnownScreenSize.FillsMonitor(MonitorMode))
                {
                    ListAvailableScreenSize.Add(KnownScreenSize);
                }
            }

            return ListAvailableScreenSize;
        }

        public static string GetMonitorDescription()
        {
            DisplayMode MonitorMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            return "This monitor shows up to " + MonitorMode.Width + " x " + MonitorMode.Height;
        }

        public static string GetChoiceText(ScreenSize AvailableScreenSize)
        {
            if (AvailableScreenSize.FillsMonitor(GraphicsAdapter.DefaultAdapter.CurrentDisplayMode))
            {
                return AvailableScreenSize.GetName() + " (Full Screen)";
            }

            return AvailableScreenSize.GetName() + " (Window)";
        }

        public static void ChooseScreenSize(ScreenSize NewScreenSize)
        {
            SelectedScreenSize = NewScreenSize;
            ApplyScreenSize();
            SaveOptions();
        }

        public static void ApplyScreenSize()
        {
            Constants.graphics.HardwareModeSwitch = false;
            Constants.graphics.IsFullScreen = SelectedScreenSize.FillsMonitor(GraphicsAdapter.DefaultAdapter.CurrentDisplayMode);
            Constants.graphics.PreferredBackBufferWidth = SelectedScreenSize.Width;
            Constants.graphics.PreferredBackBufferHeight = SelectedScreenSize.Height;
            Constants.graphics.ApplyChanges();
        }

        public static void LoadOptions()
        {
            string OptionsPath = ContentPaths.GetUserPath(OptionsFolder + OptionsFileName);
            if (!File.Exists(OptionsPath))
            {
                return;
            }

            string SavedSizeName = IniFile.ReadFromFile(OptionsPath).ReadField(ScreenHeader, SizeField);
            foreach (ScreenSize AvailableScreenSize in GetAvailableScreenSizes())
            {
                if (AvailableScreenSize.GetName() == SavedSizeName)
                {
                    SelectedScreenSize = AvailableScreenSize;
                }
            }
        }

        private static void SaveOptions()
        {
            Directory.CreateDirectory(ContentPaths.GetUserPath(OptionsFolder));
            IniFile OptionsIni = new IniFile();
            OptionsIni.AddValue(ScreenHeader, SizeField, SelectedScreenSize.GetName());
            OptionsIni.SaveToFile(ContentPaths.GetUserPath(OptionsFolder + OptionsFileName));
        }
    }
}
