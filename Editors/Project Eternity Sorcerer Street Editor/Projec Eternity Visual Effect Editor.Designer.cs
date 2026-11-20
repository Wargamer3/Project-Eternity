using System.Windows.Forms;

namespace ProjectEternity.Editors.SorcererStreetEffectEditor
{
    partial class ProjecEternityVisualEffectEditor
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.mnuToolBar = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.lblStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.tvEffect = new System.Windows.Forms.TreeView();
            this.splitPreview = new System.Windows.Forms.SplitContainer();
            this.panPreview = new System.Windows.Forms.Panel();
            this.Preview = new EffectPreviewControl();
            this.trkAnimationTime = new System.Windows.Forms.TrackBar();
            this.pgEffect = new System.Windows.Forms.PropertyGrid();
            this.AddEmitter = new System.Windows.Forms.ToolStripMenuItem();
            this.Add = new System.Windows.Forms.ToolStripMenuItem();
            this.Move = new System.Windows.Forms.ToolStripMenuItem();
            this.Image = new System.Windows.Forms.ToolStripMenuItem();
            this.Fade = new System.Windows.Forms.ToolStripMenuItem();
            this.Play = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuToolBar.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitPreview)).BeginInit();
            this.splitPreview.Panel1.SuspendLayout();
            this.splitPreview.Panel2.SuspendLayout();
            this.splitPreview.SuspendLayout();
            this.panPreview.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.trkAnimationTime)).BeginInit();
            this.SuspendLayout();
            // 
            // mnuToolBar
            // 
            this.mnuToolBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave,
            this.AddEmitter,
            this.Add,
            this.Move,
            this.Image,
            this.Fade,
            this.Play});
            this.mnuToolBar.Location = new System.Drawing.Point(0, 0);
            this.mnuToolBar.Name = "mnuToolBar";
            this.mnuToolBar.Size = new System.Drawing.Size(1000, 24);
            this.mnuToolBar.TabIndex = 0;
            // 
            // tsmSave
            // 
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            // 
            // AddEmitter
            //
            this.AddEmitter.Name = "AddEmitter";
            this.AddEmitter.Text = "Add emitter";
            this.AddEmitter.Click += new System.EventHandler(this.AddEmitter_Click);
            //
            // Add
            //
            this.Add.Name = "Add";
            this.Add.Text = "Add quad";
            this.Add.Click += new System.EventHandler(this.Add_Click);
            //
            // Move
            //
            this.Move.Name = "Move";
            this.Move.Text = "Add movement";
            this.Move.Click += new System.EventHandler(this.Move_Click);
            //
            // Image
            //
            this.Image.Name = "Image";
            this.Image.Text = "Set image";
            this.Image.Click += new System.EventHandler(this.Image_Click);
            //
            // Fade
            //
            this.Fade.Name = "Fade";
            this.Fade.Text = "Add fade";
            this.Fade.Click += new System.EventHandler(this.Fade_Click);
            //
            // Play
            //
            this.Play.Name = "Play";
            this.Play.Text = "Play / pause";
            this.Play.Click += new System.EventHandler(this.Play_Click);
            //
            // statusStrip1
            // 
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblStatus});
            this.statusStrip1.Location = new System.Drawing.Point(0, 678);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Size = new System.Drawing.Size(1000, 22);
            this.statusStrip1.TabIndex = 1;
            // 
            // lblStatus
            // 
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(0, 17);
            // 
            // splitMain
            // 
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Location = new System.Drawing.Point(0, 24);
            this.splitMain.Name = "splitMain";
            this.splitMain.Size = new System.Drawing.Size(1000, 654);
            this.splitMain.SplitterDistance = 280;
            this.splitMain.TabIndex = 2;
            // 
            // splitMain.Panel1
            // 
            this.splitMain.Panel1.Controls.Add(this.tvEffect);
            // 
            // splitMain.Panel2
            // 
            this.splitMain.Panel2.Controls.Add(this.splitPreview);
            // 
            // tvEffect
            // 
            this.tvEffect.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tvEffect.HideSelection = false;
            this.tvEffect.Location = new System.Drawing.Point(0, 0);
            this.tvEffect.Name = "tvEffect";
            this.tvEffect.Size = new System.Drawing.Size(280, 654);
            this.tvEffect.TabIndex = 0;
            this.tvEffect.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.tvEffect_AfterSelect);
            // 
            // splitPreview
            // 
            this.splitPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitPreview.Location = new System.Drawing.Point(0, 0);
            this.splitPreview.Name = "splitPreview";
            this.splitPreview.Orientation = System.Windows.Forms.Orientation.Horizontal;
            this.splitPreview.Size = new System.Drawing.Size(716, 654);
            this.splitPreview.SplitterDistance = 360;
            this.splitPreview.TabIndex = 0;
            // 
            // splitPreview.Panel1
            // 
            this.splitPreview.Panel1.Controls.Add(this.panPreview);
            // 
            // splitPreview.Panel2
            // 
            this.splitPreview.Panel2.Controls.Add(this.pgEffect);
            // 
            // panPreview
            // 
            this.panPreview.Controls.Add(this.Preview);
            this.panPreview.Controls.Add(this.trkAnimationTime);
            this.panPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panPreview.Location = new System.Drawing.Point(0, 0);
            this.panPreview.Name = "panPreview";
            this.panPreview.Size = new System.Drawing.Size(716, 360);
            this.panPreview.TabIndex = 0;
            // 
            // Preview
            // 
            this.Preview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.Preview.Location = new System.Drawing.Point(0, 0);
            this.Preview.Name = "Preview";
            this.Preview.Size = new System.Drawing.Size(716, 315);
            this.Preview.TabIndex = 0;
            // 
            // trkTime
            // 
            this.trkAnimationTime.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.trkAnimationTime.Location = new System.Drawing.Point(0, 315);
            this.trkAnimationTime.Maximum = 0;
            this.trkAnimationTime.Name = "trkTime";
            this.trkAnimationTime.Size = new System.Drawing.Size(716, 45);
            this.trkAnimationTime.TabIndex = 1;
            this.trkAnimationTime.TickFrequency = 100;
            this.trkAnimationTime.Scroll += new System.EventHandler(this.trkAnimationTime_Scroll);
            // 
            // pgEffect
            // 
            this.pgEffect.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgEffect.Location = new System.Drawing.Point(0, 0);
            this.pgEffect.Name = "pgEffect";
            this.pgEffect.Size = new System.Drawing.Size(716, 290);
            this.pgEffect.TabIndex = 0;
            this.pgEffect.PropertyValueChanged += new System.Windows.Forms.PropertyValueChangedEventHandler(this.pgEffect_PropertyValueChanged);
            // 
            // PefxEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1000, 700);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.mnuToolBar);
            this.Controls.Add(this.statusStrip1);
            this.MainMenuStrip = this.mnuToolBar;
            this.Name = "PefxEditor";
            this.Text = "Project Eternity Effect Editor";
            this.mnuToolBar.ResumeLayout(false);
            this.mnuToolBar.PerformLayout();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            this.splitPreview.Panel1.ResumeLayout(false);
            this.splitPreview.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitPreview)).EndInit();
            this.splitPreview.ResumeLayout(false);
            this.panPreview.ResumeLayout(false);
            this.panPreview.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.trkAnimationTime)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.MenuStrip mnuToolBar;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel lblStatus;
        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.TreeView tvEffect;
        private System.Windows.Forms.SplitContainer splitPreview;
        private System.Windows.Forms.Panel panPreview;
        private EffectPreviewControl Preview;
        private System.Windows.Forms.TrackBar trkAnimationTime;
        private System.Windows.Forms.PropertyGrid pgEffect;
        private System.Windows.Forms.ToolStripMenuItem AddEmitter;
        private System.Windows.Forms.ToolStripMenuItem Add;
        private System.Windows.Forms.ToolStripMenuItem Move;
        private System.Windows.Forms.ToolStripMenuItem Image;
        private System.Windows.Forms.ToolStripMenuItem Fade;
        private System.Windows.Forms.ToolStripMenuItem Play;
    }
}
