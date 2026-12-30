namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class WeaponTechniqueEditor
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.pgTechnique = new System.Windows.Forms.PropertyGrid();
            this.lblChain = new System.Windows.Forms.Label();
            this.cboChain = new System.Windows.Forms.ComboBox();
            this.lblBody = new System.Windows.Forms.Label();
            this.cboBody = new System.Windows.Forms.ComboBox();
            this.btnWeapon = new System.Windows.Forms.Button();
            this.lblTarget = new System.Windows.Forms.Label();
            this.cboTarget = new System.Windows.Forms.ComboBox();
            this.lblChainText = new System.Windows.Forms.Label();
            this.Preview = new ProjectEternity.Editors.LifeSimCharacterEditor.GesturePreviewControl();
            this.gbChain = new System.Windows.Forms.GroupBox();
            this.Timeline = new ProjectEternity.Editors.LifeSimCharacterEditor.ChainTimeline();
            this.btnPreviousFrame = new System.Windows.Forms.Button();
            this.btnPlay = new System.Windows.Forms.Button();
            this.btnNextFrame = new System.Windows.Forms.Button();
            this.cboSpeed = new System.Windows.Forms.ComboBox();
            this.lblSeconds = new System.Windows.Forms.Label();
            this.btnStart = new System.Windows.Forms.Button();
            this.pgBlow = new System.Windows.Forms.PropertyGrid();
            this.btnAdd = new System.Windows.Forms.Button();
            this.btnRemove = new System.Windows.Forms.Button();
            this.btnEarlier = new System.Windows.Forms.Button();
            this.btnLater = new System.Windows.Forms.Button();
            this.tmrFrame = new System.Windows.Forms.Timer(this.components);
            this.menuStrip1.SuspendLayout();
            this.gbChain.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(1024, 24);
            this.menuStrip1.TabIndex = 0;
            this.menuStrip1.Text = "menuStrip1";
            //
            // tsmSave
            //
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            //
            // pgTechnique
            //
            this.pgTechnique.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)));
            this.pgTechnique.Location = new System.Drawing.Point(12, 27);
            this.pgTechnique.Name = "pgTechnique";
            this.pgTechnique.PropertySort = System.Windows.Forms.PropertySort.Categorized;
            this.pgTechnique.Size = new System.Drawing.Size(406, 741);
            this.pgTechnique.TabIndex = 1;
            this.pgTechnique.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgTechnique_PropertyValueChanged);
            //
            // lblChain
            //
            this.lblChain.AutoSize = true;
            this.lblChain.Location = new System.Drawing.Point(430, 33);
            this.lblChain.Name = "lblChain";
            this.lblChain.Size = new System.Drawing.Size(34, 13);
            this.lblChain.TabIndex = 2;
            this.lblChain.Text = "Chain";
            //
            // cboChain
            //
            this.cboChain.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboChain.FormattingEnabled = true;
            this.cboChain.Items.AddRange(new object[] {
            "Free hands",
            "One hand",
            "Both hands",
            "One hand, piercing",
            "Both hands, piercing"});
            this.cboChain.Location = new System.Drawing.Point(466, 29);
            this.cboChain.Name = "cboChain";
            this.cboChain.Size = new System.Drawing.Size(126, 21);
            this.cboChain.TabIndex = 3;
            this.cboChain.SelectedIndexChanged += new System.EventHandler(this.cboChain_SelectedIndexChanged);
            //
            // lblBody
            //
            this.lblBody.AutoSize = true;
            this.lblBody.Location = new System.Drawing.Point(602, 33);
            this.lblBody.Name = "lblBody";
            this.lblBody.Size = new System.Drawing.Size(31, 13);
            this.lblBody.TabIndex = 4;
            this.lblBody.Text = "Body";
            //
            // cboBody
            //
            this.cboBody.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBody.FormattingEnabled = true;
            this.cboBody.Location = new System.Drawing.Point(635, 29);
            this.cboBody.Name = "cboBody";
            this.cboBody.Size = new System.Drawing.Size(138, 21);
            this.cboBody.TabIndex = 5;
            this.cboBody.SelectedIndexChanged += new System.EventHandler(this.cboBody_SelectedIndexChanged);
            //
            // btnWeapon
            //
            this.btnWeapon.Location = new System.Drawing.Point(782, 28);
            this.btnWeapon.Name = "btnWeapon";
            this.btnWeapon.Size = new System.Drawing.Size(70, 23);
            this.btnWeapon.TabIndex = 6;
            this.btnWeapon.Text = "Weapon...";
            this.btnWeapon.UseVisualStyleBackColor = true;
            this.btnWeapon.Click += new System.EventHandler(this.btnWeapon_Click);
            //
            // lblTarget
            //
            this.lblTarget.AutoSize = true;
            this.lblTarget.Location = new System.Drawing.Point(862, 33);
            this.lblTarget.Name = "lblTarget";
            this.lblTarget.Size = new System.Drawing.Size(38, 13);
            this.lblTarget.TabIndex = 7;
            this.lblTarget.Text = "Target";
            //
            // cboTarget
            //
            this.cboTarget.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTarget.FormattingEnabled = true;
            this.cboTarget.Items.AddRange(new object[] {
            "None",
            "Standing",
            "On the ground"});
            this.cboTarget.Location = new System.Drawing.Point(902, 29);
            this.cboTarget.Name = "cboTarget";
            this.cboTarget.Size = new System.Drawing.Size(110, 21);
            this.cboTarget.TabIndex = 8;
            this.cboTarget.SelectedIndexChanged += new System.EventHandler(this.cboTarget_SelectedIndexChanged);
            //
            // lblChainText
            //
            this.lblChainText.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblChainText.Location = new System.Drawing.Point(430, 56);
            this.lblChainText.Name = "lblChainText";
            this.lblChainText.Size = new System.Drawing.Size(582, 15);
            this.lblChainText.TabIndex = 9;
            //
            // Preview
            //
            this.Preview.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.Preview.Location = new System.Drawing.Point(430, 76);
            this.Preview.Name = "Preview";
            this.Preview.Size = new System.Drawing.Size(582, 446);
            this.Preview.TabIndex = 10;
            //
            // gbChain
            //
            this.gbChain.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbChain.Controls.Add(this.Timeline);
            this.gbChain.Controls.Add(this.btnPreviousFrame);
            this.gbChain.Controls.Add(this.btnPlay);
            this.gbChain.Controls.Add(this.btnNextFrame);
            this.gbChain.Controls.Add(this.cboSpeed);
            this.gbChain.Controls.Add(this.lblSeconds);
            this.gbChain.Controls.Add(this.btnStart);
            this.gbChain.Controls.Add(this.pgBlow);
            this.gbChain.Controls.Add(this.btnAdd);
            this.gbChain.Controls.Add(this.btnRemove);
            this.gbChain.Controls.Add(this.btnEarlier);
            this.gbChain.Controls.Add(this.btnLater);
            this.gbChain.Location = new System.Drawing.Point(430, 528);
            this.gbChain.Name = "gbChain";
            this.gbChain.Size = new System.Drawing.Size(582, 240);
            this.gbChain.TabIndex = 11;
            this.gbChain.TabStop = false;
            this.gbChain.Text = "Blows";
            //
            // Timeline
            //
            this.Timeline.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.Timeline.Location = new System.Drawing.Point(6, 16);
            this.Timeline.Name = "Timeline";
            this.Timeline.Size = new System.Drawing.Size(570, 72);
            this.Timeline.TabIndex = 0;
            this.Timeline.SecondsPicked += new System.EventHandler(this.Timeline_SecondsPicked);
            //
            // btnPreviousFrame
            //
            this.btnPreviousFrame.Location = new System.Drawing.Point(9, 94);
            this.btnPreviousFrame.Name = "btnPreviousFrame";
            this.btnPreviousFrame.Size = new System.Drawing.Size(28, 23);
            this.btnPreviousFrame.TabIndex = 1;
            this.btnPreviousFrame.Text = "<";
            this.btnPreviousFrame.UseVisualStyleBackColor = true;
            this.btnPreviousFrame.Click += new System.EventHandler(this.btnPreviousFrame_Click);
            //
            // btnPlay
            //
            this.btnPlay.Location = new System.Drawing.Point(41, 94);
            this.btnPlay.Name = "btnPlay";
            this.btnPlay.Size = new System.Drawing.Size(58, 23);
            this.btnPlay.TabIndex = 2;
            this.btnPlay.Text = "Pause";
            this.btnPlay.UseVisualStyleBackColor = true;
            this.btnPlay.Click += new System.EventHandler(this.btnPlay_Click);
            //
            // btnNextFrame
            //
            this.btnNextFrame.Location = new System.Drawing.Point(103, 94);
            this.btnNextFrame.Name = "btnNextFrame";
            this.btnNextFrame.Size = new System.Drawing.Size(28, 23);
            this.btnNextFrame.TabIndex = 3;
            this.btnNextFrame.Text = ">";
            this.btnNextFrame.UseVisualStyleBackColor = true;
            this.btnNextFrame.Click += new System.EventHandler(this.btnNextFrame_Click);
            //
            // cboSpeed
            //
            this.cboSpeed.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboSpeed.FormattingEnabled = true;
            this.cboSpeed.Items.AddRange(new object[] {
            "100 %",
            "50 %",
            "25 %",
            "10 %"});
            this.cboSpeed.Location = new System.Drawing.Point(141, 95);
            this.cboSpeed.Name = "cboSpeed";
            this.cboSpeed.Size = new System.Drawing.Size(62, 21);
            this.cboSpeed.TabIndex = 4;
            //
            // lblSeconds
            //
            this.lblSeconds.Location = new System.Drawing.Point(211, 99);
            this.lblSeconds.Name = "lblSeconds";
            this.lblSeconds.Size = new System.Drawing.Size(50, 13);
            this.lblSeconds.TabIndex = 5;
            this.lblSeconds.Text = "0.00 s";
            //
            // btnStart
            //
            this.btnStart.Location = new System.Drawing.Point(278, 94);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(110, 23);
            this.btnStart.TabIndex = 6;
            this.btnStart.Text = "Start blow here";
            this.btnStart.UseVisualStyleBackColor = true;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            //
            // pgBlow
            //
            this.pgBlow.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pgBlow.HelpVisible = false;
            this.pgBlow.Location = new System.Drawing.Point(9, 123);
            this.pgBlow.Name = "pgBlow";
            this.pgBlow.PropertySort = System.Windows.Forms.PropertySort.NoSort;
            this.pgBlow.Size = new System.Drawing.Size(379, 108);
            this.pgBlow.TabIndex = 7;
            this.pgBlow.ToolbarVisible = false;
            this.pgBlow.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgBlow_PropertyValueChanged);
            //
            // btnAdd
            //
            this.btnAdd.Location = new System.Drawing.Point(400, 123);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(84, 23);
            this.btnAdd.TabIndex = 8;
            this.btnAdd.Text = "Add blow";
            this.btnAdd.UseVisualStyleBackColor = true;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            //
            // btnRemove
            //
            this.btnRemove.Location = new System.Drawing.Point(490, 123);
            this.btnRemove.Name = "btnRemove";
            this.btnRemove.Size = new System.Drawing.Size(84, 23);
            this.btnRemove.TabIndex = 9;
            this.btnRemove.Text = "Remove";
            this.btnRemove.UseVisualStyleBackColor = true;
            this.btnRemove.Click += new System.EventHandler(this.btnRemove_Click);
            //
            // btnEarlier
            //
            this.btnEarlier.Location = new System.Drawing.Point(400, 152);
            this.btnEarlier.Name = "btnEarlier";
            this.btnEarlier.Size = new System.Drawing.Size(84, 23);
            this.btnEarlier.TabIndex = 10;
            this.btnEarlier.Text = "Earlier";
            this.btnEarlier.UseVisualStyleBackColor = true;
            this.btnEarlier.Click += new System.EventHandler(this.btnEarlier_Click);
            //
            // btnLater
            //
            this.btnLater.Location = new System.Drawing.Point(490, 152);
            this.btnLater.Name = "btnLater";
            this.btnLater.Size = new System.Drawing.Size(84, 23);
            this.btnLater.TabIndex = 11;
            this.btnLater.Text = "Later";
            this.btnLater.UseVisualStyleBackColor = true;
            this.btnLater.Click += new System.EventHandler(this.btnLater_Click);
            //
            // tmrFrame
            //
            this.tmrFrame.Interval = 15;
            this.tmrFrame.Tick += new System.EventHandler(this.tmrFrame_Tick);
            //
            // WeaponTechniqueEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1024, 780);
            this.Controls.Add(this.gbChain);
            this.Controls.Add(this.Preview);
            this.Controls.Add(this.lblChainText);
            this.Controls.Add(this.cboTarget);
            this.Controls.Add(this.lblTarget);
            this.Controls.Add(this.btnWeapon);
            this.Controls.Add(this.cboBody);
            this.Controls.Add(this.lblBody);
            this.Controls.Add(this.cboChain);
            this.Controls.Add(this.lblChain);
            this.Controls.Add(this.pgTechnique);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.MinimumSize = new System.Drawing.Size(1040, 640);
            this.Name = "WeaponTechniqueEditor";
            this.Text = "Weapon Technique Editor";
            this.Activated += new System.EventHandler(this.WeaponTechniqueEditor_Activated);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.WeaponTechniqueEditor_FormClosing);
            this.Shown += new System.EventHandler(this.WeaponTechniqueEditor_Shown);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbChain.ResumeLayout(false);
            this.gbChain.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.PropertyGrid pgTechnique;
        private System.Windows.Forms.Label lblChain;
        private System.Windows.Forms.ComboBox cboChain;
        private System.Windows.Forms.Label lblBody;
        private System.Windows.Forms.ComboBox cboBody;
        private System.Windows.Forms.Button btnWeapon;
        private System.Windows.Forms.Label lblTarget;
        private System.Windows.Forms.ComboBox cboTarget;
        private System.Windows.Forms.Label lblChainText;
        private ProjectEternity.Editors.LifeSimCharacterEditor.GesturePreviewControl Preview;
        private System.Windows.Forms.GroupBox gbChain;
        private ProjectEternity.Editors.LifeSimCharacterEditor.ChainTimeline Timeline;
        private System.Windows.Forms.Button btnPreviousFrame;
        private System.Windows.Forms.Button btnPlay;
        private System.Windows.Forms.Button btnNextFrame;
        private System.Windows.Forms.ComboBox cboSpeed;
        private System.Windows.Forms.Label lblSeconds;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.PropertyGrid pgBlow;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Button btnRemove;
        private System.Windows.Forms.Button btnEarlier;
        private System.Windows.Forms.Button btnLater;
        private System.Windows.Forms.Timer tmrFrame;
    }
}
