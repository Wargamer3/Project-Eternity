namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    partial class WeaponModelEditor
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.pgModel = new System.Windows.Forms.PropertyGrid();
            this.btnApply = new System.Windows.Forms.Button();
            this.SuspendLayout();
            //
            // pgModel
            //
            this.pgModel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pgModel.Location = new System.Drawing.Point(0, 0);
            this.pgModel.Name = "pgModel";
            this.pgModel.Size = new System.Drawing.Size(544, 358);
            this.pgModel.TabIndex = 0;
            //
            // btnApply
            //
            this.btnApply.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.btnApply.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.btnApply.Location = new System.Drawing.Point(0, 358);
            this.btnApply.Name = "btnApply";
            this.btnApply.Size = new System.Drawing.Size(544, 23);
            this.btnApply.TabIndex = 1;
            this.btnApply.Text = "Apply";
            this.btnApply.UseVisualStyleBackColor = true;
            //
            // WeaponModelEditor
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(544, 381);
            this.Controls.Add(this.pgModel);
            this.Controls.Add(this.btnApply);
            this.AcceptButton = this.btnApply;
            this.Name = "WeaponModelEditor";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Weapon model (FBX path relative to Assets/Models/Weapons)";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.PropertyGrid pgModel;
        private System.Windows.Forms.Button btnApply;
    }
}
