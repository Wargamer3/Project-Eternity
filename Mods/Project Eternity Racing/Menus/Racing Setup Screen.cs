using System.IO;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Chooses the map, the mode, the bots' difficulty and, in a race with a player, the player's craft, then starts the race.
    /// The crafts are the game's and those the player built in the garage. A test drive from the garage keeps the garage's craft and starts on a time attack.
    /// Up and down select a setting, left and right change it. The race is pushed on top, so leaving it comes back here.
    /// </summary>
    public sealed class RacingSetupScreen : GameScreen
    {
        private enum Settings { Map, Mode, Difficulty, PlayerCraft, Start }

        private const string MapsFolder = "Content/Racing/Maps/";
        private const string MapExtension = ".pem";
        private const string DefaultMapPath = "New Item";
        private const string DefaultCraftPath = "A Type";
        private const string PlayerCraftPrefix = "Garage/";
        private const int LineHeight = 20;
        private const int ValueX = 250;

        private readonly bool HasPlayer;
        private readonly List<Settings> ListSetting;
        private readonly List<RacingMap.RaceModes> ListRaceMode;
        private readonly List<BotDifficultyConstants.Difficulties> ListDifficulty;
        private readonly List<string> ListMapPath;
        private readonly List<string> ListCraftPath;
        /// <summary>
        /// The garage's craft of a test drive, relative to the player's crafts folder, or an empty string.
        /// </summary>
        private readonly string TestDriveCraftName;
        private int SelectedSettingIndex = 0;
        private int MapIndex = 0;
        private int RaceModeIndex = 0;
        private int DifficultyIndex = 0;
        private int CraftIndex = 0;

        /// <summary>
        /// The menus' sounds the races it starts play in their result scenes.
        /// </summary>
        private RacingMenuSounds MenuSounds;
        /// <summary>
        /// The menus' art its races draw their menus with, loaded here as the title loads it for the menus' visit.
        /// </summary>
        private RacingMenuArt MenuArt;
        private FMODSound sndConfirm;
        private FMODSound sndSelection;
        private FMODSound sndDeny;

        public RacingSetupScreen(bool HasPlayer)
            : this(HasPlayer, "")
        {
        }

        /// <summary>
        /// A test drive of the garage's craft of that name: the player drives it alone on a time attack, unless another mode is chosen.
        /// </summary>
        public RacingSetupScreen(string TestDriveCraftName)
            : this(true, TestDriveCraftName)
        {
            RaceModeIndex = ListRaceMode.IndexOf(RacingMap.RaceModes.TimeAttack);
        }

        private RacingSetupScreen(bool HasPlayer, string TestDriveCraftName)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.HasPlayer = HasPlayer;
            this.TestDriveCraftName = TestDriveCraftName;

            ListSetting = new List<Settings>();
            ListRaceMode = GetListRaceMode(HasPlayer);
            ListDifficulty = GetListDifficulty();
            ListMapPath = new List<string>();
            ListCraftPath = new List<string>();

            ListSetting.Add(Settings.Map);
            ListSetting.Add(Settings.Mode);
            ListSetting.Add(Settings.Difficulty);
            if (HasPlayer && TestDriveCraftName.Length == 0)
            {
                ListSetting.Add(Settings.PlayerCraft);
            }
            ListSetting.Add(Settings.Start);

            DifficultyIndex = ListDifficulty.IndexOf(BotDifficultyConstants.Difficulties.Expert);
        }

        /// <summary>
        /// The modes a race may be started in. A time attack has no bot, so it needs a player.
        /// </summary>
        public static List<RacingMap.RaceModes> GetListRaceMode(bool HasPlayer)
        {
            List<RacingMap.RaceModes> ListAvailableRaceMode = new List<RacingMap.RaceModes>();
            ListAvailableRaceMode.Add(RacingMap.RaceModes.Race);
            ListAvailableRaceMode.Add(RacingMap.RaceModes.Vampire);
            ListAvailableRaceMode.Add(RacingMap.RaceModes.Knockout);
            ListAvailableRaceMode.Add(RacingMap.RaceModes.Magnet);
            ListAvailableRaceMode.Add(RacingMap.RaceModes.Velocity);
            ListAvailableRaceMode.Add(RacingMap.RaceModes.Qualifier);
            if (HasPlayer)
            {
                ListAvailableRaceMode.Add(RacingMap.RaceModes.TimeAttack);
            }

            return ListAvailableRaceMode;
        }

        public static List<BotDifficultyConstants.Difficulties> GetListDifficulty()
        {
            List<BotDifficultyConstants.Difficulties> ListAvailableDifficulty = new List<BotDifficultyConstants.Difficulties>();
            ListAvailableDifficulty.Add(BotDifficultyConstants.Difficulties.Beginner);
            ListAvailableDifficulty.Add(BotDifficultyConstants.Difficulties.Standard);
            ListAvailableDifficulty.Add(BotDifficultyConstants.Difficulties.Expert);
            ListAvailableDifficulty.Add(BotDifficultyConstants.Difficulties.Master);
            ListAvailableDifficulty.Add(BotDifficultyConstants.Difficulties.TutorialCombat);

            return ListAvailableDifficulty;
        }

        public override void Load()
        {
            MenuSounds = new RacingMenuSounds();
            MenuArt = new RacingMenuArt(Content);
            sndConfirm = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
            sndDeny = new FMODSound(FMODSystem, "Content/SFX/Deny.mp3");
            sndSelection = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");

            ListMapPath.AddRange(GetFilePaths(MapsFolder, MapExtension));
            ListCraftPath.AddRange(GetListCraftPath());

            MapIndex = GetDefaultIndex(ListMapPath, DefaultMapPath);
            CraftIndex = GetDefaultIndex(ListCraftPath, DefaultCraftPath);
            if (TestDriveCraftName.Length > 0)
            {
                CraftIndex = ListCraftPath.IndexOf(PlayerCraftPrefix + TestDriveCraftName);
            }
        }

        /// <summary>
        /// The player in the chosen craft, or no player.
        /// </summary>
        private List<RaceLocalPlayer> GetRacePlayers()
        {
            if (HasPlayer)
            {
                return RaceLocalPlayer.GetSoloPlayers(new RacingCraft(GetCraftFilePath(ListCraftPath[CraftIndex])));
            }

            return new List<RaceLocalPlayer>();
        }

        /// <summary>
        /// The game's crafts relative to their folder, then the player's crafts prefixed by Garage/, all without their extension.
        /// </summary>
        public static List<string> GetListCraftPath()
        {
            List<string> ListAvailableCraftPath = GetFilePaths(RacingCraft.ContentCraftsFolder, RacingCraft.CraftExtension);
            if (Directory.Exists(RacingCraft.PlayerCraftsFolder))
            {
                foreach (string PlayerCraftName in GetFilePaths(RacingCraft.PlayerCraftsFolder, RacingCraft.CraftExtension))
                {
                    ListAvailableCraftPath.Add(PlayerCraftPrefix + PlayerCraftName);
                }
            }

            return ListAvailableCraftPath;
        }

        /// <summary>
        /// The file of a craft GetListCraftPath gave.
        /// </summary>
        public static string GetCraftFilePath(string CraftPath)
        {
            if (CraftPath.StartsWith(PlayerCraftPrefix))
            {
                return RacingCraft.PlayerCraftsFolder + CraftPath.Substring(PlayerCraftPrefix.Length) + RacingCraft.CraftExtension;
            }

            return RacingCraft.GetContentCraftFilePath(CraftPath);
        }

        /// <summary>
        /// The files of the folder and its subfolders, relative to the folder and without their extension, in name order.
        /// </summary>
        private static List<string> GetFilePaths(string Folder, string Extension)
        {
            List<string> ListPath = new List<string>();
            foreach (string FilePath in Directory.GetFiles(Folder, "*" + Extension, SearchOption.AllDirectories))
            {
                string RelativePath = FilePath.Substring(Folder.Length, FilePath.Length - Folder.Length - Extension.Length);
                ListPath.Add(RelativePath.Replace('\\', '/'));
            }

            ListPath.Sort();
            return ListPath;
        }

        /// <summary>
        /// The default path's index, or the first path when it is missing.
        /// </summary>
        private static int GetDefaultIndex(List<string> ListPath, string DefaultPath)
        {
            int DefaultIndex = ListPath.IndexOf(DefaultPath);
            if (DefaultIndex < 0)
            {
                return 0;
            }

            return DefaultIndex;
        }

        public override void Unload()
        {
            MenuSounds.Release();
            base.Unload();
        }

        public override void Update(GameTime gameTime)
        {
            if (InputHelper.InputUpPressed())
            {
                SelectedSettingIndex = GetCycledIndex(SelectedSettingIndex, -1, ListSetting.Count);
                sndSelection.Play();
            }
            else if (InputHelper.InputDownPressed())
            {
                SelectedSettingIndex = GetCycledIndex(SelectedSettingIndex, 1, ListSetting.Count);
                sndSelection.Play();
            }
            else if (InputHelper.InputLeftPressed())
            {
                ChangeSelectedSetting(-1);
            }
            else if (InputHelper.InputRightPressed())
            {
                ChangeSelectedSetting(1);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                if (ListSetting[SelectedSettingIndex] == Settings.Start)
                {
                    InputHelper.ResetState();
                    sndConfirm.Play();
                    PushScreen(new RacingLoadingScreen(new RacingMap(ListMapPath[MapIndex], GetRacePlayers(), ListDifficulty[DifficultyIndex], ListRaceMode[RaceModeIndex], MenuSounds, MenuArt)));
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                sndDeny.Play();
                RemoveScreen(this);
            }
        }

        private void ChangeSelectedSetting(int Step)
        {
            switch (ListSetting[SelectedSettingIndex])
            {
                case Settings.Map:
                    MapIndex = GetCycledIndex(MapIndex, Step, ListMapPath.Count);
                    sndSelection.Play();
                    break;

                case Settings.Mode:
                    RaceModeIndex = GetCycledIndex(RaceModeIndex, Step, ListRaceMode.Count);
                    sndSelection.Play();
                    break;

                case Settings.Difficulty:
                    DifficultyIndex = GetCycledIndex(DifficultyIndex, Step, ListDifficulty.Count);
                    sndSelection.Play();
                    break;

                case Settings.PlayerCraft:
                    CraftIndex = GetCycledIndex(CraftIndex, Step, ListCraftPath.Count);
                    sndSelection.Play();
                    break;
            }
        }

        private static int GetCycledIndex(int Index, int Step, int Count)
        {
            return (Index + Step + Count) % Count;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);

            DrawBox(g, new Vector2(40, 40), Constants.Width - 80, Constants.Height - 80, Color.White);

            string Title = "Watch Bots";
            if (TestDriveCraftName.Length > 0)
            {
                Title = "Test Drive - " + TestDriveCraftName;
            }
            else if (HasPlayer)
            {
                Title = "Quick Race";
            }

            TextHelper.DrawText(g, Title, new Vector2(50, 50), Color.White);

            for (int S = 0; S < ListSetting.Count; ++S)
            {
                Settings DrawnSetting = ListSetting[S];
                float LineY = 50 + LineHeight * (S + 2);

                TextHelper.DrawText(g, GetSettingLabel(DrawnSetting), new Vector2(50, LineY), Color.White);
                if (DrawnSetting != Settings.Start)
                {
                    TextHelper.DrawText(g, "< " + GetSettingValue(DrawnSetting) + " >", new Vector2(ValueX, LineY), Color.White);
                }
            }

            g.Draw(sprPixel, new Rectangle(50, 50 + (SelectedSettingIndex + 2) * LineHeight, Constants.Width - 100, LineHeight), Color.FromNonPremultiplied(255, 255, 255, 127));
        }

        private static string GetSettingLabel(Settings Setting)
        {
            switch (Setting)
            {
                case Settings.Map:
                    return "Map";

                case Settings.Mode:
                    return "Mode";

                case Settings.Difficulty:
                    return "Difficulty";

                case Settings.PlayerCraft:
                    return "Craft";

                default:
                    return "Start";
            }
        }

        private string GetSettingValue(Settings Setting)
        {
            switch (Setting)
            {
                case Settings.Map:
                    return ListMapPath[MapIndex];

                case Settings.Mode:
                    return ListRaceMode[RaceModeIndex].ToString();

                case Settings.Difficulty:
                    return ListDifficulty[DifficultyIndex].ToString();

                default:
                    return ListCraftPath[CraftIndex];
            }
        }
    }
}
