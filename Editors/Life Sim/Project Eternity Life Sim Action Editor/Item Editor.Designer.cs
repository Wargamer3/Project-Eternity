namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class ItemEditor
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
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.btnRemoveTrait = new System.Windows.Forms.Button();
            this.btnAddTrait = new System.Windows.Forms.Button();
            this.lsTraits = new System.Windows.Forms.ListBox();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.txtBulk = new System.Windows.Forms.TextBox();
            this.lblBulk = new System.Windows.Forms.Label();
            this.lblHeldSpellRank = new System.Windows.Forms.Label();
            this.txtHeldSpellRank = new System.Windows.Forms.NumericUpDown();
            this.lblHeldSpellPath = new System.Windows.Forms.Label();
            this.gbStaffSpells = new System.Windows.Forms.GroupBox();
            this.txtStaffSpells = new System.Windows.Forms.TextBox();
            this.txtHeldSpellPath = new System.Windows.Forms.TextBox();
            this.lblUsesPerDay = new System.Windows.Forms.Label();
            this.txtUsesPerDay = new System.Windows.Forms.NumericUpDown();
            ((System.ComponentModel.ISupportInitialize)(this.txtUsesPerDay)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtHeldSpellRank)).BeginInit();
            this.gbCapabilities = new System.Windows.Forms.GroupBox();
            this.btnDeleteCapability = new System.Windows.Forms.Button();
            this.lsCapabilities = new System.Windows.Forms.ListBox();
            this.btnAddCapability = new System.Windows.Forms.Button();
            this.txtTags = new System.Windows.Forms.TextBox();
            this.lblTags = new System.Windows.Forms.Label();
            this.gbLight = new System.Windows.Forms.GroupBox();
            this.lblLightBright = new System.Windows.Forms.Label();
            this.txtLightBright = new System.Windows.Forms.NumericUpDown();
            this.lblLightDim = new System.Windows.Forms.Label();
            this.txtLightDim = new System.Windows.Forms.NumericUpDown();
            this.cbLightCone = new System.Windows.Forms.CheckBox();
            this.lblLightBurnHours = new System.Windows.Forms.Label();
            this.txtLightBurnHours = new System.Windows.Forms.NumericUpDown();
            this.lblLightFuel = new System.Windows.Forms.Label();
            this.txtLightFuel = new System.Windows.Forms.TextBox();
            this.cbLightConsumed = new System.Windows.Forms.CheckBox();
            this.lblLightRank = new System.Windows.Forms.Label();
            this.txtLightRank = new System.Windows.Forms.NumericUpDown();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightBright)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightDim)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightBurnHours)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightRank)).BeginInit();
            this.menuStrip1.SuspendLayout();
            this.gbItemInformation.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.groupBox1.SuspendLayout();
            this.gbCapabilities.SuspendLayout();
            this.gbLight.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(954, 24);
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
            // groupBox2
            //
            this.groupBox2.Controls.Add(this.btnRemoveTrait);
            this.groupBox2.Controls.Add(this.btnAddTrait);
            this.groupBox2.Controls.Add(this.lsTraits);
            this.groupBox2.Location = new System.Drawing.Point(12, 178);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(395, 85);
            this.groupBox2.TabIndex = 75;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Traits";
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
            // groupBox1
            //
            this.groupBox1.Controls.Add(this.txtTags);
            this.groupBox1.Controls.Add(this.lblTags);
            this.groupBox1.Controls.Add(this.txtBulk);
            this.groupBox1.Controls.Add(this.lblBulk);
            this.groupBox1.Controls.Add(this.lblHeldSpellRank);
            this.groupBox1.Controls.Add(this.txtHeldSpellRank);
            this.groupBox1.Controls.Add(this.lblHeldSpellPath);
            this.groupBox1.Controls.Add(this.txtHeldSpellPath);
            this.groupBox1.Controls.Add(this.lblUsesPerDay);
            this.groupBox1.Controls.Add(this.txtUsesPerDay);
            this.groupBox1.Location = new System.Drawing.Point(12, 269);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(395, 163);
            this.groupBox1.TabIndex = 79;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Base Stats";
            //
            // txtBulk
            //
            this.txtBulk.Location = new System.Drawing.Point(62, 19);
            this.txtBulk.Name = "txtBulk";
            this.txtBulk.Size = new System.Drawing.Size(105, 20);
            this.txtBulk.TabIndex = 74;
            //
            // lblBulk
            //
            this.lblBulk.AutoSize = true;
            this.lblBulk.Location = new System.Drawing.Point(9, 22);
            this.lblBulk.Name = "lblBulk";
            this.lblBulk.Size = new System.Drawing.Size(31, 13);
            this.lblBulk.TabIndex = 73;
            this.lblBulk.Text = "Bulk:";
            //
            // lblHeldSpellRank
            //
            this.lblHeldSpellRank.AutoSize = true;
            this.lblHeldSpellRank.Location = new System.Drawing.Point(180, 22);
            this.lblHeldSpellRank.Name = "lblHeldSpellRank";
            this.lblHeldSpellRank.Size = new System.Drawing.Size(81, 13);
            this.lblHeldSpellRank.TabIndex = 81;
            this.lblHeldSpellRank.Text = "Held spell rank:";
            //
            // txtHeldSpellRank
            //
            this.txtHeldSpellRank.Location = new System.Drawing.Point(270, 19);
            this.txtHeldSpellRank.Maximum = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.txtHeldSpellRank.Name = "txtHeldSpellRank";
            this.txtHeldSpellRank.Size = new System.Drawing.Size(60, 20);
            this.txtHeldSpellRank.TabIndex = 82;
            //
            // lblHeldSpellPath
            //
            this.lblHeldSpellPath.AutoSize = true;
            this.lblHeldSpellPath.Location = new System.Drawing.Point(6, 137);
            this.lblHeldSpellPath.Name = "lblHeldSpellPath";
            this.lblHeldSpellPath.Size = new System.Drawing.Size(58, 13);
            this.lblHeldSpellPath.TabIndex = 83;
            this.lblHeldSpellPath.Text = "Held spell:";
            //
            // txtHeldSpellPath
            //
            this.txtHeldSpellPath.Location = new System.Drawing.Point(70, 134);
            this.txtHeldSpellPath.Name = "txtHeldSpellPath";
            this.txtHeldSpellPath.Size = new System.Drawing.Size(200, 20);
            this.txtHeldSpellPath.TabIndex = 84;
            //
            // lblUsesPerDay
            //
            this.lblUsesPerDay.AutoSize = true;
            this.lblUsesPerDay.Location = new System.Drawing.Point(280, 137);
            this.lblUsesPerDay.Name = "lblUsesPerDay";
            this.lblUsesPerDay.Size = new System.Drawing.Size(54, 13);
            this.lblUsesPerDay.TabIndex = 85;
            this.lblUsesPerDay.Text = "Uses/day:";
            //
            // txtUsesPerDay
            //
            this.txtUsesPerDay.Location = new System.Drawing.Point(340, 134);
            this.txtUsesPerDay.Name = "txtUsesPerDay";
            this.txtUsesPerDay.Size = new System.Drawing.Size(48, 20);
            this.txtUsesPerDay.TabIndex = 86;
            //
            // gbStaffSpells
            //
            this.gbStaffSpells.Controls.Add(this.txtStaffSpells);
            this.gbStaffSpells.Location = new System.Drawing.Point(413, 208);
            this.gbStaffSpells.Name = "gbStaffSpells";
            this.gbStaffSpells.Size = new System.Drawing.Size(275, 224);
            this.gbStaffSpells.TabIndex = 87;
            this.gbStaffSpells.TabStop = false;
            this.gbStaffSpells.Text = "Staff spells (one \"rank path\" per line, 0 for a cantrip)";
            //
            // txtStaffSpells
            //
            this.txtStaffSpells.Location = new System.Drawing.Point(6, 19);
            this.txtStaffSpells.Multiline = true;
            this.txtStaffSpells.Name = "txtStaffSpells";
            this.txtStaffSpells.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtStaffSpells.Size = new System.Drawing.Size(263, 199);
            this.txtStaffSpells.TabIndex = 88;
            //
            // gbCapabilities
            //
            this.gbCapabilities.Controls.Add(this.btnDeleteCapability);
            this.gbCapabilities.Controls.Add(this.lsCapabilities);
            this.gbCapabilities.Controls.Add(this.btnAddCapability);
            this.gbCapabilities.Location = new System.Drawing.Point(413, 27);
            this.gbCapabilities.Name = "gbCapabilities";
            this.gbCapabilities.Size = new System.Drawing.Size(275, 175);
            this.gbCapabilities.TabIndex = 80;
            this.gbCapabilities.TabStop = false;
            this.gbCapabilities.Text = "Capabilities";
            //
            // btnDeleteCapability
            //
            this.btnDeleteCapability.Location = new System.Drawing.Point(182, 146);
            this.btnDeleteCapability.Name = "btnDeleteCapability";
            this.btnDeleteCapability.Size = new System.Drawing.Size(87, 23);
            this.btnDeleteCapability.TabIndex = 68;
            this.btnDeleteCapability.Text = "Delete Capability";
            this.btnDeleteCapability.UseVisualStyleBackColor = true;
            this.btnDeleteCapability.Click += new System.EventHandler(this.btnDeleteCapability_Click);
            //
            // lsCapabilities
            //
            this.lsCapabilities.FormattingEnabled = true;
            this.lsCapabilities.Location = new System.Drawing.Point(9, 19);
            this.lsCapabilities.Name = "lsCapabilities";
            this.lsCapabilities.Size = new System.Drawing.Size(260, 108);
            this.lsCapabilities.TabIndex = 65;
            //
            // btnAddCapability
            //
            this.btnAddCapability.Location = new System.Drawing.Point(6, 146);
            this.btnAddCapability.Name = "btnAddCapability";
            this.btnAddCapability.Size = new System.Drawing.Size(71, 23);
            this.btnAddCapability.TabIndex = 25;
            this.btnAddCapability.Text = "Add Capability";
            this.btnAddCapability.UseVisualStyleBackColor = true;
            this.btnAddCapability.Click += new System.EventHandler(this.btnAddCapability_Click);
            //
            // txtTags
            //
            this.txtTags.Location = new System.Drawing.Point(9, 58);
            this.txtTags.Multiline = true;
            this.txtTags.Name = "txtTags";
            this.txtTags.Size = new System.Drawing.Size(383, 69);
            this.txtTags.TabIndex = 76;
            //
            // lblTags
            //
            this.lblTags.AutoSize = true;
            this.lblTags.Location = new System.Drawing.Point(6, 42);
            this.lblTags.Name = "lblTags";
            this.lblTags.Size = new System.Drawing.Size(34, 13);
            this.lblTags.TabIndex = 75;
            this.lblTags.Text = "Tags:";
            //
            // gbLight
            //
            this.gbLight.Controls.Add(this.lblLightBright);
            this.gbLight.Controls.Add(this.txtLightBright);
            this.gbLight.Controls.Add(this.lblLightDim);
            this.gbLight.Controls.Add(this.txtLightDim);
            this.gbLight.Controls.Add(this.cbLightCone);
            this.gbLight.Controls.Add(this.lblLightBurnHours);
            this.gbLight.Controls.Add(this.txtLightBurnHours);
            this.gbLight.Controls.Add(this.lblLightFuel);
            this.gbLight.Controls.Add(this.txtLightFuel);
            this.gbLight.Controls.Add(this.cbLightConsumed);
            this.gbLight.Controls.Add(this.lblLightRank);
            this.gbLight.Controls.Add(this.txtLightRank);
            this.gbLight.Location = new System.Drawing.Point(694, 27);
            this.gbLight.Name = "gbLight";
            this.gbLight.Size = new System.Drawing.Size(250, 245);
            this.gbLight.TabIndex = 88;
            this.gbLight.TabStop = false;
            this.gbLight.Text = "Light";
            //
            // lblLightBright
            //
            this.lblLightBright.AutoSize = true;
            this.lblLightBright.Location = new System.Drawing.Point(6, 24);
            this.lblLightBright.Name = "lblLightBright";
            this.lblLightBright.Size = new System.Drawing.Size(120, 13);
            this.lblLightBright.TabIndex = 89;
            this.lblLightBright.Text = "Bright light (feet):";
            //
            // txtLightBright
            //
            this.txtLightBright.Location = new System.Drawing.Point(160, 22);
            this.txtLightBright.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            this.txtLightBright.Name = "txtLightBright";
            this.txtLightBright.Size = new System.Drawing.Size(80, 20);
            this.txtLightBright.TabIndex = 90;
            //
            // lblLightDim
            //
            this.lblLightDim.AutoSize = true;
            this.lblLightDim.Location = new System.Drawing.Point(6, 50);
            this.lblLightDim.Name = "lblLightDim";
            this.lblLightDim.Size = new System.Drawing.Size(120, 13);
            this.lblLightDim.TabIndex = 91;
            this.lblLightDim.Text = "Dim light beyond (feet):";
            //
            // txtLightDim
            //
            this.txtLightDim.Location = new System.Drawing.Point(160, 48);
            this.txtLightDim.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            this.txtLightDim.Name = "txtLightDim";
            this.txtLightDim.Size = new System.Drawing.Size(80, 20);
            this.txtLightDim.TabIndex = 92;
            //
            // cbLightCone
            //
            this.cbLightCone.AutoSize = true;
            this.cbLightCone.Location = new System.Drawing.Point(9, 74);
            this.cbLightCone.Name = "cbLightCone";
            this.cbLightCone.Size = new System.Drawing.Size(200, 17);
            this.cbLightCone.TabIndex = 93;
            this.cbLightCone.Text = "Cone toward where the carrier faces";
            this.cbLightCone.UseVisualStyleBackColor = true;
            //
            // lblLightBurnHours
            //
            this.lblLightBurnHours.AutoSize = true;
            this.lblLightBurnHours.Location = new System.Drawing.Point(6, 102);
            this.lblLightBurnHours.Name = "lblLightBurnHours";
            this.lblLightBurnHours.Size = new System.Drawing.Size(120, 13);
            this.lblLightBurnHours.TabIndex = 94;
            this.lblLightBurnHours.Text = "Burn hours (0 = never):";
            //
            // txtLightBurnHours
            //
            this.txtLightBurnHours.Location = new System.Drawing.Point(160, 100);
            this.txtLightBurnHours.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            this.txtLightBurnHours.Name = "txtLightBurnHours";
            this.txtLightBurnHours.Size = new System.Drawing.Size(80, 20);
            this.txtLightBurnHours.TabIndex = 95;
            this.txtLightBurnHours.DecimalPlaces = 2;
            this.txtLightBurnHours.Increment = new decimal(new int[] { 25, 0, 0, 131072 });
            //
            // lblLightFuel
            //
            this.lblLightFuel.AutoSize = true;
            this.lblLightFuel.Location = new System.Drawing.Point(6, 128);
            this.lblLightFuel.Name = "lblLightFuel";
            this.lblLightFuel.Size = new System.Drawing.Size(120, 13);
            this.lblLightFuel.TabIndex = 96;
            this.lblLightFuel.Text = "Fuel item (empty = none):";
            //
            // txtLightFuel
            //
            this.txtLightFuel.Location = new System.Drawing.Point(9, 146);
            this.txtLightFuel.Name = "txtLightFuel";
            this.txtLightFuel.Size = new System.Drawing.Size(231, 20);
            this.txtLightFuel.TabIndex = 97;
            //
            // cbLightConsumed
            //
            this.cbLightConsumed.AutoSize = true;
            this.cbLightConsumed.Location = new System.Drawing.Point(9, 174);
            this.cbLightConsumed.Name = "cbLightConsumed";
            this.cbLightConsumed.Size = new System.Drawing.Size(200, 17);
            this.cbLightConsumed.TabIndex = 98;
            this.cbLightConsumed.Text = "Used up when it burns out";
            this.cbLightConsumed.UseVisualStyleBackColor = true;
            //
            // lblLightRank
            //
            this.lblLightRank.AutoSize = true;
            this.lblLightRank.Location = new System.Drawing.Point(6, 202);
            this.lblLightRank.Name = "lblLightRank";
            this.lblLightRank.Size = new System.Drawing.Size(120, 13);
            this.lblLightRank.TabIndex = 99;
            this.lblLightRank.Text = "Magical rank (0 = not):";
            //
            // txtLightRank
            //
            this.txtLightRank.Location = new System.Drawing.Point(160, 200);
            this.txtLightRank.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            this.txtLightRank.Name = "txtLightRank";
            this.txtLightRank.Size = new System.Drawing.Size(80, 20);
            this.txtLightRank.TabIndex = 100;
            //
            // ItemEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(954, 444);
            this.Controls.Add(this.gbLight);
            this.Controls.Add(this.gbCapabilities);
            this.Controls.Add(this.gbStaffSpells);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.menuStrip1);
            this.Controls.Add(this.gbItemInformation);
            this.Name = "ItemEditor";
            this.Text = "Item Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbItemInformation.ResumeLayout(false);
            this.gbItemInformation.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.gbCapabilities.ResumeLayout(false);
            this.gbLight.ResumeLayout(false);
            this.gbLight.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightBright)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightDim)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightBurnHours)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtLightRank)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtHeldSpellRank)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtUsesPerDay)).EndInit();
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
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.Button btnRemoveTrait;
        private System.Windows.Forms.Button btnAddTrait;
        private System.Windows.Forms.ListBox lsTraits;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.TextBox txtBulk;
        private System.Windows.Forms.Label lblHeldSpellRank;
        private System.Windows.Forms.NumericUpDown txtHeldSpellRank;
        private System.Windows.Forms.Label lblHeldSpellPath;
        private System.Windows.Forms.GroupBox gbStaffSpells;
        private System.Windows.Forms.TextBox txtStaffSpells;
        private System.Windows.Forms.TextBox txtHeldSpellPath;
        private System.Windows.Forms.Label lblUsesPerDay;
        private System.Windows.Forms.NumericUpDown txtUsesPerDay;
        private System.Windows.Forms.Label lblBulk;
        private System.Windows.Forms.TextBox txtTags;
        private System.Windows.Forms.Label lblTags;
        private System.Windows.Forms.GroupBox gbCapabilities;
        private System.Windows.Forms.Button btnDeleteCapability;
        private System.Windows.Forms.ListBox lsCapabilities;
        private System.Windows.Forms.Button btnAddCapability;
        private System.Windows.Forms.GroupBox gbLight;
        private System.Windows.Forms.Label lblLightBright;
        private System.Windows.Forms.NumericUpDown txtLightBright;
        private System.Windows.Forms.Label lblLightDim;
        private System.Windows.Forms.NumericUpDown txtLightDim;
        private System.Windows.Forms.CheckBox cbLightCone;
        private System.Windows.Forms.Label lblLightBurnHours;
        private System.Windows.Forms.NumericUpDown txtLightBurnHours;
        private System.Windows.Forms.Label lblLightFuel;
        private System.Windows.Forms.TextBox txtLightFuel;
        private System.Windows.Forms.CheckBox cbLightConsumed;
        private System.Windows.Forms.Label lblLightRank;
        private System.Windows.Forms.NumericUpDown txtLightRank;
    }
}