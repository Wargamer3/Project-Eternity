namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class TraitEditor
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
            this.lblSkillChain = new System.Windows.Forms.Label();
            this.txtSkillChain = new System.Windows.Forms.TextBox();
            this.btnSetSkillChain = new System.Windows.Forms.Button();
            this.gbUnlockables = new System.Windows.Forms.GroupBox();
            this.cbUnlockableType = new System.Windows.Forms.ComboBox();
            this.lblUnlockableType = new System.Windows.Forms.Label();
            this.pgUnlockable = new System.Windows.Forms.PropertyGrid();
            this.btnDeleteUnlockable = new System.Windows.Forms.Button();
            this.lsUnlockables = new System.Windows.Forms.ListBox();
            this.btnAddUnlockable = new System.Windows.Forms.Button();
            this.gbGroups = new System.Windows.Forms.GroupBox();
            this.txtGroups = new System.Windows.Forms.TextBox();
            this.gbUnlockableRequirements = new System.Windows.Forms.GroupBox();
            this.cbRequirementType = new System.Windows.Forms.ComboBox();
            this.pgRequirement = new System.Windows.Forms.PropertyGrid();
            this.btnDeleteUnlockRequirement = new System.Windows.Forms.Button();
            this.lsUnlockRequirements = new System.Windows.Forms.ListBox();
            this.lblRequirementType = new System.Windows.Forms.Label();
            this.btnAddUnlockRequirement = new System.Windows.Forms.Button();
            this.menuStrip1.SuspendLayout();
            this.gbItemInformation.SuspendLayout();
            this.gbUnlockables.SuspendLayout();
            this.gbUnlockableRequirements.SuspendLayout();
            this.gbGroups.SuspendLayout();
            this.SuspendLayout();
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(542, 24);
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
            this.gbItemInformation.Controls.Add(this.lblSkillChain);
            this.gbItemInformation.Controls.Add(this.txtSkillChain);
            this.gbItemInformation.Controls.Add(this.btnSetSkillChain);
            this.gbItemInformation.Location = new System.Drawing.Point(12, 27);
            this.gbItemInformation.Name = "gbItemInformation";
            this.gbItemInformation.Size = new System.Drawing.Size(395, 174);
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
            // lblSkillChain
            // 
            this.lblSkillChain.AutoSize = true;
            this.lblSkillChain.Location = new System.Drawing.Point(6, 150);
            this.lblSkillChain.Name = "lblSkillChain";
            this.lblSkillChain.Size = new System.Drawing.Size(60, 13);
            this.lblSkillChain.TabIndex = 74;
            this.lblSkillChain.Text = "Skill chain:";
            // 
            // txtSkillChain
            // 
            this.txtSkillChain.Location = new System.Drawing.Point(72, 147);
            this.txtSkillChain.Name = "txtSkillChain";
            this.txtSkillChain.ReadOnly = true;
            this.txtSkillChain.Size = new System.Drawing.Size(255, 20);
            this.txtSkillChain.TabIndex = 75;
            // 
            // btnSetSkillChain
            // 
            this.btnSetSkillChain.Location = new System.Drawing.Point(333, 145);
            this.btnSetSkillChain.Name = "btnSetSkillChain";
            this.btnSetSkillChain.Size = new System.Drawing.Size(56, 23);
            this.btnSetSkillChain.TabIndex = 76;
            this.btnSetSkillChain.Text = "Set";
            this.btnSetSkillChain.UseVisualStyleBackColor = true;
            this.btnSetSkillChain.Click += new System.EventHandler(this.btnSetSkillChain_Click);
            // 
            // gbUnlockables
            // 
            this.gbUnlockables.Controls.Add(this.cbUnlockableType);
            this.gbUnlockables.Controls.Add(this.lblUnlockableType);
            this.gbUnlockables.Controls.Add(this.pgUnlockable);
            this.gbUnlockables.Controls.Add(this.btnDeleteUnlockable);
            this.gbUnlockables.Controls.Add(this.lsUnlockables);
            this.gbUnlockables.Controls.Add(this.btnAddUnlockable);
            this.gbUnlockables.Location = new System.Drawing.Point(12, 207);
            this.gbUnlockables.Name = "gbUnlockables";
            this.gbUnlockables.Size = new System.Drawing.Size(256, 400);
            this.gbUnlockables.TabIndex = 68;
            this.gbUnlockables.TabStop = false;
            this.gbUnlockables.Text = "Unlockables";
            // 
            // cbUnlockableType
            // 
            this.cbUnlockableType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbUnlockableType.FormattingEnabled = true;
            this.cbUnlockableType.Location = new System.Drawing.Point(6, 120);
            this.cbUnlockableType.Name = "cbUnlockableType";
            this.cbUnlockableType.Size = new System.Drawing.Size(244, 21);
            this.cbUnlockableType.TabIndex = 72;
            this.cbUnlockableType.SelectedIndexChanged += new System.EventHandler(this.cbUnlockableType_SelectedIndexChanged);
            // 
            // lblUnlockableType
            // 
            this.lblUnlockableType.AutoSize = true;
            this.lblUnlockableType.Location = new System.Drawing.Point(6, 104);
            this.lblUnlockableType.Name = "lblUnlockableType";
            this.lblUnlockableType.Size = new System.Drawing.Size(88, 13);
            this.lblUnlockableType.TabIndex = 70;
            this.lblUnlockableType.Text = "Unlockable Type";
            // 
            // pgUnlockable
            // 
            this.pgUnlockable.Location = new System.Drawing.Point(6, 147);
            this.pgUnlockable.Name = "pgUnlockable";
            this.pgUnlockable.Size = new System.Drawing.Size(244, 248);
            this.pgUnlockable.TabIndex = 69;
            // 
            // btnDeleteUnlockable
            // 
            this.btnDeleteUnlockable.Location = new System.Drawing.Point(163, 48);
            this.btnDeleteUnlockable.Name = "btnDeleteUnlockable";
            this.btnDeleteUnlockable.Size = new System.Drawing.Size(87, 23);
            this.btnDeleteUnlockable.TabIndex = 68;
            this.btnDeleteUnlockable.Text = "Delete";
            this.btnDeleteUnlockable.UseVisualStyleBackColor = true;
            this.btnDeleteUnlockable.Click += new System.EventHandler(this.btnDeleteUnlockable_Click);
            // 
            // lsUnlockables
            // 
            this.lsUnlockables.FormattingEnabled = true;
            this.lsUnlockables.Location = new System.Drawing.Point(9, 19);
            this.lsUnlockables.Name = "lsUnlockables";
            this.lsUnlockables.Size = new System.Drawing.Size(148, 82);
            this.lsUnlockables.TabIndex = 65;
            this.lsUnlockables.SelectedIndexChanged += new System.EventHandler(this.lsUnlockables_SelectedIndexChanged);
            // 
            // btnAddUnlockable
            // 
            this.btnAddUnlockable.Location = new System.Drawing.Point(163, 19);
            this.btnAddUnlockable.Name = "btnAddUnlockable";
            this.btnAddUnlockable.Size = new System.Drawing.Size(87, 23);
            this.btnAddUnlockable.TabIndex = 25;
            this.btnAddUnlockable.Text = "Add";
            this.btnAddUnlockable.UseVisualStyleBackColor = true;
            this.btnAddUnlockable.Click += new System.EventHandler(this.btnAddUnlockable_Click);
            // 
            // gbUnlockableRequirements
            // 
            this.gbUnlockableRequirements.Controls.Add(this.cbRequirementType);
            this.gbUnlockableRequirements.Controls.Add(this.pgRequirement);
            this.gbUnlockableRequirements.Controls.Add(this.btnDeleteUnlockRequirement);
            this.gbUnlockableRequirements.Controls.Add(this.lsUnlockRequirements);
            this.gbUnlockableRequirements.Controls.Add(this.lblRequirementType);
            this.gbUnlockableRequirements.Controls.Add(this.btnAddUnlockRequirement);
            this.gbUnlockableRequirements.Enabled = false;
            this.gbUnlockableRequirements.Location = new System.Drawing.Point(274, 207);
            this.gbUnlockableRequirements.Name = "gbUnlockableRequirements";
            this.gbUnlockableRequirements.Size = new System.Drawing.Size(256, 400);
            this.gbUnlockableRequirements.TabIndex = 69;
            this.gbUnlockableRequirements.TabStop = false;
            this.gbUnlockableRequirements.Text = "Unlockable Requirements";
            // 
            // cbRequirementType
            // 
            this.cbRequirementType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbRequirementType.FormattingEnabled = true;
            this.cbRequirementType.Location = new System.Drawing.Point(6, 120);
            this.cbRequirementType.Name = "cbRequirementType";
            this.cbRequirementType.Size = new System.Drawing.Size(244, 21);
            this.cbRequirementType.TabIndex = 73;
            this.cbRequirementType.SelectedIndexChanged += new System.EventHandler(this.cbRequirementType_SelectedIndexChanged);
            // 
            // pgRequirement
            // 
            this.pgRequirement.Location = new System.Drawing.Point(6, 147);
            this.pgRequirement.Name = "pgRequirement";
            this.pgRequirement.Size = new System.Drawing.Size(244, 248);
            this.pgRequirement.TabIndex = 69;
            // 
            // btnDeleteUnlockRequirement
            // 
            this.btnDeleteUnlockRequirement.Location = new System.Drawing.Point(163, 48);
            this.btnDeleteUnlockRequirement.Name = "btnDeleteUnlockRequirement";
            this.btnDeleteUnlockRequirement.Size = new System.Drawing.Size(87, 23);
            this.btnDeleteUnlockRequirement.TabIndex = 68;
            this.btnDeleteUnlockRequirement.Text = "Delete";
            this.btnDeleteUnlockRequirement.UseVisualStyleBackColor = true;
            this.btnDeleteUnlockRequirement.Click += new System.EventHandler(this.btnDeleteUnlockRequirement_Click);
            // 
            // lsUnlockRequirements
            // 
            this.lsUnlockRequirements.FormattingEnabled = true;
            this.lsUnlockRequirements.Location = new System.Drawing.Point(9, 19);
            this.lsUnlockRequirements.Name = "lsUnlockRequirements";
            this.lsUnlockRequirements.Size = new System.Drawing.Size(148, 82);
            this.lsUnlockRequirements.TabIndex = 65;
            this.lsUnlockRequirements.SelectedIndexChanged += new System.EventHandler(this.lsUnlockRequirements_SelectedIndexChanged);
            // 
            // lblRequirementType
            // 
            this.lblRequirementType.AutoSize = true;
            this.lblRequirementType.Location = new System.Drawing.Point(6, 104);
            this.lblRequirementType.Name = "lblRequirementType";
            this.lblRequirementType.Size = new System.Drawing.Size(94, 13);
            this.lblRequirementType.TabIndex = 28;
            this.lblRequirementType.Text = "Requirement Type";
            // 
            // btnAddUnlockRequirement
            // 
            this.btnAddUnlockRequirement.Location = new System.Drawing.Point(163, 19);
            this.btnAddUnlockRequirement.Name = "btnAddUnlockRequirement";
            this.btnAddUnlockRequirement.Size = new System.Drawing.Size(87, 23);
            this.btnAddUnlockRequirement.TabIndex = 25;
            this.btnAddUnlockRequirement.Text = "Add";
            this.btnAddUnlockRequirement.UseVisualStyleBackColor = true;
            this.btnAddUnlockRequirement.Click += new System.EventHandler(this.btnAddUnlockRequirement_Click);
            // 
            // TraitEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            //
            // gbGroups
            //
            this.gbGroups.Controls.Add(this.txtGroups);
            this.gbGroups.Location = new System.Drawing.Point(413, 27);
            this.gbGroups.Name = "gbGroups";
            this.gbGroups.Size = new System.Drawing.Size(117, 174);
            this.gbGroups.TabIndex = 40;
            this.gbGroups.TabStop = false;
            this.gbGroups.Text = "Groups, one per line";
            //
            // txtGroups
            //
            this.txtGroups.Location = new System.Drawing.Point(6, 19);
            this.txtGroups.Multiline = true;
            this.txtGroups.Name = "txtGroups";
            this.txtGroups.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtGroups.Size = new System.Drawing.Size(105, 149);
            this.txtGroups.TabIndex = 41;
            this.ClientSize = new System.Drawing.Size(542, 619);
            this.Controls.Add(this.menuStrip1);
            this.Controls.Add(this.gbItemInformation);
            this.Controls.Add(this.gbUnlockables);
            this.Controls.Add(this.gbUnlockableRequirements);
            this.Controls.Add(this.gbGroups);
            this.Name = "TraitEditor";
            this.Text = "Trait Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbItemInformation.ResumeLayout(false);
            this.gbItemInformation.PerformLayout();
            this.gbUnlockables.ResumeLayout(false);
            this.gbUnlockables.PerformLayout();
            this.gbUnlockableRequirements.ResumeLayout(false);
            this.gbUnlockableRequirements.PerformLayout();
            this.gbGroups.ResumeLayout(false);
            this.gbGroups.PerformLayout();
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
        private System.Windows.Forms.Label lblSkillChain;
        private System.Windows.Forms.TextBox txtSkillChain;
        private System.Windows.Forms.Button btnSetSkillChain;
        private System.Windows.Forms.GroupBox gbUnlockables;
        private System.Windows.Forms.ComboBox cbUnlockableType;
        private System.Windows.Forms.Label lblUnlockableType;
        private System.Windows.Forms.PropertyGrid pgUnlockable;
        private System.Windows.Forms.Button btnDeleteUnlockable;
        private System.Windows.Forms.ListBox lsUnlockables;
        private System.Windows.Forms.Button btnAddUnlockable;
        private System.Windows.Forms.GroupBox gbGroups;
        private System.Windows.Forms.TextBox txtGroups;
        private System.Windows.Forms.GroupBox gbUnlockableRequirements;
        private System.Windows.Forms.ComboBox cbRequirementType;
        private System.Windows.Forms.PropertyGrid pgRequirement;
        private System.Windows.Forms.Button btnDeleteUnlockRequirement;
        private System.Windows.Forms.ListBox lsUnlockRequirements;
        private System.Windows.Forms.Label lblRequirementType;
        private System.Windows.Forms.Button btnAddUnlockRequirement;
    }
}