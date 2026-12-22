using System;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// Chooses the ship, the difficulty and the mode of the race that tests the map, and shows what is wrong with its track.
    /// The editor keeps the dialog, so that it opens again on the last choices.
    /// </summary>
    public partial class TestRaceDialog : Form
    {
        private const string DefaultCraftPath = "A Type";
        private const string BotsAlone = "None (watch the bots)";

        private readonly List<BotDifficultyConstants.Difficulties> ListDifficulty;
        private List<RacingMap.RaceModes> ListRaceMode;

        public TestRaceDialog()
        {
            InitializeComponent();

            ListDifficulty = RacingSetupScreen.GetListDifficulty();
            foreach (BotDifficultyConstants.Difficulties AvailableDifficulty in ListDifficulty)
            {
                cboDifficulty.Items.Add(AvailableDifficulty.ToString());
            }

            cboDifficulty.SelectedIndex = ListDifficulty.IndexOf(BotDifficultyConstants.Difficulties.Expert);
            ListRaceMode = new List<RacingMap.RaceModes>();
            ShowCrafts(DefaultCraftPath);
        }

        /// <summary>
        /// Shows the track's problems, and the crafts again as the player may have built some since. A track with an error can't be raced on.
        /// </summary>
        public void ShowTrack(RaceTrackCheck TrackCheck, bool IsMapSaved)
        {
            ShowCrafts(cboCraft.Text);

            lsProblems.Items.Clear();
            foreach (string TrackError in TrackCheck.ListError)
            {
                lsProblems.Items.Add("Error: " + TrackError);
            }

            foreach (string TrackWarning in TrackCheck.ListWarning)
            {
                lsProblems.Items.Add("Warning: " + TrackWarning);
            }

            if (lsProblems.Items.Count == 0)
            {
                lsProblems.Items.Add("No problem found.");
            }

            btnStart.Enabled = TrackCheck.ListError.Count == 0;
            btnStart.Text = "Start";
            if (!IsMapSaved)
            {
                btnStart.Text = "Save and Start";
            }
        }

        /// <summary>
        /// Lists the crafts after the bots alone, with the craft of that path selected, or the bots alone when it is gone.
        /// </summary>
        private void ShowCrafts(string SelectedCraftPath)
        {
            cboCraft.Items.Clear();
            cboCraft.Items.Add(BotsAlone);
            foreach (string AvailableCraftPath in RacingSetupScreen.GetListCraftPath())
            {
                cboCraft.Items.Add(AvailableCraftPath);
            }

            cboCraft.SelectedIndex = Math.Max(0, cboCraft.Items.IndexOf(SelectedCraftPath));
        }

        private bool HasPlayer()
        {
            return cboCraft.SelectedIndex > 0;
        }

        /// <summary>
        /// The bots alone have fewer modes than a player.
        /// </summary>
        private void cboCraft_SelectedIndexChanged(object sender, EventArgs e)
        {
            string SelectedRaceModeName = cboRaceMode.Text;
            ListRaceMode = RacingSetupScreen.GetListRaceMode(HasPlayer());
            cboRaceMode.Items.Clear();
            foreach (RacingMap.RaceModes AvailableRaceMode in ListRaceMode)
            {
                cboRaceMode.Items.Add(AvailableRaceMode.ToString());
            }

            cboRaceMode.SelectedIndex = Math.Max(0, cboRaceMode.Items.IndexOf(SelectedRaceModeName));
        }

        /// <summary>
        /// The chosen craft's file, or an empty string for the bots alone.
        /// </summary>
        public string GetCraftFilePath()
        {
            if (!HasPlayer())
            {
                return string.Empty;
            }

            return RacingSetupScreen.GetCraftFilePath(cboCraft.Text);
        }

        public BotDifficultyConstants.Difficulties GetDifficulty()
        {
            return ListDifficulty[cboDifficulty.SelectedIndex];
        }

        public RacingMap.RaceModes GetRaceMode()
        {
            return ListRaceMode[cboRaceMode.SelectedIndex];
        }
    }
}
