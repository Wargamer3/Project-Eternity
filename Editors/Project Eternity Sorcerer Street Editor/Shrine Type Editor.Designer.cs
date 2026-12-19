namespace ProjectEternity.Editors.SorcererStreetShrineEditor
{
    partial class ShrineTypeEditor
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
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.gbEvents = new System.Windows.Forms.GroupBox();
            this.lstEvent = new System.Windows.Forms.ListBox();
            this.btnAddEvent = new System.Windows.Forms.Button();
            this.btnRemoveEvent = new System.Windows.Forms.Button();
            this.btnMoveEventUp = new System.Windows.Forms.Button();
            this.btnMoveEventDown = new System.Windows.Forms.Button();
            this.menuStrip1.SuspendLayout();
            this.gbEvents.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(434, 24);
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
            // gbEvents
            //
            this.gbEvents.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbEvents.Controls.Add(this.lstEvent);
            this.gbEvents.Controls.Add(this.btnAddEvent);
            this.gbEvents.Controls.Add(this.btnRemoveEvent);
            this.gbEvents.Controls.Add(this.btnMoveEventUp);
            this.gbEvents.Controls.Add(this.btnMoveEventDown);
            this.gbEvents.Location = new System.Drawing.Point(12, 27);
            this.gbEvents.Name = "gbEvents";
            this.gbEvents.Size = new System.Drawing.Size(410, 422);
            this.gbEvents.TabIndex = 1;
            this.gbEvents.TabStop = false;
            this.gbEvents.Text = "Events, in draw order";
            //
            // lstEvent
            //
            this.lstEvent.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lstEvent.FormattingEnabled = true;
            this.lstEvent.IntegralHeight = false;
            this.lstEvent.Location = new System.Drawing.Point(6, 19);
            this.lstEvent.Name = "lstEvent";
            this.lstEvent.Size = new System.Drawing.Size(398, 368);
            this.lstEvent.TabIndex = 0;
            //
            // btnAddEvent
            //
            this.btnAddEvent.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnAddEvent.Location = new System.Drawing.Point(6, 393);
            this.btnAddEvent.Name = "btnAddEvent";
            this.btnAddEvent.Size = new System.Drawing.Size(75, 23);
            this.btnAddEvent.TabIndex = 1;
            this.btnAddEvent.Text = "Add";
            this.btnAddEvent.UseVisualStyleBackColor = true;
            this.btnAddEvent.Click += new System.EventHandler(this.btnAddEvent_Click);
            //
            // btnRemoveEvent
            //
            this.btnRemoveEvent.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnRemoveEvent.Location = new System.Drawing.Point(87, 393);
            this.btnRemoveEvent.Name = "btnRemoveEvent";
            this.btnRemoveEvent.Size = new System.Drawing.Size(75, 23);
            this.btnRemoveEvent.TabIndex = 2;
            this.btnRemoveEvent.Text = "Remove";
            this.btnRemoveEvent.UseVisualStyleBackColor = true;
            this.btnRemoveEvent.Click += new System.EventHandler(this.btnRemoveEvent_Click);
            //
            // btnMoveEventUp
            //
            this.btnMoveEventUp.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnMoveEventUp.Location = new System.Drawing.Point(248, 393);
            this.btnMoveEventUp.Name = "btnMoveEventUp";
            this.btnMoveEventUp.Size = new System.Drawing.Size(75, 23);
            this.btnMoveEventUp.TabIndex = 3;
            this.btnMoveEventUp.Text = "Move Up";
            this.btnMoveEventUp.UseVisualStyleBackColor = true;
            this.btnMoveEventUp.Click += new System.EventHandler(this.btnMoveEventUp_Click);
            //
            // btnMoveEventDown
            //
            this.btnMoveEventDown.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnMoveEventDown.Location = new System.Drawing.Point(329, 393);
            this.btnMoveEventDown.Name = "btnMoveEventDown";
            this.btnMoveEventDown.Size = new System.Drawing.Size(75, 23);
            this.btnMoveEventDown.TabIndex = 4;
            this.btnMoveEventDown.Text = "Move Down";
            this.btnMoveEventDown.UseVisualStyleBackColor = true;
            this.btnMoveEventDown.Click += new System.EventHandler(this.btnMoveEventDown_Click);
            //
            // ShrineTypeEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(434, 461);
            this.Controls.Add(this.gbEvents);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "ShrineTypeEditor";
            this.Text = "Shrine Type Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbEvents.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.GroupBox gbEvents;
        private System.Windows.Forms.ListBox lstEvent;
        private System.Windows.Forms.Button btnAddEvent;
        private System.Windows.Forms.Button btnRemoveEvent;
        private System.Windows.Forms.Button btnMoveEventUp;
        private System.Windows.Forms.Button btnMoveEventDown;
    }
}
