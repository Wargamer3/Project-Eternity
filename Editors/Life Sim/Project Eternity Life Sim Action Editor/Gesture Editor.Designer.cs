namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class GestureEditor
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
            this.pgGesture = new System.Windows.Forms.PropertyGrid();
            this.lblHands = new System.Windows.Forms.Label();
            this.cboHands = new System.Windows.Forms.ComboBox();
            this.lblBody = new System.Windows.Forms.Label();
            this.cboBody = new System.Windows.Forms.ComboBox();
            this.btnWeapon = new System.Windows.Forms.Button();
            this.lblTarget = new System.Windows.Forms.Label();
            this.cboTarget = new System.Windows.Forms.ComboBox();
            this.lblMotion = new System.Windows.Forms.Label();
            this.Preview = new ProjectEternity.Editors.LifeSimCharacterEditor.GesturePreviewControl();
            this.gbMoments = new System.Windows.Forms.GroupBox();
            this.Timeline = new ProjectEternity.Editors.LifeSimCharacterEditor.GestureTimeline();
            this.btnPreviousFrame = new System.Windows.Forms.Button();
            this.btnPlay = new System.Windows.Forms.Button();
            this.btnNextFrame = new System.Windows.Forms.Button();
            this.cboSpeed = new System.Windows.Forms.ComboBox();
            this.lblSeconds = new System.Windows.Forms.Label();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnContact = new System.Windows.Forms.Button();
            this.btnEnd = new System.Windows.Forms.Button();
            this.tmrFrame = new System.Windows.Forms.Timer(this.components);
            this.menuStrip1.SuspendLayout();
            this.gbMoments.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(996, 24);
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
            // pgGesture
            //
            this.pgGesture.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)));
            this.pgGesture.Location = new System.Drawing.Point(12, 27);
            this.pgGesture.Name = "pgGesture";
            this.pgGesture.PropertySort = System.Windows.Forms.PropertySort.Categorized;
            this.pgGesture.Size = new System.Drawing.Size(406, 641);
            this.pgGesture.TabIndex = 1;
            this.pgGesture.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgGesture_PropertyValueChanged);
            //
            // lblHands
            //
            this.lblHands.AutoSize = true;
            this.lblHands.Location = new System.Drawing.Point(430, 33);
            this.lblHands.Name = "lblHands";
            this.lblHands.Size = new System.Drawing.Size(38, 13);
            this.lblHands.TabIndex = 2;
            this.lblHands.Text = "Hands";
            //
            // cboHands
            //
            this.cboHands.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboHands.FormattingEnabled = true;
            this.cboHands.Items.AddRange(new object[] {
            "Empty hands",
            "One hand",
            "Both hands"});
            this.cboHands.Location = new System.Drawing.Point(474, 29);
            this.cboHands.Name = "cboHands";
            this.cboHands.Size = new System.Drawing.Size(86, 21);
            this.cboHands.TabIndex = 3;
            this.cboHands.SelectedIndexChanged += new System.EventHandler(this.cboHands_SelectedIndexChanged);
            //
            // lblBody
            //
            this.lblBody.AutoSize = true;
            this.lblBody.Location = new System.Drawing.Point(568, 33);
            this.lblBody.Name = "lblBody";
            this.lblBody.Size = new System.Drawing.Size(31, 13);
            this.lblBody.TabIndex = 4;
            this.lblBody.Text = "Body";
            //
            // cboBody
            //
            this.cboBody.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBody.FormattingEnabled = true;
            this.cboBody.Location = new System.Drawing.Point(602, 29);
            this.cboBody.Name = "cboBody";
            this.cboBody.Size = new System.Drawing.Size(142, 21);
            this.cboBody.TabIndex = 5;
            this.cboBody.SelectedIndexChanged += new System.EventHandler(this.cboBody_SelectedIndexChanged);
            //
            // btnWeapon
            //
            this.btnWeapon.Location = new System.Drawing.Point(750, 28);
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
            this.lblTarget.Location = new System.Drawing.Point(828, 33);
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
            this.cboTarget.Location = new System.Drawing.Point(870, 29);
            this.cboTarget.Name = "cboTarget";
            this.cboTarget.Size = new System.Drawing.Size(114, 21);
            this.cboTarget.TabIndex = 8;
            this.cboTarget.SelectedIndexChanged += new System.EventHandler(this.cboTarget_SelectedIndexChanged);
            //
            // lblMotion
            //
            this.lblMotion.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblMotion.Location = new System.Drawing.Point(430, 56);
            this.lblMotion.Name = "lblMotion";
            this.lblMotion.Size = new System.Drawing.Size(554, 15);
            this.lblMotion.TabIndex = 8;
            //
            // Preview
            //
            this.Preview.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.Preview.Location = new System.Drawing.Point(430, 76);
            this.Preview.Name = "Preview";
            this.Preview.Size = new System.Drawing.Size(554, 470);
            this.Preview.TabIndex = 9;
            //
            // gbMoments
            //
            this.gbMoments.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbMoments.Controls.Add(this.Timeline);
            this.gbMoments.Controls.Add(this.btnPreviousFrame);
            this.gbMoments.Controls.Add(this.btnPlay);
            this.gbMoments.Controls.Add(this.btnNextFrame);
            this.gbMoments.Controls.Add(this.cboSpeed);
            this.gbMoments.Controls.Add(this.lblSeconds);
            this.gbMoments.Controls.Add(this.btnStart);
            this.gbMoments.Controls.Add(this.btnContact);
            this.gbMoments.Controls.Add(this.btnEnd);
            this.gbMoments.Location = new System.Drawing.Point(430, 552);
            this.gbMoments.Name = "gbMoments";
            this.gbMoments.Size = new System.Drawing.Size(554, 116);
            this.gbMoments.TabIndex = 10;
            this.gbMoments.TabStop = false;
            this.gbMoments.Text = "Moments";
            //
            // Timeline
            //
            this.Timeline.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.Timeline.Location = new System.Drawing.Point(6, 16);
            this.Timeline.Name = "Timeline";
            this.Timeline.Size = new System.Drawing.Size(542, 64);
            this.Timeline.TabIndex = 0;
            this.Timeline.SecondsPicked += new System.EventHandler(this.Timeline_SecondsPicked);
            this.Timeline.MomentMoved += new System.EventHandler(this.Timeline_MomentMoved);
            //
            // btnPreviousFrame
            //
            this.btnPreviousFrame.Location = new System.Drawing.Point(9, 86);
            this.btnPreviousFrame.Name = "btnPreviousFrame";
            this.btnPreviousFrame.Size = new System.Drawing.Size(28, 23);
            this.btnPreviousFrame.TabIndex = 1;
            this.btnPreviousFrame.Text = "<";
            this.btnPreviousFrame.UseVisualStyleBackColor = true;
            this.btnPreviousFrame.Click += new System.EventHandler(this.btnPreviousFrame_Click);
            //
            // btnPlay
            //
            this.btnPlay.Location = new System.Drawing.Point(41, 86);
            this.btnPlay.Name = "btnPlay";
            this.btnPlay.Size = new System.Drawing.Size(58, 23);
            this.btnPlay.TabIndex = 2;
            this.btnPlay.Text = "Pause";
            this.btnPlay.UseVisualStyleBackColor = true;
            this.btnPlay.Click += new System.EventHandler(this.btnPlay_Click);
            //
            // btnNextFrame
            //
            this.btnNextFrame.Location = new System.Drawing.Point(103, 86);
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
            this.cboSpeed.Location = new System.Drawing.Point(141, 87);
            this.cboSpeed.Name = "cboSpeed";
            this.cboSpeed.Size = new System.Drawing.Size(62, 21);
            this.cboSpeed.TabIndex = 4;
            //
            // lblSeconds
            //
            this.lblSeconds.Location = new System.Drawing.Point(211, 91);
            this.lblSeconds.Name = "lblSeconds";
            this.lblSeconds.Size = new System.Drawing.Size(50, 13);
            this.lblSeconds.TabIndex = 5;
            this.lblSeconds.Text = "0.00 s";
            //
            // btnStart
            //
            this.btnStart.Location = new System.Drawing.Point(278, 86);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(84, 23);
            this.btnStart.TabIndex = 6;
            this.btnStart.Text = "Start here";
            this.btnStart.UseVisualStyleBackColor = true;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            //
            // btnContact
            //
            this.btnContact.Location = new System.Drawing.Point(368, 86);
            this.btnContact.Name = "btnContact";
            this.btnContact.Size = new System.Drawing.Size(90, 23);
            this.btnContact.TabIndex = 7;
            this.btnContact.Text = "Contact here";
            this.btnContact.UseVisualStyleBackColor = true;
            this.btnContact.Click += new System.EventHandler(this.btnContact_Click);
            //
            // btnEnd
            //
            this.btnEnd.Location = new System.Drawing.Point(464, 86);
            this.btnEnd.Name = "btnEnd";
            this.btnEnd.Size = new System.Drawing.Size(84, 23);
            this.btnEnd.TabIndex = 8;
            this.btnEnd.Text = "End here";
            this.btnEnd.UseVisualStyleBackColor = true;
            this.btnEnd.Click += new System.EventHandler(this.btnEnd_Click);
            //
            // tmrFrame
            //
            this.tmrFrame.Interval = 15;
            this.tmrFrame.Tick += new System.EventHandler(this.tmrFrame_Tick);
            //
            // GestureEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(996, 680);
            this.Controls.Add(this.gbMoments);
            this.Controls.Add(this.Preview);
            this.Controls.Add(this.lblMotion);
            this.Controls.Add(this.cboTarget);
            this.Controls.Add(this.lblTarget);
            this.Controls.Add(this.btnWeapon);
            this.Controls.Add(this.cboBody);
            this.Controls.Add(this.lblBody);
            this.Controls.Add(this.cboHands);
            this.Controls.Add(this.lblHands);
            this.Controls.Add(this.pgGesture);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.MinimumSize = new System.Drawing.Size(1012, 560);
            this.Name = "GestureEditor";
            this.Text = "Gesture Editor";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.GestureEditor_FormClosing);
            this.Shown += new System.EventHandler(this.GestureEditor_Shown);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbMoments.ResumeLayout(false);
            this.gbMoments.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.PropertyGrid pgGesture;
        private System.Windows.Forms.Label lblHands;
        private System.Windows.Forms.ComboBox cboHands;
        private System.Windows.Forms.Label lblBody;
        private System.Windows.Forms.ComboBox cboBody;
        private System.Windows.Forms.Button btnWeapon;
        private System.Windows.Forms.Label lblTarget;
        private System.Windows.Forms.ComboBox cboTarget;
        private System.Windows.Forms.Label lblMotion;
        private ProjectEternity.Editors.LifeSimCharacterEditor.GesturePreviewControl Preview;
        private System.Windows.Forms.GroupBox gbMoments;
        private ProjectEternity.Editors.LifeSimCharacterEditor.GestureTimeline Timeline;
        private System.Windows.Forms.Button btnPreviousFrame;
        private System.Windows.Forms.Button btnPlay;
        private System.Windows.Forms.Button btnNextFrame;
        private System.Windows.Forms.ComboBox cboSpeed;
        private System.Windows.Forms.Label lblSeconds;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnContact;
        private System.Windows.Forms.Button btnEnd;
        private System.Windows.Forms.Timer tmrFrame;
    }
}
