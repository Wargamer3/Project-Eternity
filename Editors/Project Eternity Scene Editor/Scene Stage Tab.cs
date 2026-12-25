using System;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The tab of what stands on the stage before the scene moves it: its models and the characters of the game, and who the preview shows as the player.
    /// </summary>
    public sealed class SceneStageTab : TabPage
    {
        private const string DefaultPlayerName = "Story Player";
        private CinematicScene Scene;
        private readonly ListBox StageModels;
        private readonly TextBox PlayerNameBox;
        private readonly Label PlayerAppearance;
        // Empty for the model and the portraits of the scene.
        public string PlayerModelPath { get; private set; }
        public string PlayerPortraitPath { get; private set; }

        public event EventHandler SelectionChanged;
        public event EventHandler ModelsEdited;
        public event EventHandler FogRequested;
        public event EventHandler PlayerModelRequested;
        public event EventHandler PlayerPortraitRequested;
        public event EventHandler PlayerChanged;

        public string PlayerName
        {
            get
            {
                return PlayerNameBox.Text;
            }
        }

        // Among the models of the scene, then those of the game; -1 without any.
        public int SelectedIndex
        {
            get
            {
                return StageModels.SelectedIndex;
            }
        }

        public SceneStageTab(CinematicScene Scene)
            : base("Stage")
        {
            this.Scene = Scene;
            PlayerModelPath = string.Empty;
            PlayerPortraitPath = string.Empty;
            StageModels = new ListBox();
            StageModels.Dock = DockStyle.Fill;
            StageModels.SelectedIndexChanged += ChangeSelection;
            Controls.Add(StageModels);
            FlowLayoutPanel StageCommands = SceneWorkbenchControls.CreateCommandBar();
            SceneWorkbenchControls.AddButton(StageCommands, "Add model", AddStageModel);
            SceneWorkbenchControls.AddButton(StageCommands, "Add world model", AddWorldModel);
            SceneWorkbenchControls.AddButton(StageCommands, "Remove model", RemoveStageModel);
            SceneWorkbenchControls.AddButton(StageCommands, "Fog settings", RequestFog);
            FlowLayoutPanel PlayerCommands = SceneWorkbenchControls.CreateCommandBar();
            PlayerCommands.Controls.Add(SceneWorkbenchControls.CreateBarLabel("Preview player", 0));
            PlayerNameBox = new TextBox();
            PlayerNameBox.Text = DefaultPlayerName;
            PlayerNameBox.Width = 150;
            PlayerNameBox.TextChanged += ChangePlayer;
            PlayerCommands.Controls.Add(PlayerNameBox);
            SceneWorkbenchControls.AddButton(PlayerCommands, "Model", RequestPlayerModel);
            SceneWorkbenchControls.AddButton(PlayerCommands, "Portrait", RequestPlayerPortrait);
            SceneWorkbenchControls.AddButton(PlayerCommands, "Reset", ResetPlayer);
            PlayerAppearance = SceneWorkbenchControls.CreateBarLabel(string.Empty, 6);
            PlayerCommands.Controls.Add(PlayerAppearance);
            ShowPlayerAppearance();
            Controls.Add(PlayerCommands);
            Controls.Add(StageCommands);
        }

        public void ShowScene(CinematicScene ShownScene)
        {
            Scene = ShownScene;
            RefreshList();
        }

        /// <summary>
        /// Reads the names of the models again and keeps the same one selected.
        /// </summary>
        public void RefreshList()
        {
            int SelectedModelIndex = StageModels.SelectedIndex;
            StageModels.Items.Clear();
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                StageModels.Items.Add(StageModel.Name);
            }

            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                StageModels.Items.Add(WorldModel.Name + " (world)");
            }

            if (StageModels.Items.Count > 0)
            {
                StageModels.SelectedIndex = Math.Clamp(SelectedModelIndex, 0, StageModels.Items.Count - 1);
            }
        }

        /// <summary>
        /// The settings of the selected model; null without any.
        /// </summary>
        public SceneEvent GetSelectedModel()
        {
            if (StageModels.SelectedIndex >= Scene.ListModel.Count)
            {
                return Scene.ListWorldModel[StageModels.SelectedIndex - Scene.ListModel.Count];
            }

            if (StageModels.SelectedIndex >= 0)
            {
                return Scene.ListModel[StageModels.SelectedIndex];
            }

            return null;
        }

        public void SelectModel(int ModelIndex)
        {
            StageModels.SelectedIndex = ModelIndex;
        }

        private void ChangeSelection(object sender, EventArgs e)
        {
            SelectionChanged(this, EventArgs.Empty);
        }

        private void AddStageModel(object sender, EventArgs e)
        {
            SceneModel StageModel = new SceneModel();
            StageModel.Name = SceneNames.GetAvailableObjectName(Scene, "Model", Scene.ListModel.Count + 1);
            Scene.ListModel.Add(StageModel);
            RefreshList();
            StageModels.SelectedIndex = Scene.ListModel.Count - 1;
            ModelsEdited(this, EventArgs.Empty);
        }

        private void AddWorldModel(object sender, EventArgs e)
        {
            SceneWorldModel WorldModel = new SceneWorldModel();
            WorldModel.Name = SceneNames.GetAvailableObjectName(Scene, "World Model", Scene.ListWorldModel.Count + 1);
            Scene.ListWorldModel.Add(WorldModel);
            RefreshList();
            StageModels.SelectedIndex = StageModels.Items.Count - 1;
            ModelsEdited(this, EventArgs.Empty);
        }

        private void RemoveStageModel(object sender, EventArgs e)
        {
            if (StageModels.SelectedIndex >= 0)
            {
                if (StageModels.SelectedIndex >= Scene.ListModel.Count)
                {
                    Scene.ListWorldModel.RemoveAt(StageModels.SelectedIndex - Scene.ListModel.Count);
                }
                else
                {
                    Scene.ListModel.RemoveAt(StageModels.SelectedIndex);
                }

                RefreshList();
                ModelsEdited(this, EventArgs.Empty);
            }
        }

        private void RequestFog(object sender, EventArgs e)
        {
            FogRequested(this, EventArgs.Empty);
        }

        private void RequestPlayerModel(object sender, EventArgs e)
        {
            PlayerModelRequested(this, EventArgs.Empty);
        }

        private void RequestPlayerPortrait(object sender, EventArgs e)
        {
            PlayerPortraitRequested(this, EventArgs.Empty);
        }

        private void ChangePlayer(object sender, EventArgs e)
        {
            PlayerChanged(this, EventArgs.Empty);
        }

        public void ShowPlayerModel(string ModelPath)
        {
            PlayerModelPath = ModelPath;
            ShowPlayerAppearance();
            PlayerChanged(this, EventArgs.Empty);
        }

        public void ShowPlayerPortrait(string PortraitPath)
        {
            PlayerPortraitPath = PortraitPath;
            ShowPlayerAppearance();
            PlayerChanged(this, EventArgs.Empty);
        }

        private void ResetPlayer(object sender, EventArgs e)
        {
            PlayerModelPath = string.Empty;
            PlayerPortraitPath = string.Empty;
            PlayerNameBox.Text = DefaultPlayerName;
            ShowPlayerAppearance();
            PlayerChanged(this, EventArgs.Empty);
        }

        private void ShowPlayerAppearance()
        {
            string ModelName = "scene model";
            if (PlayerModelPath.Length > 0)
            {
                ModelName = Path.GetFileNameWithoutExtension(PlayerModelPath);
            }

            string PortraitName = "scene portraits";
            if (PlayerPortraitPath.Length > 0)
            {
                PortraitName = Path.GetFileNameWithoutExtension(PlayerPortraitPath);
            }

            PlayerAppearance.Text = ModelName + ", " + PortraitName;
        }
    }
}
