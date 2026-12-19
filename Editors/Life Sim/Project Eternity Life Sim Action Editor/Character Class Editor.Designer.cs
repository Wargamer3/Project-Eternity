namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class CharacterClassEditor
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
            this.lblKeyAttributes = new System.Windows.Forms.Label();
            this.lsKeyAttributes = new System.Windows.Forms.CheckedListBox();
            this.txtDescription = new System.Windows.Forms.TextBox();
            this.lblDescription = new System.Windows.Forms.Label();
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.gbTraits = new System.Windows.Forms.GroupBox();
            this.btnRemoveTrait = new System.Windows.Forms.Button();
            this.btnAddTrait = new System.Windows.Forms.Button();
            this.lsTraits = new System.Windows.Forms.ListBox();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.btnRemoveLanguage = new System.Windows.Forms.Button();
            this.btnAddLanguage = new System.Windows.Forms.Button();
            this.lsLanguages = new System.Windows.Forms.ListBox();
            this.gbUnlockables = new System.Windows.Forms.GroupBox();
            this.cbUnlockableType = new System.Windows.Forms.ComboBox();
            this.lblUnlockableType = new System.Windows.Forms.Label();
            this.pgUnlockable = new System.Windows.Forms.PropertyGrid();
            this.btnDeleteUnlockable = new System.Windows.Forms.Button();
            this.lsUnlockables = new System.Windows.Forms.ListBox();
            this.btnAddUnlockable = new System.Windows.Forms.Button();
            this.gbUnlockableRequirements = new System.Windows.Forms.GroupBox();
            this.cbRequirementType = new System.Windows.Forms.ComboBox();
            this.pgRequirement = new System.Windows.Forms.PropertyGrid();
            this.btnDeleteUnlockRequirement = new System.Windows.Forms.Button();
            this.lsUnlockRequirements = new System.Windows.Forms.ListBox();
            this.lblRequirementType = new System.Windows.Forms.Label();
            this.btnAddUnlockRequirement = new System.Windows.Forms.Button();
            this.gbProficiensies = new System.Windows.Forms.GroupBox();
            this.btnDeleteProficiency = new System.Windows.Forms.Button();
            this.lsProficiencies = new System.Windows.Forms.ListBox();
            this.btnAddProficiency = new System.Windows.Forms.Button();
            this.cbProficiencyRank = new System.Windows.Forms.ComboBox();
            this.lblProficiencyRank = new System.Windows.Forms.Label();
            this.lblBaseHP = new System.Windows.Forms.Label();
            this.txtBaseHP = new System.Windows.Forms.NumericUpDown();
            this.menuStrip1.SuspendLayout();
            this.gbItemInformation.SuspendLayout();
            this.gbTraits.SuspendLayout();
            this.groupBox3.SuspendLayout();
            this.gbUnlockables.SuspendLayout();
            this.gbUnlockableRequirements.SuspendLayout();
            this.gbProficiensies.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtBaseHP)).BeginInit();
            this.SuspendLayout();
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(1166, 24);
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
            this.gbItemInformation.Controls.Add(this.lblKeyAttributes);
            this.gbItemInformation.Controls.Add(this.lsKeyAttributes);
            this.gbItemInformation.Controls.Add(this.txtBaseHP);
            this.gbItemInformation.Controls.Add(this.lblBaseHP);
            this.gbItemInformation.Controls.Add(this.txtDescription);
            this.gbItemInformation.Controls.Add(this.lblDescription);
            this.gbItemInformation.Controls.Add(this.lblName);
            this.gbItemInformation.Controls.Add(this.txtName);
            this.gbItemInformation.Location = new System.Drawing.Point(12, 27);
            this.gbItemInformation.Name = "gbItemInformation";
            this.gbItemInformation.Size = new System.Drawing.Size(395, 226);
            this.gbItemInformation.TabIndex = 67;
            this.gbItemInformation.TabStop = false;
            this.gbItemInformation.Text = "Basic Information";
            // 
            // lblKeyAttributes
            //
            this.lblKeyAttributes.AutoSize = true;
            this.lblKeyAttributes.Location = new System.Drawing.Point(128, 47);
            this.lblKeyAttributes.Name = "lblKeyAttributes";
            this.lblKeyAttributes.Size = new System.Drawing.Size(74, 13);
            this.lblKeyAttributes.TabIndex = 69;
            this.lblKeyAttributes.Text = "Key attributes:";
            //
            // lsKeyAttributes
            //
            this.lsKeyAttributes.CheckOnClick = true;
            this.lsKeyAttributes.ColumnWidth = 56;
            this.lsKeyAttributes.FormattingEnabled = true;
            this.lsKeyAttributes.IntegralHeight = false;
            this.lsKeyAttributes.Location = new System.Drawing.Point(208, 41);
            this.lsKeyAttributes.MultiColumn = true;
            this.lsKeyAttributes.Name = "lsKeyAttributes";
            this.lsKeyAttributes.Size = new System.Drawing.Size(181, 36);
            this.lsKeyAttributes.TabIndex = 70;
            //
            // txtDescription
            // 
            this.txtDescription.Location = new System.Drawing.Point(6, 95);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.Size = new System.Drawing.Size(383, 125);
            this.txtDescription.TabIndex = 73;
            // 
            // lblDescription
            // 
            this.lblDescription.AutoSize = true;
            this.lblDescription.Location = new System.Drawing.Point(6, 79);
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
            // gbTraits
            // 
            this.gbTraits.Controls.Add(this.btnRemoveTrait);
            this.gbTraits.Controls.Add(this.btnAddTrait);
            this.gbTraits.Controls.Add(this.lsTraits);
            this.gbTraits.Location = new System.Drawing.Point(12, 256);
            this.gbTraits.Name = "gbTraits";
            this.gbTraits.Size = new System.Drawing.Size(395, 85);
            this.gbTraits.TabIndex = 75;
            this.gbTraits.TabStop = false;
            this.gbTraits.Text = "Traits";
            // 
            // btnRemoveTrait
            // 
            this.btnRemoveTrait.Location = new System.Drawing.Point(273, 48);
            this.btnRemoveTrait.Name = "btnRemoveTrait";
            this.btnRemoveTrait.Size = new System.Drawing.Size(116, 23);
            this.btnRemoveTrait.TabIndex = 75;
            this.btnRemoveTrait.Text = "Remove Trait";
            this.btnRemoveTrait.UseVisualStyleBackColor = true;
            this.btnRemoveTrait.Click += new System.EventHandler(this.btnRemoveTrait_Click);
            // 
            // btnAddTrait
            // 
            this.btnAddTrait.Location = new System.Drawing.Point(273, 19);
            this.btnAddTrait.Name = "btnAddTrait";
            this.btnAddTrait.Size = new System.Drawing.Size(116, 23);
            this.btnAddTrait.TabIndex = 74;
            this.btnAddTrait.Text = "Add Trait";
            this.btnAddTrait.UseVisualStyleBackColor = true;
            this.btnAddTrait.Click += new System.EventHandler(this.btnAddTrait_Click);
            // 
            // lsTraits
            // 
            this.lsTraits.FormattingEnabled = true;
            this.lsTraits.Location = new System.Drawing.Point(6, 19);
            this.lsTraits.Name = "lsTraits";
            this.lsTraits.Size = new System.Drawing.Size(261, 56);
            this.lsTraits.TabIndex = 73;
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.btnRemoveLanguage);
            this.groupBox3.Controls.Add(this.btnAddLanguage);
            this.groupBox3.Controls.Add(this.lsLanguages);
            this.groupBox3.Location = new System.Drawing.Point(12, 347);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Size = new System.Drawing.Size(395, 89);
            this.groupBox3.TabIndex = 76;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "Languages";
            // 
            // btnRemoveLanguage
            // 
            this.btnRemoveLanguage.Location = new System.Drawing.Point(273, 48);
            this.btnRemoveLanguage.Name = "btnRemoveLanguage";
            this.btnRemoveLanguage.Size = new System.Drawing.Size(116, 23);
            this.btnRemoveLanguage.TabIndex = 70;
            this.btnRemoveLanguage.Text = "Remove Language";
            this.btnRemoveLanguage.UseVisualStyleBackColor = true;
            this.btnRemoveLanguage.Click += new System.EventHandler(this.btnRemoveLanguage_Click);
            // 
            // btnAddLanguage
            // 
            this.btnAddLanguage.Location = new System.Drawing.Point(273, 19);
            this.btnAddLanguage.Name = "btnAddLanguage";
            this.btnAddLanguage.Size = new System.Drawing.Size(116, 23);
            this.btnAddLanguage.TabIndex = 69;
            this.btnAddLanguage.Text = "Add Language";
            this.btnAddLanguage.UseVisualStyleBackColor = true;
            this.btnAddLanguage.Click += new System.EventHandler(this.btnAddLanguage_Click);
            // 
            // lsLanguages
            // 
            this.lsLanguages.FormattingEnabled = true;
            this.lsLanguages.Location = new System.Drawing.Point(6, 19);
            this.lsLanguages.Name = "lsLanguages";
            this.lsLanguages.Size = new System.Drawing.Size(261, 56);
            this.lsLanguages.TabIndex = 66;
            // 
            // gbUnlockables
            // 
            this.gbUnlockables.Controls.Add(this.cbUnlockableType);
            this.gbUnlockables.Controls.Add(this.lblUnlockableType);
            this.gbUnlockables.Controls.Add(this.pgUnlockable);
            this.gbUnlockables.Controls.Add(this.btnDeleteUnlockable);
            this.gbUnlockables.Controls.Add(this.lsUnlockables);
            this.gbUnlockables.Controls.Add(this.btnAddUnlockable);
            this.gbUnlockables.Location = new System.Drawing.Point(632, 27);
            this.gbUnlockables.Name = "gbUnlockables";
            this.gbUnlockables.Size = new System.Drawing.Size(256, 400);
            this.gbUnlockables.TabIndex = 77;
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
            this.gbUnlockableRequirements.Location = new System.Drawing.Point(894, 27);
            this.gbUnlockableRequirements.Name = "gbUnlockableRequirements";
            this.gbUnlockableRequirements.Size = new System.Drawing.Size(256, 400);
            this.gbUnlockableRequirements.TabIndex = 78;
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
            // gbProficiensies
            // 
            this.gbProficiensies.Controls.Add(this.cbProficiencyRank);
            this.gbProficiensies.Controls.Add(this.lblProficiencyRank);
            this.gbProficiensies.Controls.Add(this.btnDeleteProficiency);
            this.gbProficiensies.Controls.Add(this.lsProficiencies);
            this.gbProficiensies.Controls.Add(this.btnAddProficiency);
            this.gbProficiensies.Location = new System.Drawing.Point(413, 27);
            this.gbProficiensies.Name = "gbProficiensies";
            this.gbProficiensies.Size = new System.Drawing.Size(213, 226);
            this.gbProficiensies.TabIndex = 79;
            this.gbProficiensies.TabStop = false;
            this.gbProficiensies.Text = "Proficiensies";
            // 
            // btnDeleteProficiency
            // 
            this.btnDeleteProficiency.Location = new System.Drawing.Point(120, 159);
            this.btnDeleteProficiency.Name = "btnDeleteProficiency";
            this.btnDeleteProficiency.Size = new System.Drawing.Size(87, 23);
            this.btnDeleteProficiency.TabIndex = 68;
            this.btnDeleteProficiency.Text = "Delete";
            this.btnDeleteProficiency.UseVisualStyleBackColor = true;
            this.btnDeleteProficiency.Click += new System.EventHandler(this.btnDeleteProficiency_Click);
            // 
            // lsProficiencies
            // 
            this.lsProficiencies.FormattingEnabled = true;
            this.lsProficiencies.Location = new System.Drawing.Point(9, 19);
            this.lsProficiencies.Name = "lsProficiencies";
            this.lsProficiencies.Size = new System.Drawing.Size(198, 134);
            this.lsProficiencies.TabIndex = 65;
            this.lsProficiencies.SelectedIndexChanged += new System.EventHandler(this.lsProficiencies_SelectedIndexChanged);
            // 
            // btnAddProficiency
            // 
            this.btnAddProficiency.Location = new System.Drawing.Point(6, 159);
            this.btnAddProficiency.Name = "btnAddProficiency";
            this.btnAddProficiency.Size = new System.Drawing.Size(87, 23);
            this.btnAddProficiency.TabIndex = 25;
            this.btnAddProficiency.Text = "Add";
            this.btnAddProficiency.UseVisualStyleBackColor = true;
            this.btnAddProficiency.Click += new System.EventHandler(this.btnAddProficiency_Click);
            // 
            // cbProficiencyRank
            // 
            this.cbProficiencyRank.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbProficiencyRank.FormattingEnabled = true;
            this.cbProficiencyRank.Items.AddRange(new object[] {
            "None",
            "Trained",
            "Expert",
            "Master",
            "Legendary"});
            this.cbProficiencyRank.Location = new System.Drawing.Point(103, 188);
            this.cbProficiencyRank.Name = "cbProficiencyRank";
            this.cbProficiencyRank.Size = new System.Drawing.Size(104, 21);
            this.cbProficiencyRank.TabIndex = 72;
            this.cbProficiencyRank.SelectedIndexChanged += new System.EventHandler(this.cbProficiencyRank_SelectedIndexChanged);
            // 
            // lblProficiencyRank
            // 
            this.lblProficiencyRank.AutoSize = true;
            this.lblProficiencyRank.Location = new System.Drawing.Point(6, 191);
            this.lblProficiencyRank.Name = "lblProficiencyRank";
            this.lblProficiencyRank.Size = new System.Drawing.Size(91, 13);
            this.lblProficiencyRank.TabIndex = 71;
            this.lblProficiencyRank.Text = "Proficiency Rank:";
            // 
            // lblBaseHP
            // 
            this.lblBaseHP.AutoSize = true;
            this.lblBaseHP.Location = new System.Drawing.Point(6, 47);
            this.lblBaseHP.Name = "lblBaseHP";
            this.lblBaseHP.Size = new System.Drawing.Size(25, 13);
            this.lblBaseHP.TabIndex = 23;
            this.lblBaseHP.Text = "HP:";
            // 
            // txtBaseHP
            // 
            this.txtBaseHP.Location = new System.Drawing.Point(50, 45);
            this.txtBaseHP.Name = "txtBaseHP";
            this.txtBaseHP.Size = new System.Drawing.Size(70, 20);
            this.txtBaseHP.TabIndex = 68;
            this.txtBaseHP.Value = new decimal(new int[] {
            10,
            0,
            0,
            0});
            // 
            // ClassEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1166, 439);
            this.Controls.Add(this.gbProficiensies);
            this.Controls.Add(this.gbUnlockableRequirements);
            this.Controls.Add(this.gbUnlockables);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.gbTraits);
            this.Controls.Add(this.menuStrip1);
            this.Controls.Add(this.gbItemInformation);
            this.Name = "ClassEditor";
            this.Text = "Class Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbItemInformation.ResumeLayout(false);
            this.gbItemInformation.PerformLayout();
            this.gbTraits.ResumeLayout(false);
            this.groupBox3.ResumeLayout(false);
            this.gbUnlockables.ResumeLayout(false);
            this.gbUnlockables.PerformLayout();
            this.gbUnlockableRequirements.ResumeLayout(false);
            this.gbUnlockableRequirements.PerformLayout();
            this.gbProficiensies.ResumeLayout(false);
            this.gbProficiensies.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtBaseHP)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.GroupBox gbItemInformation;
        private System.Windows.Forms.Label lblKeyAttributes;
        private System.Windows.Forms.CheckedListBox lsKeyAttributes;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.TextBox txtDescription;
        private System.Windows.Forms.Label lblDescription;
        private System.Windows.Forms.GroupBox gbTraits;
        private System.Windows.Forms.Button btnRemoveTrait;
        private System.Windows.Forms.Button btnAddTrait;
        private System.Windows.Forms.ListBox lsTraits;
        private System.Windows.Forms.GroupBox groupBox3;
        private System.Windows.Forms.Button btnRemoveLanguage;
        private System.Windows.Forms.Button btnAddLanguage;
        private System.Windows.Forms.ListBox lsLanguages;
        private System.Windows.Forms.GroupBox gbUnlockables;
        private System.Windows.Forms.ComboBox cbUnlockableType;
        private System.Windows.Forms.Label lblUnlockableType;
        private System.Windows.Forms.PropertyGrid pgUnlockable;
        private System.Windows.Forms.Button btnDeleteUnlockable;
        private System.Windows.Forms.ListBox lsUnlockables;
        private System.Windows.Forms.Button btnAddUnlockable;
        private System.Windows.Forms.GroupBox gbUnlockableRequirements;
        private System.Windows.Forms.ComboBox cbRequirementType;
        private System.Windows.Forms.PropertyGrid pgRequirement;
        private System.Windows.Forms.Button btnDeleteUnlockRequirement;
        private System.Windows.Forms.ListBox lsUnlockRequirements;
        private System.Windows.Forms.Label lblRequirementType;
        private System.Windows.Forms.Button btnAddUnlockRequirement;
        private System.Windows.Forms.GroupBox gbProficiensies;
        private System.Windows.Forms.Button btnDeleteProficiency;
        private System.Windows.Forms.ListBox lsProficiencies;
        private System.Windows.Forms.Button btnAddProficiency;
        private System.Windows.Forms.ComboBox cbProficiencyRank;
        private System.Windows.Forms.Label lblProficiencyRank;
        private System.Windows.Forms.NumericUpDown txtBaseHP;
        private System.Windows.Forms.Label lblBaseHP;
    }
}
