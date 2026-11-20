namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class BehaviorSetEditor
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
            this.gbItemInformation = new System.Windows.Forms.GroupBox();
            this.txtDescription = new System.Windows.Forms.TextBox();
            this.lblDescription = new System.Windows.Forms.Label();
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.gbBehaviors = new System.Windows.Forms.GroupBox();
            this.cbBehaviorType = new System.Windows.Forms.ComboBox();
            this.lblBehaviorType = new System.Windows.Forms.Label();
            this.pgBehavior = new System.Windows.Forms.PropertyGrid();
            this.btnDeleteBehavior = new System.Windows.Forms.Button();
            this.lsBehaviors = new System.Windows.Forms.ListBox();
            this.btnAddBehavior = new System.Windows.Forms.Button();
            this.menuStrip1.SuspendLayout();
            this.gbItemInformation.SuspendLayout();
            this.gbBehaviors.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(536, 24);
            this.menuStrip1.TabIndex = 66;
            this.menuStrip1.Text = "menuStrip1";
            //
            // tsmSave
            //
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            //
            // gbItemInformation
            //
            this.gbItemInformation.Controls.Add(this.txtDescription);
            this.gbItemInformation.Controls.Add(this.lblDescription);
            this.gbItemInformation.Controls.Add(this.lblName);
            this.gbItemInformation.Controls.Add(this.txtName);
            this.gbItemInformation.Location = new System.Drawing.Point(12, 27);
            this.gbItemInformation.Name = "gbItemInformation";
            this.gbItemInformation.Size = new System.Drawing.Size(395, 145);
            this.gbItemInformation.TabIndex = 67;
            this.gbItemInformation.TabStop = false;
            this.gbItemInformation.Text = "Basic Information";
            //
            // txtDescription
            //
            this.txtDescription.Location = new System.Drawing.Point(9, 58);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.Size = new System.Drawing.Size(383, 82);
            this.txtDescription.TabIndex = 73;
            //
            // lblDescription
            //
            this.lblDescription.AutoSize = true;
            this.lblDescription.Location = new System.Drawing.Point(6, 42);
            this.lblDescription.Name = "lblDescription";
            this.lblDescription.Size = new System.Drawing.Size(63, 13);
            this.lblDescription.TabIndex = 72;
            this.lblDescription.Text = "Description:";
            //
            // lblName
            //
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(6, 22);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(38, 13);
            this.lblName.TabIndex = 23;
            this.lblName.Text = "Name:";
            //
            // txtName
            //
            this.txtName.Location = new System.Drawing.Point(50, 19);
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(339, 20);
            this.txtName.TabIndex = 22;
            //
            // gbBehaviors
            //
            this.gbBehaviors.Controls.Add(this.cbBehaviorType);
            this.gbBehaviors.Controls.Add(this.lblBehaviorType);
            this.gbBehaviors.Controls.Add(this.pgBehavior);
            this.gbBehaviors.Controls.Add(this.btnDeleteBehavior);
            this.gbBehaviors.Controls.Add(this.lsBehaviors);
            this.gbBehaviors.Controls.Add(this.btnAddBehavior);
            this.gbBehaviors.Location = new System.Drawing.Point(12, 178);
            this.gbBehaviors.Name = "gbBehaviors";
            this.gbBehaviors.Size = new System.Drawing.Size(509, 293);
            this.gbBehaviors.TabIndex = 83;
            this.gbBehaviors.TabStop = false;
            this.gbBehaviors.Text = "Behaviors";
            //
            // cbBehaviorType
            //
            this.cbBehaviorType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbBehaviorType.FormattingEnabled = true;
            this.cbBehaviorType.Location = new System.Drawing.Point(6, 253);
            this.cbBehaviorType.Name = "cbBehaviorType";
            this.cbBehaviorType.Size = new System.Drawing.Size(244, 21);
            this.cbBehaviorType.TabIndex = 72;
            this.cbBehaviorType.SelectedIndexChanged += new System.EventHandler(this.cbBehaviorType_SelectedIndexChanged);
            //
            // lblBehaviorType
            //
            this.lblBehaviorType.AutoSize = true;
            this.lblBehaviorType.Location = new System.Drawing.Point(6, 237);
            this.lblBehaviorType.Name = "lblBehaviorType";
            this.lblBehaviorType.Size = new System.Drawing.Size(77, 13);
            this.lblBehaviorType.TabIndex = 70;
            this.lblBehaviorType.Text = "Behavior Type";
            //
            // pgBehavior
            //
            this.pgBehavior.Location = new System.Drawing.Point(256, 19);
            this.pgBehavior.Name = "pgBehavior";
            this.pgBehavior.Size = new System.Drawing.Size(244, 255);
            this.pgBehavior.TabIndex = 69;
            //
            // btnDeleteBehavior
            //
            this.btnDeleteBehavior.Location = new System.Drawing.Point(163, 211);
            this.btnDeleteBehavior.Name = "btnDeleteBehavior";
            this.btnDeleteBehavior.Size = new System.Drawing.Size(87, 23);
            this.btnDeleteBehavior.TabIndex = 68;
            this.btnDeleteBehavior.Text = "Delete";
            this.btnDeleteBehavior.UseVisualStyleBackColor = true;
            this.btnDeleteBehavior.Click += new System.EventHandler(this.btnDeleteBehavior_Click);
            //
            // lsBehaviors
            //
            this.lsBehaviors.FormattingEnabled = true;
            this.lsBehaviors.Location = new System.Drawing.Point(9, 19);
            this.lsBehaviors.Name = "lsBehaviors";
            this.lsBehaviors.Size = new System.Drawing.Size(241, 186);
            this.lsBehaviors.TabIndex = 65;
            this.lsBehaviors.SelectedIndexChanged += new System.EventHandler(this.lsBehaviors_SelectedIndexChanged);
            //
            // btnAddBehavior
            //
            this.btnAddBehavior.Location = new System.Drawing.Point(6, 211);
            this.btnAddBehavior.Name = "btnAddBehavior";
            this.btnAddBehavior.Size = new System.Drawing.Size(87, 23);
            this.btnAddBehavior.TabIndex = 25;
            this.btnAddBehavior.Text = "Add";
            this.btnAddBehavior.UseVisualStyleBackColor = true;
            this.btnAddBehavior.Click += new System.EventHandler(this.btnAddBehavior_Click);
            //
            // BehaviorSetEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(536, 480);
            this.Controls.Add(this.gbBehaviors);
            this.Controls.Add(this.menuStrip1);
            this.Controls.Add(this.gbItemInformation);
            this.Name = "BehaviorSetEditor";
            this.Text = "Behavior Set Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbItemInformation.ResumeLayout(false);
            this.gbItemInformation.PerformLayout();
            this.gbBehaviors.ResumeLayout(false);
            this.gbBehaviors.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.GroupBox gbItemInformation;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.TextBox txtDescription;
        private System.Windows.Forms.Label lblDescription;
        private System.Windows.Forms.GroupBox gbBehaviors;
        private System.Windows.Forms.ComboBox cbBehaviorType;
        private System.Windows.Forms.Label lblBehaviorType;
        private System.Windows.Forms.PropertyGrid pgBehavior;
        private System.Windows.Forms.Button btnDeleteBehavior;
        private System.Windows.Forms.ListBox lsBehaviors;
        private System.Windows.Forms.Button btnAddBehavior;
    }
}