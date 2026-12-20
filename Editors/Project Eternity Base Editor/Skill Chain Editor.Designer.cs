namespace ProjectEternity.Editors.SkillChainEditor
{
    partial class SkillChainEditor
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
            this.gbSkillChain = new System.Windows.Forms.GroupBox();
            this.tvSkills = new System.Windows.Forms.TreeView();
            this.lblDescription = new System.Windows.Forms.Label();
            this.txtDescription = new System.Windows.Forms.TextBox();
            this.lblActivationChance = new System.Windows.Forms.Label();
            this.txtActivationChance = new System.Windows.Forms.NumericUpDown();
            this.lblTargetType = new System.Windows.Forms.Label();
            this.cboTargetType = new System.Windows.Forms.ComboBox();
            this.pgTarget = new System.Windows.Forms.PropertyGrid();
            this.cmsSkillChain = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.tsmNewEffect = new System.Windows.Forms.ToolStripMenuItem();
            this.tsmNewRequirement = new System.Windows.Forms.ToolStripMenuItem();
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.tsmSave = new System.Windows.Forms.ToolStripMenuItem();
            this.tsmExpendAll = new System.Windows.Forms.ToolStripMenuItem();
            this.tsmCollapseAll = new System.Windows.Forms.ToolStripMenuItem();
            this.gbEffects = new System.Windows.Forms.GroupBox();
            this.lstEffects = new System.Windows.Forms.ListBox();
            this.btnRemoveEffect = new System.Windows.Forms.Button();
            this.btnAddEffects = new System.Windows.Forms.Button();
            this.cboEffectType = new System.Windows.Forms.ComboBox();
            this.pgEffect = new System.Windows.Forms.PropertyGrid();
            this.gbRequirements = new System.Windows.Forms.GroupBox();
            this.lstRequirements = new System.Windows.Forms.ListBox();
            this.btnRemoveRequirement = new System.Windows.Forms.Button();
            this.btnAddRequirement = new System.Windows.Forms.Button();
            this.cboRequirementType = new System.Windows.Forms.ComboBox();
            this.pgRequirement = new System.Windows.Forms.PropertyGrid();
            this.gbSkillChain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtActivationChance)).BeginInit();
            this.cmsSkillChain.SuspendLayout();
            this.menuStrip1.SuspendLayout();
            this.gbEffects.SuspendLayout();
            this.gbRequirements.SuspendLayout();
            this.SuspendLayout();
            // 
            // gbSkillChain
            // 
            this.gbSkillChain.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.gbSkillChain.Controls.Add(this.pgTarget);
            this.gbSkillChain.Controls.Add(this.cboTargetType);
            this.gbSkillChain.Controls.Add(this.lblTargetType);
            this.gbSkillChain.Controls.Add(this.txtActivationChance);
            this.gbSkillChain.Controls.Add(this.lblActivationChance);
            this.gbSkillChain.Controls.Add(this.txtDescription);
            this.gbSkillChain.Controls.Add(this.lblDescription);
            this.gbSkillChain.Controls.Add(this.tvSkills);
            this.gbSkillChain.Location = new System.Drawing.Point(12, 27);
            this.gbSkillChain.Name = "gbSkillChain";
            this.gbSkillChain.Size = new System.Drawing.Size(218, 340);
            this.gbSkillChain.TabIndex = 2;
            this.gbSkillChain.TabStop = false;
            this.gbSkillChain.Text = "Skill Chain";
            // 
            // tvSkills
            // 
            this.tvSkills.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tvSkills.ContextMenuStrip = this.cmsSkillChain;
            this.tvSkills.Location = new System.Drawing.Point(6, 19);
            this.tvSkills.Name = "tvSkills";
            this.tvSkills.Size = new System.Drawing.Size(206, 128);
            this.tvSkills.TabIndex = 4;
            this.tvSkills.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.tvSkills_AfterSelect);
            //
            // lblDescription
            //
            this.lblDescription.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.lblDescription.AutoSize = true;
            this.lblDescription.Location = new System.Drawing.Point(6, 296);
            this.lblDescription.Name = "lblDescription";
            this.lblDescription.Size = new System.Drawing.Size(60, 13);
            this.lblDescription.TabIndex = 1;
            this.lblDescription.Text = "Description";
            //
            // txtDescription
            //
            this.txtDescription.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtDescription.Enabled = false;
            this.txtDescription.Location = new System.Drawing.Point(6, 312);
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.Size = new System.Drawing.Size(206, 20);
            this.txtDescription.TabIndex = 2;
            this.txtDescription.TextChanged += new System.EventHandler(this.txtDescription_TextChanged);
            //
            // lblActivationChance
            //
            this.lblActivationChance.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.lblActivationChance.AutoSize = true;
            this.lblActivationChance.Location = new System.Drawing.Point(6, 156);
            this.lblActivationChance.Name = "lblActivationChance";
            this.lblActivationChance.Size = new System.Drawing.Size(111, 13);
            this.lblActivationChance.TabIndex = 5;
            this.lblActivationChance.Text = "Activation chance (%)";
            //
            // txtActivationChance
            //
            this.txtActivationChance.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtActivationChance.Enabled = false;
            this.txtActivationChance.Location = new System.Drawing.Point(132, 154);
            this.txtActivationChance.Name = "txtActivationChance";
            this.txtActivationChance.Size = new System.Drawing.Size(80, 20);
            this.txtActivationChance.TabIndex = 6;
            this.txtActivationChance.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.txtActivationChance.ValueChanged += new System.EventHandler(this.txtActivationChance_ValueChanged);
            //
            // lblTargetType
            //
            this.lblTargetType.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.lblTargetType.AutoSize = true;
            this.lblTargetType.Location = new System.Drawing.Point(6, 182);
            this.lblTargetType.Name = "lblTargetType";
            this.lblTargetType.Size = new System.Drawing.Size(38, 13);
            this.lblTargetType.TabIndex = 7;
            this.lblTargetType.Text = "Target";
            //
            // cboTargetType
            //
            this.cboTargetType.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.cboTargetType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTargetType.Enabled = false;
            this.cboTargetType.FormattingEnabled = true;
            this.cboTargetType.Location = new System.Drawing.Point(60, 179);
            this.cboTargetType.Name = "cboTargetType";
            this.cboTargetType.Size = new System.Drawing.Size(152, 21);
            this.cboTargetType.TabIndex = 8;
            this.cboTargetType.SelectedIndexChanged += new System.EventHandler(this.cboTargetType_SelectedIndexChanged);
            //
            // pgTarget
            //
            this.pgTarget.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pgTarget.HelpVisible = false;
            this.pgTarget.Location = new System.Drawing.Point(6, 206);
            this.pgTarget.Name = "pgTarget";
            this.pgTarget.Size = new System.Drawing.Size(206, 84);
            this.pgTarget.TabIndex = 9;
            this.pgTarget.ToolbarVisible = false;
            //
            // cmsSkillChain
            // 
            this.cmsSkillChain.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmNewEffect,
            this.tsmNewRequirement});
            this.cmsSkillChain.Name = "cmsSkillChain";
            this.cmsSkillChain.Size = new System.Drawing.Size(170, 48);
            // 
            // tsmNewEffect
            // 
            this.tsmNewEffect.Name = "tsmNewEffect";
            this.tsmNewEffect.Size = new System.Drawing.Size(169, 22);
            this.tsmNewEffect.Text = "New Effect";
            this.tsmNewEffect.Click += new System.EventHandler(this.tsmNewEffect_Click);
            // 
            // tsmNewRequirement
            // 
            this.tsmNewRequirement.Name = "tsmNewRequirement";
            this.tsmNewRequirement.Size = new System.Drawing.Size(169, 22);
            this.tsmNewRequirement.Text = "New Requirement";
            this.tsmNewRequirement.Click += new System.EventHandler(this.tsmNewRequirement_Click);
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave,
            this.tsmExpendAll,
            this.tsmCollapseAll});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(617, 24);
            this.menuStrip1.TabIndex = 3;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // tsmSave
            // 
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            // 
            // tsmExpendAll
            // 
            this.tsmExpendAll.Name = "tsmExpendAll";
            this.tsmExpendAll.Size = new System.Drawing.Size(75, 20);
            this.tsmExpendAll.Text = "Expend All";
            this.tsmExpendAll.Click += new System.EventHandler(this.tsmExpendAll_Click);
            // 
            // tsmCollapseAll
            // 
            this.tsmCollapseAll.Name = "tsmCollapseAll";
            this.tsmCollapseAll.Size = new System.Drawing.Size(81, 20);
            this.tsmCollapseAll.Text = "Collapse All";
            this.tsmCollapseAll.Click += new System.EventHandler(this.tsmCollapseAll_Click);
            // 
            // gbEffects
            // 
            this.gbEffects.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gbEffects.Controls.Add(this.lstEffects);
            this.gbEffects.Controls.Add(this.btnRemoveEffect);
            this.gbEffects.Controls.Add(this.btnAddEffects);
            this.gbEffects.Controls.Add(this.cboEffectType);
            this.gbEffects.Controls.Add(this.pgEffect);
            this.gbEffects.Enabled = false;
            this.gbEffects.Location = new System.Drawing.Point(425, 27);
            this.gbEffects.Name = "gbEffects";
            this.gbEffects.Size = new System.Drawing.Size(183, 340);
            this.gbEffects.TabIndex = 15;
            this.gbEffects.TabStop = false;
            this.gbEffects.Text = "Effects";
            // 
            // lstEffects
            // 
            this.lstEffects.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lstEffects.FormattingEnabled = true;
            this.lstEffects.Location = new System.Drawing.Point(6, 19);
            this.lstEffects.Name = "lstEffects";
            this.lstEffects.Size = new System.Drawing.Size(169, 95);
            this.lstEffects.TabIndex = 11;
            this.lstEffects.SelectedIndexChanged += new System.EventHandler(this.lstEffects_SelectedIndexChanged);
            // 
            // btnRemoveEffect
            // 
            this.btnRemoveEffect.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRemoveEffect.Location = new System.Drawing.Point(100, 122);
            this.btnRemoveEffect.Name = "btnRemoveEffect";
            this.btnRemoveEffect.Size = new System.Drawing.Size(75, 23);
            this.btnRemoveEffect.TabIndex = 10;
            this.btnRemoveEffect.Text = "Remove";
            this.btnRemoveEffect.UseVisualStyleBackColor = true;
            this.btnRemoveEffect.Click += new System.EventHandler(this.btnRemoveEffect_Click);
            // 
            // btnAddEffects
            // 
            this.btnAddEffects.Location = new System.Drawing.Point(6, 122);
            this.btnAddEffects.Name = "btnAddEffects";
            this.btnAddEffects.Size = new System.Drawing.Size(75, 23);
            this.btnAddEffects.TabIndex = 9;
            this.btnAddEffects.Text = "Add";
            this.btnAddEffects.UseVisualStyleBackColor = true;
            this.btnAddEffects.Click += new System.EventHandler(this.btnAddEffects_Click);
            // 
            // cboEffectType
            // 
            this.cboEffectType.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.cboEffectType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboEffectType.FormattingEnabled = true;
            this.cboEffectType.Location = new System.Drawing.Point(6, 151);
            this.cboEffectType.Name = "cboEffectType";
            this.cboEffectType.Size = new System.Drawing.Size(169, 21);
            this.cboEffectType.TabIndex = 3;
            this.cboEffectType.SelectedIndexChanged += new System.EventHandler(this.cboEffectType_SelectedIndexChanged);
            // 
            // pgEffect
            // 
            this.pgEffect.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pgEffect.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgEffect.Location = new System.Drawing.Point(6, 178);
            this.pgEffect.Name = "pgEffect";
            this.pgEffect.Size = new System.Drawing.Size(169, 156);
            this.pgEffect.TabIndex = 2;
            this.pgEffect.ToolbarVisible = false;
            // 
            // gbRequirements
            // 
            this.gbRequirements.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.gbRequirements.Controls.Add(this.lstRequirements);
            this.gbRequirements.Controls.Add(this.btnRemoveRequirement);
            this.gbRequirements.Controls.Add(this.btnAddRequirement);
            this.gbRequirements.Controls.Add(this.cboRequirementType);
            this.gbRequirements.Controls.Add(this.pgRequirement);
            this.gbRequirements.Enabled = false;
            this.gbRequirements.Location = new System.Drawing.Point(236, 27);
            this.gbRequirements.Name = "gbRequirements";
            this.gbRequirements.Size = new System.Drawing.Size(183, 340);
            this.gbRequirements.TabIndex = 13;
            this.gbRequirements.TabStop = false;
            this.gbRequirements.Text = "Skill Requirement";
            // 
            // lstRequirements
            // 
            this.lstRequirements.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lstRequirements.FormattingEnabled = true;
            this.lstRequirements.Location = new System.Drawing.Point(6, 19);
            this.lstRequirements.Name = "lstRequirements";
            this.lstRequirements.Size = new System.Drawing.Size(169, 95);
            this.lstRequirements.TabIndex = 14;
            this.lstRequirements.SelectedIndexChanged += new System.EventHandler(this.lstRequirements_SelectedIndexChanged);
            // 
            // btnRemoveRequirement
            // 
            this.btnRemoveRequirement.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRemoveRequirement.Location = new System.Drawing.Point(100, 122);
            this.btnRemoveRequirement.Name = "btnRemoveRequirement";
            this.btnRemoveRequirement.Size = new System.Drawing.Size(75, 23);
            this.btnRemoveRequirement.TabIndex = 13;
            this.btnRemoveRequirement.Text = "Remove";
            this.btnRemoveRequirement.UseVisualStyleBackColor = true;
            this.btnRemoveRequirement.Click += new System.EventHandler(this.btnRemoveRequirement_Click);
            // 
            // btnAddRequirement
            // 
            this.btnAddRequirement.Location = new System.Drawing.Point(6, 122);
            this.btnAddRequirement.Name = "btnAddRequirement";
            this.btnAddRequirement.Size = new System.Drawing.Size(75, 23);
            this.btnAddRequirement.TabIndex = 12;
            this.btnAddRequirement.Text = "Add";
            this.btnAddRequirement.UseVisualStyleBackColor = true;
            this.btnAddRequirement.Click += new System.EventHandler(this.btnAddRequirement_Click);
            // 
            // cboRequirementType
            // 
            this.cboRequirementType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRequirementType.FormattingEnabled = true;
            this.cboRequirementType.Location = new System.Drawing.Point(6, 151);
            this.cboRequirementType.Name = "cboRequirementType";
            this.cboRequirementType.Size = new System.Drawing.Size(169, 21);
            this.cboRequirementType.TabIndex = 3;
            this.cboRequirementType.SelectedIndexChanged += new System.EventHandler(this.cboRequirementType_SelectedIndexChanged);
            // 
            // pgRequirement
            // 
            this.pgRequirement.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pgRequirement.LineColor = System.Drawing.SystemColors.ControlDark;
            this.pgRequirement.Location = new System.Drawing.Point(6, 178);
            this.pgRequirement.Name = "pgRequirement";
            this.pgRequirement.Size = new System.Drawing.Size(169, 156);
            this.pgRequirement.TabIndex = 2;
            this.pgRequirement.ToolbarVisible = false;
            // 
            // SkillChainEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(617, 374);
            this.Controls.Add(this.gbEffects);
            this.Controls.Add(this.gbRequirements);
            this.Controls.Add(this.gbSkillChain);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "SkillChainEditor";
            this.Text = "Skill Chain Editor";
            ((System.ComponentModel.ISupportInitialize)(this.txtActivationChance)).EndInit();
            this.gbSkillChain.ResumeLayout(false);
            this.gbSkillChain.PerformLayout();
            this.cmsSkillChain.ResumeLayout(false);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbEffects.ResumeLayout(false);
            this.gbRequirements.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.GroupBox gbSkillChain;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        protected System.Windows.Forms.TreeView tvSkills;
        private System.Windows.Forms.GroupBox gbEffects;
        private System.Windows.Forms.ListBox lstEffects;
        private System.Windows.Forms.Button btnRemoveEffect;
        private System.Windows.Forms.Button btnAddEffects;
        protected System.Windows.Forms.ComboBox cboEffectType;
        private System.Windows.Forms.PropertyGrid pgEffect;
        private System.Windows.Forms.GroupBox gbRequirements;
        protected System.Windows.Forms.ComboBox cboRequirementType;
        private System.Windows.Forms.PropertyGrid pgRequirement;
        private System.Windows.Forms.ContextMenuStrip cmsSkillChain;
        private System.Windows.Forms.ToolStripMenuItem tsmNewEffect;
        private System.Windows.Forms.ToolStripMenuItem tsmNewRequirement;
        private System.Windows.Forms.ToolStripMenuItem tsmExpendAll;
        private System.Windows.Forms.ToolStripMenuItem tsmCollapseAll;
        private System.Windows.Forms.ListBox lstRequirements;
        private System.Windows.Forms.Button btnRemoveRequirement;
        private System.Windows.Forms.Button btnAddRequirement;
        private System.Windows.Forms.Label lblDescription;
        private System.Windows.Forms.TextBox txtDescription;
        private System.Windows.Forms.Label lblActivationChance;
        private System.Windows.Forms.NumericUpDown txtActivationChance;
        private System.Windows.Forms.Label lblTargetType;
        protected System.Windows.Forms.ComboBox cboTargetType;
        private System.Windows.Forms.PropertyGrid pgTarget;
    }
}