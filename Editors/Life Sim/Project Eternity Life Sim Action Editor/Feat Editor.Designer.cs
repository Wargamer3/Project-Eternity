namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class FeatEditor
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
            this.lblLevel = new System.Windows.Forms.Label();
            this.txtLevel = new System.Windows.Forms.NumericUpDown();
            this.lblSkillChain = new System.Windows.Forms.Label();
            this.txtSkillChain = new System.Windows.Forms.TextBox();
            this.btnSetSkillChain = new System.Windows.Forms.Button();
            this.gbTraits = new System.Windows.Forms.GroupBox();
            this.lsTraits = new System.Windows.Forms.ListBox();
            this.btnAddTrait = new System.Windows.Forms.Button();
            this.btnRemoveTrait = new System.Windows.Forms.Button();
            this.gbPrerequisites = new System.Windows.Forms.GroupBox();
            this.cbPrerequisiteType = new System.Windows.Forms.ComboBox();
            this.pgPrerequisite = new System.Windows.Forms.PropertyGrid();
            this.btnDeletePrerequisite = new System.Windows.Forms.Button();
            this.lsPrerequisites = new System.Windows.Forms.ListBox();
            this.lblPrerequisiteType = new System.Windows.Forms.Label();
            this.btnAddPrerequisite = new System.Windows.Forms.Button();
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
            this.gbSubjects = new System.Windows.Forms.GroupBox();
            this.ckRepeatable = new System.Windows.Forms.CheckBox();
            this.ckSubjectMustBeTrained = new System.Windows.Forms.CheckBox();
            this.lblSubjectCategories = new System.Windows.Forms.Label();
            this.clbSubjectCategories = new System.Windows.Forms.CheckedListBox();
            this.lblSubjects = new System.Windows.Forms.Label();
            this.txtSubjects = new System.Windows.Forms.TextBox();
            this.gbSkills = new System.Windows.Forms.GroupBox();
            this.lblSkillCategories = new System.Windows.Forms.Label();
            this.clbSkillCategories = new System.Windows.Forms.CheckedListBox();
            this.lblSkills = new System.Windows.Forms.Label();
            this.txtSkills = new System.Windows.Forms.TextBox();
            this.menuStrip1.SuspendLayout();
            this.gbItemInformation.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtLevel)).BeginInit();
            this.gbTraits.SuspendLayout();
            this.gbPrerequisites.SuspendLayout();
            this.gbUnlockables.SuspendLayout();
            this.gbUnlockableRequirements.SuspendLayout();
            this.gbSubjects.SuspendLayout();
            this.gbSkills.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(804, 24);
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
            this.gbItemInformation.Controls.Add(this.lblLevel);
            this.gbItemInformation.Controls.Add(this.txtLevel);
            this.gbItemInformation.Controls.Add(this.lblSkillChain);
            this.gbItemInformation.Controls.Add(this.txtSkillChain);
            this.gbItemInformation.Controls.Add(this.btnSetSkillChain);
            this.gbItemInformation.Location = new System.Drawing.Point(12, 27);
            this.gbItemInformation.Name = "gbItemInformation";
            this.gbItemInformation.Size = new System.Drawing.Size(395, 205);
            this.gbItemInformation.TabIndex = 67;
            this.gbItemInformation.TabStop = false;
            this.gbItemInformation.Text = "Basic Information";
            //
            // txtDescription
            //
            this.txtDescription.Location = new System.Drawing.Point(9, 58);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.Size = new System.Drawing.Size(380, 82);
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
            // lblLevel
            //
            this.lblLevel.AutoSize = true;
            this.lblLevel.Location = new System.Drawing.Point(6, 150);
            this.lblLevel.Name = "lblLevel";
            this.lblLevel.Size = new System.Drawing.Size(36, 13);
            this.lblLevel.TabIndex = 77;
            this.lblLevel.Text = "Level:";
            //
            // txtLevel
            //
            this.txtLevel.Location = new System.Drawing.Point(72, 148);
            this.txtLevel.Maximum = new decimal(new int[] {
            255,
            0,
            0,
            0});
            this.txtLevel.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.txtLevel.Name = "txtLevel";
            this.txtLevel.Size = new System.Drawing.Size(60, 20);
            this.txtLevel.TabIndex = 78;
            //
            // lblSkillChain
            //
            this.lblSkillChain.AutoSize = true;
            this.lblSkillChain.Location = new System.Drawing.Point(6, 178);
            this.lblSkillChain.Name = "lblSkillChain";
            this.lblSkillChain.Size = new System.Drawing.Size(60, 13);
            this.lblSkillChain.TabIndex = 74;
            this.lblSkillChain.Text = "Skill chain:";
            //
            // txtSkillChain
            //
            this.txtSkillChain.Location = new System.Drawing.Point(72, 175);
            this.txtSkillChain.Name = "txtSkillChain";
            this.txtSkillChain.ReadOnly = true;
            this.txtSkillChain.Size = new System.Drawing.Size(255, 20);
            this.txtSkillChain.TabIndex = 75;
            //
            // btnSetSkillChain
            //
            this.btnSetSkillChain.Location = new System.Drawing.Point(333, 173);
            this.btnSetSkillChain.Name = "btnSetSkillChain";
            this.btnSetSkillChain.Size = new System.Drawing.Size(56, 23);
            this.btnSetSkillChain.TabIndex = 76;
            this.btnSetSkillChain.Text = "Set";
            this.btnSetSkillChain.UseVisualStyleBackColor = true;
            this.btnSetSkillChain.Click += new System.EventHandler(this.btnSetSkillChain_Click);
            //
            // gbTraits
            //
            this.gbTraits.Controls.Add(this.lsTraits);
            this.gbTraits.Controls.Add(this.btnAddTrait);
            this.gbTraits.Controls.Add(this.btnRemoveTrait);
            this.gbTraits.Location = new System.Drawing.Point(413, 27);
            this.gbTraits.Name = "gbTraits";
            this.gbTraits.Size = new System.Drawing.Size(379, 205);
            this.gbTraits.TabIndex = 70;
            this.gbTraits.TabStop = false;
            this.gbTraits.Text = "Traits";
            //
            // lsTraits
            //
            this.lsTraits.FormattingEnabled = true;
            this.lsTraits.Location = new System.Drawing.Point(9, 19);
            this.lsTraits.Name = "lsTraits";
            this.lsTraits.Size = new System.Drawing.Size(270, 173);
            this.lsTraits.TabIndex = 65;
            //
            // btnAddTrait
            //
            this.btnAddTrait.Location = new System.Drawing.Point(285, 19);
            this.btnAddTrait.Name = "btnAddTrait";
            this.btnAddTrait.Size = new System.Drawing.Size(87, 23);
            this.btnAddTrait.TabIndex = 66;
            this.btnAddTrait.Text = "Add";
            this.btnAddTrait.UseVisualStyleBackColor = true;
            this.btnAddTrait.Click += new System.EventHandler(this.btnAddTrait_Click);
            //
            // btnRemoveTrait
            //
            this.btnRemoveTrait.Location = new System.Drawing.Point(285, 48);
            this.btnRemoveTrait.Name = "btnRemoveTrait";
            this.btnRemoveTrait.Size = new System.Drawing.Size(87, 23);
            this.btnRemoveTrait.TabIndex = 67;
            this.btnRemoveTrait.Text = "Remove";
            this.btnRemoveTrait.UseVisualStyleBackColor = true;
            this.btnRemoveTrait.Click += new System.EventHandler(this.btnRemoveTrait_Click);
            //
            // gbPrerequisites
            //
            this.gbPrerequisites.Controls.Add(this.cbPrerequisiteType);
            this.gbPrerequisites.Controls.Add(this.pgPrerequisite);
            this.gbPrerequisites.Controls.Add(this.btnDeletePrerequisite);
            this.gbPrerequisites.Controls.Add(this.lsPrerequisites);
            this.gbPrerequisites.Controls.Add(this.lblPrerequisiteType);
            this.gbPrerequisites.Controls.Add(this.btnAddPrerequisite);
            this.gbPrerequisites.Location = new System.Drawing.Point(12, 238);
            this.gbPrerequisites.Name = "gbPrerequisites";
            this.gbPrerequisites.Size = new System.Drawing.Size(256, 400);
            this.gbPrerequisites.TabIndex = 71;
            this.gbPrerequisites.TabStop = false;
            this.gbPrerequisites.Text = "Prerequisites";
            //
            // cbPrerequisiteType
            //
            this.cbPrerequisiteType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbPrerequisiteType.FormattingEnabled = true;
            this.cbPrerequisiteType.Location = new System.Drawing.Point(6, 120);
            this.cbPrerequisiteType.Name = "cbPrerequisiteType";
            this.cbPrerequisiteType.Size = new System.Drawing.Size(244, 21);
            this.cbPrerequisiteType.TabIndex = 73;
            this.cbPrerequisiteType.SelectedIndexChanged += new System.EventHandler(this.cbPrerequisiteType_SelectedIndexChanged);
            //
            // pgPrerequisite
            //
            this.pgPrerequisite.Location = new System.Drawing.Point(6, 147);
            this.pgPrerequisite.Name = "pgPrerequisite";
            this.pgPrerequisite.Size = new System.Drawing.Size(244, 248);
            this.pgPrerequisite.TabIndex = 69;
            //
            // btnDeletePrerequisite
            //
            this.btnDeletePrerequisite.Location = new System.Drawing.Point(163, 48);
            this.btnDeletePrerequisite.Name = "btnDeletePrerequisite";
            this.btnDeletePrerequisite.Size = new System.Drawing.Size(87, 23);
            this.btnDeletePrerequisite.TabIndex = 68;
            this.btnDeletePrerequisite.Text = "Delete";
            this.btnDeletePrerequisite.UseVisualStyleBackColor = true;
            this.btnDeletePrerequisite.Click += new System.EventHandler(this.btnDeletePrerequisite_Click);
            //
            // lsPrerequisites
            //
            this.lsPrerequisites.FormattingEnabled = true;
            this.lsPrerequisites.Location = new System.Drawing.Point(9, 19);
            this.lsPrerequisites.Name = "lsPrerequisites";
            this.lsPrerequisites.Size = new System.Drawing.Size(148, 82);
            this.lsPrerequisites.TabIndex = 65;
            this.lsPrerequisites.SelectedIndexChanged += new System.EventHandler(this.lsPrerequisites_SelectedIndexChanged);
            //
            // lblPrerequisiteType
            //
            this.lblPrerequisiteType.AutoSize = true;
            this.lblPrerequisiteType.Location = new System.Drawing.Point(6, 104);
            this.lblPrerequisiteType.Name = "lblPrerequisiteType";
            this.lblPrerequisiteType.Size = new System.Drawing.Size(91, 13);
            this.lblPrerequisiteType.TabIndex = 28;
            this.lblPrerequisiteType.Text = "Prerequisite Type";
            //
            // btnAddPrerequisite
            //
            this.btnAddPrerequisite.Location = new System.Drawing.Point(163, 19);
            this.btnAddPrerequisite.Name = "btnAddPrerequisite";
            this.btnAddPrerequisite.Size = new System.Drawing.Size(87, 23);
            this.btnAddPrerequisite.TabIndex = 25;
            this.btnAddPrerequisite.Text = "Add";
            this.btnAddPrerequisite.UseVisualStyleBackColor = true;
            this.btnAddPrerequisite.Click += new System.EventHandler(this.btnAddPrerequisite_Click);
            //
            // gbUnlockables
            //
            this.gbUnlockables.Controls.Add(this.cbUnlockableType);
            this.gbUnlockables.Controls.Add(this.lblUnlockableType);
            this.gbUnlockables.Controls.Add(this.pgUnlockable);
            this.gbUnlockables.Controls.Add(this.btnDeleteUnlockable);
            this.gbUnlockables.Controls.Add(this.lsUnlockables);
            this.gbUnlockables.Controls.Add(this.btnAddUnlockable);
            this.gbUnlockables.Location = new System.Drawing.Point(274, 238);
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
            this.gbUnlockableRequirements.Location = new System.Drawing.Point(536, 238);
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
            // gbSubjects
            //
            this.gbSubjects.Controls.Add(this.ckRepeatable);
            this.gbSubjects.Controls.Add(this.ckSubjectMustBeTrained);
            this.gbSubjects.Controls.Add(this.lblSubjectCategories);
            this.gbSubjects.Controls.Add(this.clbSubjectCategories);
            this.gbSubjects.Controls.Add(this.lblSubjects);
            this.gbSubjects.Controls.Add(this.txtSubjects);
            this.gbSubjects.Location = new System.Drawing.Point(12, 644);
            this.gbSubjects.Name = "gbSubjects";
            this.gbSubjects.Size = new System.Drawing.Size(780, 120);
            this.gbSubjects.TabIndex = 40;
            this.gbSubjects.TabStop = false;
            this.gbSubjects.Text = "Subjects (the Lore of Additional Lore, the skill of Assurance)";
            //
            // ckRepeatable
            //
            this.ckRepeatable.AutoSize = true;
            this.ckRepeatable.Location = new System.Drawing.Point(9, 19);
            this.ckRepeatable.Name = "ckRepeatable";
            this.ckRepeatable.Size = new System.Drawing.Size(201, 17);
            this.ckRepeatable.TabIndex = 41;
            this.ckRepeatable.Text = "Repeatable, once for each subject";
            this.ckRepeatable.UseVisualStyleBackColor = true;
            //
            // ckSubjectMustBeTrained
            //
            this.ckSubjectMustBeTrained.AutoSize = true;
            this.ckSubjectMustBeTrained.Location = new System.Drawing.Point(9, 42);
            this.ckSubjectMustBeTrained.Name = "ckSubjectMustBeTrained";
            this.ckSubjectMustBeTrained.Size = new System.Drawing.Size(196, 17);
            this.ckSubjectMustBeTrained.TabIndex = 46;
            this.ckSubjectMustBeTrained.Text = "Only subjects the character is trained in";
            this.ckSubjectMustBeTrained.UseVisualStyleBackColor = true;
            //
            // lblSubjectCategories
            //
            this.lblSubjectCategories.AutoSize = true;
            this.lblSubjectCategories.Location = new System.Drawing.Point(230, 20);
            this.lblSubjectCategories.Name = "lblSubjectCategories";
            this.lblSubjectCategories.Size = new System.Drawing.Size(136, 13);
            this.lblSubjectCategories.TabIndex = 42;
            this.lblSubjectCategories.Text = "Proficiency categories:";
            //
            // clbSubjectCategories
            //
            this.clbSubjectCategories.CheckOnClick = true;
            this.clbSubjectCategories.Location = new System.Drawing.Point(233, 36);
            this.clbSubjectCategories.Name = "clbSubjectCategories";
            this.clbSubjectCategories.Size = new System.Drawing.Size(160, 79);
            this.clbSubjectCategories.TabIndex = 43;
            //
            // lblSubjects
            //
            this.lblSubjects.AutoSize = true;
            this.lblSubjects.Location = new System.Drawing.Point(410, 20);
            this.lblSubjects.Name = "lblSubjects";
            this.lblSubjects.Size = new System.Drawing.Size(150, 13);
            this.lblSubjects.TabIndex = 44;
            this.lblSubjects.Text = "Other subjects, one per line:";
            //
            // txtSubjects
            //
            this.txtSubjects.Location = new System.Drawing.Point(413, 36);
            this.txtSubjects.Multiline = true;
            this.txtSubjects.Name = "txtSubjects";
            this.txtSubjects.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtSubjects.Size = new System.Drawing.Size(361, 79);
            this.txtSubjects.TabIndex = 45;
            //
            // gbSkills
            //
            this.gbSkills.Controls.Add(this.lblSkillCategories);
            this.gbSkills.Controls.Add(this.clbSkillCategories);
            this.gbSkills.Controls.Add(this.lblSkills);
            this.gbSkills.Controls.Add(this.txtSkills);
            this.gbSkills.Location = new System.Drawing.Point(12, 770);
            this.gbSkills.Name = "gbSkills";
            this.gbSkills.Size = new System.Drawing.Size(780, 120);
            this.gbSkills.TabIndex = 47;
            this.gbSkills.TabStop = false;
            this.gbSkills.Text = "Skills the feat is for (read by slots limited to skill attributes, such as Skillful Lessons)";
            //
            // lblSkillCategories
            //
            this.lblSkillCategories.AutoSize = true;
            this.lblSkillCategories.Location = new System.Drawing.Point(230, 20);
            this.lblSkillCategories.Name = "lblSkillCategories";
            this.lblSkillCategories.Size = new System.Drawing.Size(136, 13);
            this.lblSkillCategories.TabIndex = 48;
            this.lblSkillCategories.Text = "Proficiency categories:";
            //
            // clbSkillCategories
            //
            this.clbSkillCategories.CheckOnClick = true;
            this.clbSkillCategories.Location = new System.Drawing.Point(233, 36);
            this.clbSkillCategories.Name = "clbSkillCategories";
            this.clbSkillCategories.Size = new System.Drawing.Size(160, 79);
            this.clbSkillCategories.TabIndex = 49;
            //
            // lblSkills
            //
            this.lblSkills.AutoSize = true;
            this.lblSkills.Location = new System.Drawing.Point(410, 20);
            this.lblSkills.Name = "lblSkills";
            this.lblSkills.Size = new System.Drawing.Size(150, 13);
            this.lblSkills.TabIndex = 50;
            this.lblSkills.Text = "Proficiencies, one per line:";
            //
            // txtSkills
            //
            this.txtSkills.Location = new System.Drawing.Point(413, 36);
            this.txtSkills.Multiline = true;
            this.txtSkills.Name = "txtSkills";
            this.txtSkills.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtSkills.Size = new System.Drawing.Size(361, 79);
            this.txtSkills.TabIndex = 51;
            //
            // FeatEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(804, 896);
            this.Controls.Add(this.menuStrip1);
            this.Controls.Add(this.gbItemInformation);
            this.Controls.Add(this.gbTraits);
            this.Controls.Add(this.gbPrerequisites);
            this.Controls.Add(this.gbUnlockables);
            this.Controls.Add(this.gbUnlockableRequirements);
            this.Controls.Add(this.gbSubjects);
            this.Controls.Add(this.gbSkills);
            this.Name = "FeatEditor";
            this.Text = "Feat Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbItemInformation.ResumeLayout(false);
            this.gbItemInformation.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtLevel)).EndInit();
            this.gbTraits.ResumeLayout(false);
            this.gbPrerequisites.ResumeLayout(false);
            this.gbPrerequisites.PerformLayout();
            this.gbUnlockables.ResumeLayout(false);
            this.gbUnlockables.PerformLayout();
            this.gbUnlockableRequirements.ResumeLayout(false);
            this.gbUnlockableRequirements.PerformLayout();
            this.gbSubjects.ResumeLayout(false);
            this.gbSubjects.PerformLayout();
            this.gbSkills.ResumeLayout(false);
            this.gbSkills.PerformLayout();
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
        private System.Windows.Forms.Label lblLevel;
        private System.Windows.Forms.NumericUpDown txtLevel;
        private System.Windows.Forms.Label lblSkillChain;
        private System.Windows.Forms.TextBox txtSkillChain;
        private System.Windows.Forms.Button btnSetSkillChain;
        private System.Windows.Forms.GroupBox gbTraits;
        private System.Windows.Forms.ListBox lsTraits;
        private System.Windows.Forms.Button btnAddTrait;
        private System.Windows.Forms.Button btnRemoveTrait;
        private System.Windows.Forms.GroupBox gbPrerequisites;
        private System.Windows.Forms.ComboBox cbPrerequisiteType;
        private System.Windows.Forms.PropertyGrid pgPrerequisite;
        private System.Windows.Forms.Button btnDeletePrerequisite;
        private System.Windows.Forms.ListBox lsPrerequisites;
        private System.Windows.Forms.Label lblPrerequisiteType;
        private System.Windows.Forms.Button btnAddPrerequisite;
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
        private System.Windows.Forms.GroupBox gbSubjects;
        private System.Windows.Forms.CheckBox ckRepeatable;
        private System.Windows.Forms.CheckBox ckSubjectMustBeTrained;
        private System.Windows.Forms.Label lblSubjectCategories;
        private System.Windows.Forms.CheckedListBox clbSubjectCategories;
        private System.Windows.Forms.Label lblSubjects;
        private System.Windows.Forms.TextBox txtSubjects;
        private System.Windows.Forms.GroupBox gbSkills;
        private System.Windows.Forms.Label lblSkillCategories;
        private System.Windows.Forms.CheckedListBox clbSkillCategories;
        private System.Windows.Forms.Label lblSkills;
        private System.Windows.Forms.TextBox txtSkills;
    }
}
