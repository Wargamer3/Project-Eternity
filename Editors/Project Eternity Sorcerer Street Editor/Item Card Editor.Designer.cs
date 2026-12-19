namespace ProjectEternity.Editors.CardEditor
{
    partial class ItemCardEditor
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
            this.gbCardInformation = new System.Windows.Forms.GroupBox();
            this.comboBox1 = new System.Windows.Forms.ComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.cboCategory = new System.Windows.Forms.ComboBox();
            this.lblCategory = new System.Windows.Forms.Label();
            this.lblInvaderDeathAnimation = new System.Windows.Forms.Label();
            this.txtInvaderDeathAnimation = new System.Windows.Forms.TextBox();
            this.chkInvaderDeathVoiceOnly = new System.Windows.Forms.CheckBox();
            this.btnSetInvaderDeathAnimation = new System.Windows.Forms.Button();
            this.lblDefenderDeathAnimation = new System.Windows.Forms.Label();
            this.txtDefenderDeathAnimation = new System.Windows.Forms.TextBox();
            this.chkDefenderDeathVoiceOnly = new System.Windows.Forms.CheckBox();
            this.btnSetDefenderDeathAnimation = new System.Windows.Forms.Button();
            this.txtAttackAnimation = new System.Windows.Forms.TextBox();
            this.lblActivationAnimation = new System.Windows.Forms.Label();
            this.btnSetAttackAnimation = new System.Windows.Forms.Button();
            this.lblPassiveSkill = new System.Windows.Forms.Label();
            this.txtSkill = new System.Windows.Forms.TextBox();
            this.btnSetSkill = new System.Windows.Forms.Button();
            this.cboRarity = new System.Windows.Forms.ComboBox();
            this.lblRarity = new System.Windows.Forms.Label();
            this.txtMagicCost = new System.Windows.Forms.NumericUpDown();
            this.lblMagicCost = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.lblName = new System.Windows.Forms.Label();
            this.txtDescription = new System.Windows.Forms.TextBox();
            this.gbDescription = new System.Windows.Forms.GroupBox();
            this.gbSpell = new System.Windows.Forms.GroupBox();
            this.txtSpellAnimation = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.btnSetActivationAnimation = new System.Windows.Forms.Button();
            this.txtSpell = new System.Windows.Forms.TextBox();
            this.btnSetSpell = new System.Windows.Forms.Button();
            this.menuStrip1.SuspendLayout();
            this.gbCardInformation.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtMagicCost)).BeginInit();
            this.gbDescription.SuspendLayout();
            this.gbSpell.SuspendLayout();
            this.SuspendLayout();
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmSave});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(434, 24);
            this.menuStrip1.TabIndex = 4;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // tsmSave
            // 
            this.tsmSave.Name = "tsmSave";
            this.tsmSave.Size = new System.Drawing.Size(43, 20);
            this.tsmSave.Text = "Save";
            this.tsmSave.Click += new System.EventHandler(this.tsmSave_Click);
            // 
            // gbCardInformation
            // 
            this.gbCardInformation.Controls.Add(this.comboBox1);
            this.gbCardInformation.Controls.Add(this.label1);
            this.gbCardInformation.Controls.Add(this.cboCategory);
            this.gbCardInformation.Controls.Add(this.lblCategory);
            this.gbCardInformation.Controls.Add(this.lblInvaderDeathAnimation);
            this.gbCardInformation.Controls.Add(this.txtInvaderDeathAnimation);
            this.gbCardInformation.Controls.Add(this.chkInvaderDeathVoiceOnly);
            this.gbCardInformation.Controls.Add(this.btnSetInvaderDeathAnimation);
            this.gbCardInformation.Controls.Add(this.lblDefenderDeathAnimation);
            this.gbCardInformation.Controls.Add(this.txtDefenderDeathAnimation);
            this.gbCardInformation.Controls.Add(this.chkDefenderDeathVoiceOnly);
            this.gbCardInformation.Controls.Add(this.btnSetDefenderDeathAnimation);
            this.gbCardInformation.Controls.Add(this.txtAttackAnimation);
            this.gbCardInformation.Controls.Add(this.lblActivationAnimation);
            this.gbCardInformation.Controls.Add(this.btnSetAttackAnimation);
            this.gbCardInformation.Controls.Add(this.lblPassiveSkill);
            this.gbCardInformation.Controls.Add(this.txtSkill);
            this.gbCardInformation.Controls.Add(this.btnSetSkill);
            this.gbCardInformation.Controls.Add(this.cboRarity);
            this.gbCardInformation.Controls.Add(this.lblRarity);
            this.gbCardInformation.Controls.Add(this.txtMagicCost);
            this.gbCardInformation.Controls.Add(this.lblMagicCost);
            this.gbCardInformation.Controls.Add(this.txtName);
            this.gbCardInformation.Controls.Add(this.lblName);
            this.gbCardInformation.Location = new System.Drawing.Point(12, 27);
            this.gbCardInformation.Name = "gbCardInformation";
            this.gbCardInformation.Size = new System.Drawing.Size(204, 356);
            this.gbCardInformation.TabIndex = 28;
            this.gbCardInformation.TabStop = false;
            this.gbCardInformation.Text = "Card Information";
            // 
            // comboBox1
            // 
            this.comboBox1.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox1.FormattingEnabled = true;
            this.comboBox1.Items.AddRange(new object[] {
            "None",
            "Replace",
            "Add"});
            this.comboBox1.Location = new System.Drawing.Point(75, 213);
            this.comboBox1.Name = "comboBox1";
            this.comboBox1.Size = new System.Drawing.Size(123, 21);
            this.comboBox1.TabIndex = 50;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(6, 216);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(34, 13);
            this.label1.TabIndex = 51;
            this.label1.Text = "Type:";
            // 
            // cboCategory
            // 
            this.cboCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboCategory.FormattingEnabled = true;
            this.cboCategory.Items.AddRange(new object[] {
            "Weapon",
            "Armor",
            "Tool",
            "Scroll"});
            this.cboCategory.Location = new System.Drawing.Point(75, 100);
            this.cboCategory.Name = "cboCategory";
            this.cboCategory.Size = new System.Drawing.Size(123, 21);
            this.cboCategory.TabIndex = 3;
            // 
            // lblCategory
            // 
            this.lblCategory.AutoSize = true;
            this.lblCategory.Location = new System.Drawing.Point(6, 103);
            this.lblCategory.Name = "lblCategory";
            this.lblCategory.Size = new System.Drawing.Size(52, 13);
            this.lblCategory.TabIndex = 49;
            this.lblCategory.Text = "Category:";
            // 
            // txtAttackAnimation
            // 
            this.lblInvaderDeathAnimation.AutoSize = true;
            this.lblInvaderDeathAnimation.Location = new System.Drawing.Point(6, 266);
            this.lblInvaderDeathAnimation.Name = "lblInvaderDeathAnimation";
            this.lblInvaderDeathAnimation.Text = "Invader death animation";

            this.chkInvaderDeathVoiceOnly.AutoSize = true;
            this.chkInvaderDeathVoiceOnly.Location = new System.Drawing.Point(127, 264);
            this.chkInvaderDeathVoiceOnly.Name = "chkInvaderDeathVoiceOnly";
            this.chkInvaderDeathVoiceOnly.TabIndex = 53;
            this.chkInvaderDeathVoiceOnly.Text = "Voice only";
            this.chkInvaderDeathVoiceOnly.UseVisualStyleBackColor = true;
            this.chkInvaderDeathVoiceOnly.CheckedChanged += chkDeathVoiceOnly_CheckedChanged;

            this.txtInvaderDeathAnimation.PlaceholderText = "Default";
            this.txtInvaderDeathAnimation.Location = new System.Drawing.Point(6, 282);
            this.txtInvaderDeathAnimation.Name = "txtInvaderDeathAnimation";
            this.txtInvaderDeathAnimation.Size = new System.Drawing.Size(148, 20);
            this.txtInvaderDeathAnimation.TabIndex = 49;

            this.btnSetInvaderDeathAnimation.Location = new System.Drawing.Point(160, 281);
            this.btnSetInvaderDeathAnimation.Name = "btnSetInvaderDeathAnimation";
            this.btnSetInvaderDeathAnimation.Size = new System.Drawing.Size(38, 23);
            this.btnSetInvaderDeathAnimation.TabIndex = 50;
            this.btnSetInvaderDeathAnimation.Text = "Set";
            this.btnSetInvaderDeathAnimation.UseVisualStyleBackColor = true;
            this.btnSetInvaderDeathAnimation.Click += btnSetInvaderDeathAnimation_Click;

            this.lblDefenderDeathAnimation.AutoSize = true;
            this.lblDefenderDeathAnimation.Location = new System.Drawing.Point(6, 307);
            this.lblDefenderDeathAnimation.Name = "lblDefenderDeathAnimation";
            this.lblDefenderDeathAnimation.Text = "Defender death animation";

            this.chkDefenderDeathVoiceOnly.AutoSize = true;
            this.chkDefenderDeathVoiceOnly.Location = new System.Drawing.Point(127, 305);
            this.chkDefenderDeathVoiceOnly.Name = "chkDefenderDeathVoiceOnly";
            this.chkDefenderDeathVoiceOnly.TabIndex = 54;
            this.chkDefenderDeathVoiceOnly.Text = "Voice only";
            this.chkDefenderDeathVoiceOnly.UseVisualStyleBackColor = true;
            this.chkDefenderDeathVoiceOnly.CheckedChanged += chkDeathVoiceOnly_CheckedChanged;

            this.txtDefenderDeathAnimation.PlaceholderText = "Default";
            this.txtDefenderDeathAnimation.Location = new System.Drawing.Point(6, 323);
            this.txtDefenderDeathAnimation.Name = "txtDefenderDeathAnimation";
            this.txtDefenderDeathAnimation.Size = new System.Drawing.Size(148, 20);
            this.txtDefenderDeathAnimation.TabIndex = 51;

            this.btnSetDefenderDeathAnimation.Location = new System.Drawing.Point(160, 322);
            this.btnSetDefenderDeathAnimation.Name = "btnSetDefenderDeathAnimation";
            this.btnSetDefenderDeathAnimation.Size = new System.Drawing.Size(38, 23);
            this.btnSetDefenderDeathAnimation.TabIndex = 52;
            this.btnSetDefenderDeathAnimation.Text = "Set";
            this.btnSetDefenderDeathAnimation.UseVisualStyleBackColor = true;
            this.btnSetDefenderDeathAnimation.Click += btnSetDefenderDeathAnimation_Click;

            this.txtAttackAnimation.Location = new System.Drawing.Point(6, 242);
            this.txtAttackAnimation.Name = "txtAttackAnimation";
            this.txtAttackAnimation.Size = new System.Drawing.Size(148, 20);
            this.txtAttackAnimation.TabIndex = 48;
            this.txtAttackAnimation.TabStop = false;
            // 
            // lblActivationAnimation
            // 
            this.lblActivationAnimation.AutoSize = true;
            this.lblActivationAnimation.Location = new System.Drawing.Point(6, 196);
            this.lblActivationAnimation.Name = "lblActivationAnimation";
            this.lblActivationAnimation.Size = new System.Drawing.Size(136, 13);
            this.lblActivationAnimation.TabIndex = 47;
            this.lblActivationAnimation.Text = "Battle Activation Animation:";
            // 
            // btnSetAttackAnimation
            // 
            this.btnSetAttackAnimation.Location = new System.Drawing.Point(160, 240);
            this.btnSetAttackAnimation.Name = "btnSetAttackAnimation";
            this.btnSetAttackAnimation.Size = new System.Drawing.Size(38, 23);
            this.btnSetAttackAnimation.TabIndex = 46;
            this.btnSetAttackAnimation.TabStop = false;
            this.btnSetAttackAnimation.Text = "Set";
            this.btnSetAttackAnimation.UseVisualStyleBackColor = true;
            this.btnSetAttackAnimation.Click += new System.EventHandler(this.btnSetAttackAnimation_Click);
            // 
            // lblPassiveSkill
            // 
            this.lblPassiveSkill.AutoSize = true;
            this.lblPassiveSkill.Location = new System.Drawing.Point(6, 128);
            this.lblPassiveSkill.Name = "lblPassiveSkill";
            this.lblPassiveSkill.Size = new System.Drawing.Size(69, 13);
            this.lblPassiveSkill.TabIndex = 45;
            this.lblPassiveSkill.Text = "Passive Skill:";
            // 
            // txtSkill
            // 
            this.txtSkill.Location = new System.Drawing.Point(6, 144);
            this.txtSkill.Name = "txtSkill";
            this.txtSkill.Size = new System.Drawing.Size(192, 20);
            this.txtSkill.TabIndex = 44;
            this.txtSkill.TabStop = false;
            // 
            // btnSetSkill
            // 
            this.btnSetSkill.Location = new System.Drawing.Point(6, 170);
            this.btnSetSkill.Name = "btnSetSkill";
            this.btnSetSkill.Size = new System.Drawing.Size(130, 23);
            this.btnSetSkill.TabIndex = 43;
            this.btnSetSkill.TabStop = false;
            this.btnSetSkill.Text = "Set Skill";
            this.btnSetSkill.UseVisualStyleBackColor = true;
            this.btnSetSkill.Click += new System.EventHandler(this.btnSetSkill_Click);
            // 
            // cboRarity
            // 
            this.cboRarity.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRarity.FormattingEnabled = true;
            this.cboRarity.Items.AddRange(new object[] {
            "Normal",
            "Strange",
            "Rare",
            "Extra"});
            this.cboRarity.Location = new System.Drawing.Point(75, 73);
            this.cboRarity.Name = "cboRarity";
            this.cboRarity.Size = new System.Drawing.Size(123, 21);
            this.cboRarity.TabIndex = 2;
            // 
            // lblRarity
            // 
            this.lblRarity.AutoSize = true;
            this.lblRarity.Location = new System.Drawing.Point(6, 76);
            this.lblRarity.Name = "lblRarity";
            this.lblRarity.Size = new System.Drawing.Size(37, 13);
            this.lblRarity.TabIndex = 34;
            this.lblRarity.Text = "Rarity:";
            // 
            // txtMagicCost
            // 
            this.txtMagicCost.Increment = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.txtMagicCost.Location = new System.Drawing.Point(75, 45);
            this.txtMagicCost.Name = "txtMagicCost";
            this.txtMagicCost.Size = new System.Drawing.Size(123, 20);
            this.txtMagicCost.TabIndex = 1;
            // 
            // lblMagicCost
            // 
            this.lblMagicCost.AutoSize = true;
            this.lblMagicCost.Location = new System.Drawing.Point(6, 47);
            this.lblMagicCost.Name = "lblMagicCost";
            this.lblMagicCost.Size = new System.Drawing.Size(63, 13);
            this.lblMagicCost.TabIndex = 32;
            this.lblMagicCost.Text = "Magic Cost:";
            // 
            // txtName
            // 
            this.txtName.Location = new System.Drawing.Point(50, 19);
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(148, 20);
            this.txtName.TabIndex = 0;
            // 
            // lblName
            // 
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(6, 22);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(38, 13);
            this.lblName.TabIndex = 28;
            this.lblName.Text = "Name:";
            // 
            // txtDescription
            // 
            this.txtDescription.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.txtDescription.Location = new System.Drawing.Point(6, 19);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.Size = new System.Drawing.Size(192, 125);
            this.txtDescription.TabIndex = 4;
            // 
            // gbDescription
            // 
            this.gbDescription.Controls.Add(this.txtDescription);
            this.gbDescription.Location = new System.Drawing.Point(222, 27);
            this.gbDescription.Name = "gbDescription";
            this.gbDescription.Size = new System.Drawing.Size(200, 150);
            this.gbDescription.TabIndex = 32;
            this.gbDescription.TabStop = false;
            this.gbDescription.Text = "Description";
            // 
            // gbSpell
            // 
            this.gbSpell.Controls.Add(this.txtSpellAnimation);
            this.gbSpell.Controls.Add(this.label2);
            this.gbSpell.Controls.Add(this.btnSetActivationAnimation);
            this.gbSpell.Controls.Add(this.txtSpell);
            this.gbSpell.Controls.Add(this.btnSetSpell);
            this.gbSpell.Location = new System.Drawing.Point(222, 183);
            this.gbSpell.Name = "gbSpell";
            this.gbSpell.Size = new System.Drawing.Size(200, 119);
            this.gbSpell.TabIndex = 33;
            this.gbSpell.TabStop = false;
            this.gbSpell.Text = "Spell";
            // 
            // txtActivationAnimation
            // 
            this.txtSpellAnimation.Location = new System.Drawing.Point(6, 87);
            this.txtSpellAnimation.Name = "txtActivationAnimation";
            this.txtSpellAnimation.Size = new System.Drawing.Size(148, 20);
            this.txtSpellAnimation.TabIndex = 54;
            this.txtSpellAnimation.TabStop = false;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(6, 71);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(106, 13);
            this.label2.TabIndex = 53;
            this.label2.Text = "Activation Animation:";
            // 
            // btnSetActivationAnimation
            // 
            this.btnSetActivationAnimation.Location = new System.Drawing.Point(160, 85);
            this.btnSetActivationAnimation.Name = "btnSetActivationAnimation";
            this.btnSetActivationAnimation.Size = new System.Drawing.Size(38, 23);
            this.btnSetActivationAnimation.TabIndex = 52;
            this.btnSetActivationAnimation.TabStop = false;
            this.btnSetActivationAnimation.Text = "Set";
            this.btnSetActivationAnimation.UseVisualStyleBackColor = true;
            this.btnSetActivationAnimation.Click += new System.EventHandler(this.btnSetActivationAnimation_Click);
            // 
            // txtSpell
            // 
            this.txtSpell.Location = new System.Drawing.Point(6, 19);
            this.txtSpell.Name = "txtSpell";
            this.txtSpell.Size = new System.Drawing.Size(192, 20);
            this.txtSpell.TabIndex = 50;
            this.txtSpell.TabStop = false;
            // 
            // btnSetSpell
            // 
            this.btnSetSpell.Location = new System.Drawing.Point(6, 45);
            this.btnSetSpell.Name = "btnSetSpell";
            this.btnSetSpell.Size = new System.Drawing.Size(130, 23);
            this.btnSetSpell.TabIndex = 49;
            this.btnSetSpell.TabStop = false;
            this.btnSetSpell.Text = "Set Skill";
            this.btnSetSpell.UseVisualStyleBackColor = true;
            this.btnSetSpell.Click += new System.EventHandler(this.btnSetSpell_Click);
            // 
            // ItemCardEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(434, 395);
            this.Controls.Add(this.gbSpell);
            this.Controls.Add(this.gbDescription);
            this.Controls.Add(this.menuStrip1);
            this.Controls.Add(this.gbCardInformation);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "ItemCardEditor";
            this.Text = "Item Card Editor";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.gbCardInformation.ResumeLayout(false);
            this.gbCardInformation.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.txtMagicCost)).EndInit();
            this.gbDescription.ResumeLayout(false);
            this.gbDescription.PerformLayout();
            this.gbSpell.ResumeLayout(false);
            this.gbSpell.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.GroupBox gbCardInformation;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.ToolStripMenuItem tsmSave;
        private System.Windows.Forms.TextBox txtDescription;
        private System.Windows.Forms.Label lblMagicCost;
        private System.Windows.Forms.NumericUpDown txtMagicCost;
        private System.Windows.Forms.Label lblRarity;
        private System.Windows.Forms.ComboBox cboRarity;
        private System.Windows.Forms.Label lblPassiveSkill;
        private System.Windows.Forms.TextBox txtSkill;
        private System.Windows.Forms.Button btnSetSkill;
        private System.Windows.Forms.Label lblInvaderDeathAnimation;
        private System.Windows.Forms.TextBox txtInvaderDeathAnimation;
        private System.Windows.Forms.CheckBox chkInvaderDeathVoiceOnly;
        private System.Windows.Forms.Button btnSetInvaderDeathAnimation;
        private System.Windows.Forms.Label lblDefenderDeathAnimation;
        private System.Windows.Forms.TextBox txtDefenderDeathAnimation;
        private System.Windows.Forms.CheckBox chkDefenderDeathVoiceOnly;
        private System.Windows.Forms.Button btnSetDefenderDeathAnimation;
        private System.Windows.Forms.TextBox txtAttackAnimation;
        private System.Windows.Forms.Label lblActivationAnimation;
        private System.Windows.Forms.Button btnSetAttackAnimation;
        private System.Windows.Forms.GroupBox gbDescription;
        private System.Windows.Forms.ComboBox cboCategory;
        private System.Windows.Forms.Label lblCategory;
        private System.Windows.Forms.ComboBox comboBox1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.GroupBox gbSpell;
        private System.Windows.Forms.TextBox txtSpellAnimation;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Button btnSetActivationAnimation;
        private System.Windows.Forms.TextBox txtSpell;
        private System.Windows.Forms.Button btnSetSpell;
    }
}