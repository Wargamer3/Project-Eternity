namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class StartingCombatLoadoutEditor
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.tlpLoadout = new System.Windows.Forms.TableLayoutPanel();
            this.lblWeaponChoice = new System.Windows.Forms.Label();
            this.WeaponChoice = new System.Windows.Forms.ComboBox();
            this.lblOtherWeaponChoice = new System.Windows.Forms.Label();
            this.OtherWeaponChoice = new System.Windows.Forms.ComboBox();
            this.lblArmorChoice = new System.Windows.Forms.Label();
            this.ArmorChoice = new System.Windows.Forms.ComboBox();
            this.lblShieldChoice = new System.Windows.Forms.Label();
            this.ShieldChoice = new System.Windows.Forms.ComboBox();
            this.btnSave = new System.Windows.Forms.Button();
            this.tlpLoadout.SuspendLayout();
            this.SuspendLayout();
            //
            // tlpLoadout
            //
            this.tlpLoadout.Controls.Add(this.lblWeaponChoice, 0, 0);
            this.tlpLoadout.Controls.Add(this.WeaponChoice, 1, 0);
            this.tlpLoadout.Controls.Add(this.lblOtherWeaponChoice, 0, 1);
            this.tlpLoadout.Controls.Add(this.OtherWeaponChoice, 1, 1);
            this.tlpLoadout.Controls.Add(this.lblArmorChoice, 0, 2);
            this.tlpLoadout.Controls.Add(this.ArmorChoice, 1, 2);
            this.tlpLoadout.Controls.Add(this.lblShieldChoice, 0, 3);
            this.tlpLoadout.Controls.Add(this.ShieldChoice, 1, 3);
            this.tlpLoadout.Controls.Add(this.btnSave, 0, 4);
            this.tlpLoadout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpLoadout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpLoadout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpLoadout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpLoadout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpLoadout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpLoadout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpLoadout.AutoScroll = true;
            this.tlpLoadout.ColumnCount = 2;
            this.tlpLoadout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLoadout.Location = new System.Drawing.Point(0, 0);
            this.tlpLoadout.Name = "tlpLoadout";
            this.tlpLoadout.RowCount = 5;
            this.tlpLoadout.Size = new System.Drawing.Size(440, 140);
            this.tlpLoadout.TabIndex = 0;
            //
            // lblWeaponChoice
            //
            this.lblWeaponChoice.AutoSize = true;
            this.lblWeaponChoice.Location = new System.Drawing.Point(3, 0);
            this.lblWeaponChoice.Name = "lblWeaponChoice";
            this.lblWeaponChoice.Size = new System.Drawing.Size(159, 13);
            this.lblWeaponChoice.TabIndex = 0;
            this.lblWeaponChoice.Text = "Starting weapon (blank = none)";
            //
            // WeaponChoice
            //
            this.WeaponChoice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.WeaponChoice.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.WeaponChoice.FormattingEnabled = true;
            this.WeaponChoice.Location = new System.Drawing.Point(223, 3);
            this.WeaponChoice.Name = "WeaponChoice";
            this.WeaponChoice.Size = new System.Drawing.Size(214, 21);
            this.WeaponChoice.TabIndex = 1;
            //
            // lblOtherWeaponChoice
            //
            this.lblOtherWeaponChoice.AutoSize = true;
            this.lblOtherWeaponChoice.Name = "lblOtherWeaponChoice";
            this.lblOtherWeaponChoice.TabIndex = 27;
            this.lblOtherWeaponChoice.Text = "Other weapon (blank = none)";
            //
            // OtherWeaponChoice
            //
            this.OtherWeaponChoice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.OtherWeaponChoice.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.OtherWeaponChoice.FormattingEnabled = true;
            this.OtherWeaponChoice.Name = "OtherWeaponChoice";
            this.OtherWeaponChoice.Size = new System.Drawing.Size(214, 21);
            this.OtherWeaponChoice.TabIndex = 28;
            //
            // lblArmorChoice
            //
            this.lblArmorChoice.AutoSize = true;
            this.lblArmorChoice.Name = "lblArmorChoice";
            this.lblArmorChoice.TabIndex = 29;
            this.lblArmorChoice.Text = "Armor (blank = none)";
            //
            // ArmorChoice
            //
            this.ArmorChoice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ArmorChoice.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.ArmorChoice.FormattingEnabled = true;
            this.ArmorChoice.Name = "ArmorChoice";
            this.ArmorChoice.Size = new System.Drawing.Size(214, 21);
            this.ArmorChoice.TabIndex = 30;
            //
            // lblShieldChoice
            //
            this.lblShieldChoice.AutoSize = true;
            this.lblShieldChoice.Name = "lblShieldChoice";
            this.lblShieldChoice.TabIndex = 31;
            this.lblShieldChoice.Text = "Shield (blank = none)";
            //
            // ShieldChoice
            //
            this.ShieldChoice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ShieldChoice.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.ShieldChoice.FormattingEnabled = true;
            this.ShieldChoice.Name = "ShieldChoice";
            this.ShieldChoice.Size = new System.Drawing.Size(214, 21);
            this.ShieldChoice.TabIndex = 32;
            //
            // btnSave
            //
            this.btnSave.AutoSize = true;
            this.btnSave.Location = new System.Drawing.Point(3, 107);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(75, 23);
            this.btnSave.TabIndex = 26;
            this.btnSave.Text = "Apply";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new System.EventHandler(this.SaveButton_Click);
            //
            // StartingCombatLoadoutEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(440, 140);
            this.Controls.Add(this.tlpLoadout);
            this.Name = "StartingCombatLoadoutEditor";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Starting Combat Loadout";
            this.tlpLoadout.ResumeLayout(false);
            this.tlpLoadout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpLoadout;
        private System.Windows.Forms.Label lblWeaponChoice;
        private System.Windows.Forms.ComboBox WeaponChoice;
        private System.Windows.Forms.Label lblOtherWeaponChoice;
        private System.Windows.Forms.ComboBox OtherWeaponChoice;
        private System.Windows.Forms.Label lblArmorChoice;
        private System.Windows.Forms.ComboBox ArmorChoice;
        private System.Windows.Forms.Label lblShieldChoice;
        private System.Windows.Forms.ComboBox ShieldChoice;
        private System.Windows.Forms.Button btnSave;
    }
}
