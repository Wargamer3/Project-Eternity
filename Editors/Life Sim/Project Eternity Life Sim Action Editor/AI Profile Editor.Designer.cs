namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class AIProfileEditor
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.menuStrip = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.lblDescription = new System.Windows.Forms.Label();
            this.txtDescription = new System.Windows.Forms.TextBox();
            this.tabConfiguration = new System.Windows.Forms.TabControl();
            this.tabBehaviorSets = new System.Windows.Forms.TabPage();
            this.lsBehaviorSets = new System.Windows.Forms.ListBox();
            this.btnAddBehaviorSet = new System.Windows.Forms.Button();
            this.btnRemoveBehaviorSet = new System.Windows.Forms.Button();
            this.tabPersonalities = new System.Windows.Forms.TabPage();
            this.lsPersonalities = new System.Windows.Forms.ListBox();
            this.btnAddPersonality = new System.Windows.Forms.Button();
            this.btnRemovePersonality = new System.Windows.Forms.Button();
            this.pgPersonality = new System.Windows.Forms.PropertyGrid();
            this.txtEffectivePreview = new System.Windows.Forms.TextBox();
            this.menuStrip.SuspendLayout();
            this.tabConfiguration.SuspendLayout();
            this.tabBehaviorSets.SuspendLayout();
            this.tabPersonalities.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip
            //
            this.menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip.Location = new System.Drawing.Point(0, 0);
            this.menuStrip.Name = "menuStrip";
            this.menuStrip.Size = new System.Drawing.Size(560, 24);
            this.menuStrip.TabIndex = 0;
            //
            // tsmSave
            //
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            //
            // lblName
            //
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(12, 35);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(38, 13);
            this.lblName.TabIndex = 1;
            this.lblName.Text = "Name:";
            //
            // txtName
            //
            this.txtName.Location = new System.Drawing.Point(62, 32);
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(486, 20);
            this.txtName.TabIndex = 2;
            //
            // lblDescription
            //
            this.lblDescription.AutoSize = true;
            this.lblDescription.Location = new System.Drawing.Point(12, 63);
            this.lblDescription.Name = "lblDescription";
            this.lblDescription.Size = new System.Drawing.Size(63, 13);
            this.lblDescription.TabIndex = 3;
            this.lblDescription.Text = "Description:";
            //
            // txtDescription
            //
            this.txtDescription.Location = new System.Drawing.Point(12, 82);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.Size = new System.Drawing.Size(536, 70);
            this.txtDescription.TabIndex = 4;
            //
            // tabConfiguration
            //
            this.tabConfiguration.Controls.Add(this.tabBehaviorSets);
            this.tabConfiguration.Controls.Add(this.tabPersonalities);
            this.tabConfiguration.Location = new System.Drawing.Point(12, 170);
            this.tabConfiguration.Name = "tabConfiguration";
            this.tabConfiguration.SelectedIndex = 0;
            this.tabConfiguration.Size = new System.Drawing.Size(536, 415);
            this.tabConfiguration.TabIndex = 5;
            //
            // tabBehaviorSets
            //
            this.tabBehaviorSets.Controls.Add(this.lsBehaviorSets);
            this.tabBehaviorSets.Controls.Add(this.btnAddBehaviorSet);
            this.tabBehaviorSets.Controls.Add(this.btnRemoveBehaviorSet);
            this.tabBehaviorSets.Location = new System.Drawing.Point(4, 22);
            this.tabBehaviorSets.Name = "tabBehaviorSets";
            this.tabBehaviorSets.Size = new System.Drawing.Size(528, 389);
            this.tabBehaviorSets.TabIndex = 0;
            this.tabBehaviorSets.Text = "Behavior Sets";
            this.tabBehaviorSets.UseVisualStyleBackColor = true;
            //
            // lsBehaviorSets
            //
            this.lsBehaviorSets.FormattingEnabled = true;
            this.lsBehaviorSets.Location = new System.Drawing.Point(8, 8);
            this.lsBehaviorSets.Name = "lsBehaviorSets";
            this.lsBehaviorSets.Size = new System.Drawing.Size(370, 365);
            this.lsBehaviorSets.TabIndex = 0;
            //
            // btnAddBehaviorSet
            //
            this.btnAddBehaviorSet.Location = new System.Drawing.Point(384, 8);
            this.btnAddBehaviorSet.Name = "btnAddBehaviorSet";
            this.btnAddBehaviorSet.Size = new System.Drawing.Size(136, 25);
            this.btnAddBehaviorSet.TabIndex = 1;
            this.btnAddBehaviorSet.Text = "Add Behavior Set";
            this.btnAddBehaviorSet.UseVisualStyleBackColor = true;
            this.btnAddBehaviorSet.Click += new System.EventHandler(this.btnAddBehaviorSet_Click);
            //
            // btnRemoveBehaviorSet
            //
            this.btnRemoveBehaviorSet.Location = new System.Drawing.Point(384, 39);
            this.btnRemoveBehaviorSet.Name = "btnRemoveBehaviorSet";
            this.btnRemoveBehaviorSet.Size = new System.Drawing.Size(136, 25);
            this.btnRemoveBehaviorSet.TabIndex = 2;
            this.btnRemoveBehaviorSet.Text = "Remove Selected";
            this.btnRemoveBehaviorSet.UseVisualStyleBackColor = true;
            this.btnRemoveBehaviorSet.Click += new System.EventHandler(this.btnRemoveBehaviorSet_Click);
            //
            // tabPersonalities
            //
            this.tabPersonalities.Controls.Add(this.lsPersonalities);
            this.tabPersonalities.Controls.Add(this.btnAddPersonality);
            this.tabPersonalities.Controls.Add(this.btnRemovePersonality);
            this.tabPersonalities.Controls.Add(this.pgPersonality);
            this.tabPersonalities.Controls.Add(this.txtEffectivePreview);
            this.tabPersonalities.Location = new System.Drawing.Point(4, 22);
            this.tabPersonalities.Name = "tabPersonalities";
            this.tabPersonalities.Size = new System.Drawing.Size(528, 389);
            this.tabPersonalities.TabIndex = 1;
            this.tabPersonalities.Text = "Personalities";
            this.tabPersonalities.UseVisualStyleBackColor = true;
            //
            // lsPersonalities
            //
            this.lsPersonalities.FormattingEnabled = true;
            this.lsPersonalities.Location = new System.Drawing.Point(8, 8);
            this.lsPersonalities.Name = "lsPersonalities";
            this.lsPersonalities.Size = new System.Drawing.Size(190, 365);
            this.lsPersonalities.TabIndex = 0;
            this.lsPersonalities.SelectedIndexChanged += new System.EventHandler(this.lsPersonalities_SelectedIndexChanged);
            //
            // btnAddPersonality
            //
            this.btnAddPersonality.Location = new System.Drawing.Point(208, 8);
            this.btnAddPersonality.Name = "btnAddPersonality";
            this.btnAddPersonality.Size = new System.Drawing.Size(130, 25);
            this.btnAddPersonality.TabIndex = 1;
            this.btnAddPersonality.Text = "Add Personality";
            this.btnAddPersonality.UseVisualStyleBackColor = true;
            this.btnAddPersonality.Click += new System.EventHandler(this.btnAddPersonality_Click);
            //
            // btnRemovePersonality
            //
            this.btnRemovePersonality.Location = new System.Drawing.Point(344, 8);
            this.btnRemovePersonality.Name = "btnRemovePersonality";
            this.btnRemovePersonality.Size = new System.Drawing.Size(176, 25);
            this.btnRemovePersonality.TabIndex = 2;
            this.btnRemovePersonality.Text = "Remove Selected";
            this.btnRemovePersonality.UseVisualStyleBackColor = true;
            this.btnRemovePersonality.Click += new System.EventHandler(this.btnRemovePersonality_Click);
            //
            // pgPersonality
            //
            this.pgPersonality.Location = new System.Drawing.Point(208, 39);
            this.pgPersonality.Name = "pgPersonality";
            this.pgPersonality.Size = new System.Drawing.Size(312, 234);
            this.pgPersonality.TabIndex = 3;
            this.pgPersonality.ToolbarVisible = false;
            this.pgPersonality.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgPersonality_PropertyValueChanged);
            //
            // txtEffectivePreview
            //
            this.txtEffectivePreview.Location = new System.Drawing.Point(208, 278);
            this.txtEffectivePreview.Multiline = true;
            this.txtEffectivePreview.Name = "txtEffectivePreview";
            this.txtEffectivePreview.ReadOnly = true;
            this.txtEffectivePreview.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtEffectivePreview.Size = new System.Drawing.Size(312, 95);
            this.txtEffectivePreview.TabIndex = 4;
            this.txtEffectivePreview.TabStop = false;
            this.txtEffectivePreview.Text = "Profile-wide combined modifiers";
            //
            // AIProfileEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(560, 600);
            this.Controls.Add(this.tabConfiguration);
            this.Controls.Add(this.txtDescription);
            this.Controls.Add(this.lblDescription);
            this.Controls.Add(this.txtName);
            this.Controls.Add(this.lblName);
            this.Controls.Add(this.menuStrip);
            this.MainMenuStrip = this.menuStrip;
            this.Name = "AIProfileEditor";
            this.Text = "AI Profile Editor";
            this.tabPersonalities.ResumeLayout(false);
            this.tabPersonalities.PerformLayout();
            this.tabBehaviorSets.ResumeLayout(false);
            this.tabConfiguration.ResumeLayout(false);
            this.menuStrip.ResumeLayout(false);
            this.menuStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label lblDescription;
        private System.Windows.Forms.TextBox txtDescription;
        private System.Windows.Forms.TabControl tabConfiguration;
        private System.Windows.Forms.TabPage tabBehaviorSets;
        private System.Windows.Forms.ListBox lsBehaviorSets;
        private System.Windows.Forms.Button btnAddBehaviorSet;
        private System.Windows.Forms.Button btnRemoveBehaviorSet;
        private System.Windows.Forms.TabPage tabPersonalities;
        private System.Windows.Forms.ListBox lsPersonalities;
        private System.Windows.Forms.Button btnAddPersonality;
        private System.Windows.Forms.Button btnRemovePersonality;
        private System.Windows.Forms.PropertyGrid pgPersonality;
        private System.Windows.Forms.TextBox txtEffectivePreview;
    }
}
