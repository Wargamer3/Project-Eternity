using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The race the map editor tests, in a game of its own that opens on the race's loading screen and closes when the race is left.
    /// The editor starts the game with the race on its command line: the switch, the map, the difficulty, the mode, and the player's craft file unless the bots race alone.
    /// </summary>
    public sealed class RacingTestRaceScreen : GameScreen
    {
        private const string LaunchSwitch = "--racing-test-race";
        private const string GameFileName = "Project Eternity.exe";
        private const int SwitchIndex = 1;
        private const int MapPathIndex = 2;
        private const int DifficultyIndex = 3;
        private const int RaceModeIndex = 4;
        private const int CraftFilePathIndex = 5;

        private readonly RacingMap.RaceModes RaceMode;
        private readonly BotDifficultyConstants.Difficulties Difficulty;
        private readonly string MapPath;
        private readonly List<RaceLocalPlayer> ListLocalPlayer;
        private RacingMenuSounds MenuSounds;
        private RacingMenuArt MenuArt;
        private bool HasStartedRace;

        private RacingTestRaceScreen(string MapPath, List<RaceLocalPlayer> ListLocalPlayer, BotDifficultyConstants.Difficulties Difficulty, RacingMap.RaceModes RaceMode)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.MapPath = MapPath;
            this.ListLocalPlayer = ListLocalPlayer;
            this.Difficulty = Difficulty;
            this.RaceMode = RaceMode;
            HasStartedRace = false;
        }

        /// <summary>
        /// Starts the game on a race of the map as its file has it. An empty craft file path leaves the bots to race alone.
        /// </summary>
        public static void StartGame(string MapPath, string CraftFilePath, BotDifficultyConstants.Difficulties Difficulty, RacingMap.RaceModes RaceMode)
        {
            ProcessStartInfo StartInfo = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, GameFileName));
            StartInfo.WorkingDirectory = Environment.CurrentDirectory;
            StartInfo.UseShellExecute = false;
            StartInfo.ArgumentList.Add(LaunchSwitch);
            StartInfo.ArgumentList.Add(MapPath);
            StartInfo.ArgumentList.Add(Difficulty.ToString());
            StartInfo.ArgumentList.Add(RaceMode.ToString());
            if (CraftFilePath.Length > 0)
            {
                StartInfo.ArgumentList.Add(CraftFilePath);
            }

            Process.Start(StartInfo);
        }

        /// <summary>
        /// The screen of the race StartGame put on the command line, null when the game was started without one.
        /// </summary>
        public static RacingTestRaceScreen CreateFromCommandLine(string[] ArrayArgument)
        {
            if (ArrayArgument.Length <= RaceModeIndex || ArrayArgument[SwitchIndex] != LaunchSwitch)
            {
                return null;
            }

            List<RaceLocalPlayer> ListLocalPlayer = new List<RaceLocalPlayer>();
            if (ArrayArgument.Length > CraftFilePathIndex)
            {
                ListLocalPlayer = RaceLocalPlayer.GetSoloPlayers(new RacingCraft(ArrayArgument[CraftFilePathIndex]));
            }

            BotDifficultyConstants.Difficulties Difficulty = Enum.Parse<BotDifficultyConstants.Difficulties>(ArrayArgument[DifficultyIndex]);
            RacingMap.RaceModes RaceMode = Enum.Parse<RacingMap.RaceModes>(ArrayArgument[RaceModeIndex]);
            return new RacingTestRaceScreen(ArrayArgument[MapPathIndex], ListLocalPlayer, Difficulty, RaceMode);
        }

        public override void Load()
        {
            RacingOptions Options = new RacingOptions();
            Options.LoadOptions();
            MenuSounds = new RacingMenuSounds();
            MenuSounds.ApplyVolumes(Options);
            MenuArt = new RacingMenuArt(Content);
        }

        public override void Unload()
        {
            MenuSounds.Release();
            base.Unload();
        }

        /// <summary>
        /// The screen is on top before its race opens and once it is left. The game closes without a screen.
        /// </summary>
        public override void Update(GameTime gameTime)
        {
            if (HasStartedRace)
            {
                RemoveScreen(this);
                return;
            }

            HasStartedRace = true;
            RacingMap TestRace = new RacingMap(MapPath, ListLocalPlayer, Difficulty, RaceMode, MenuSounds, MenuArt);
            TestRace.IsTestRace = true;
            PushScreen(new RacingLoadingScreen(TestRace));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.Clear(Color.Black);
        }
    }
}
