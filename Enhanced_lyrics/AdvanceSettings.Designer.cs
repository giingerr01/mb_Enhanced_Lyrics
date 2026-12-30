namespace MusicBeePlugin.Enhanced_lyrics
{
    partial class CustomViewSettingsForm
    {
        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this._customColorCheckBox = new System.Windows.Forms.CheckBox();
            this._colorButton = new System.Windows.Forms.Button();
            this._okButton = new System.Windows.Forms.Button();
            this._cancelButton = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.SuspendLayout();
            //
            // _customColorCheckBox
            //
            this._customColorCheckBox.AutoSize = true;
            this._customColorCheckBox.Location = new System.Drawing.Point(11, 25);
            this._customColorCheckBox.Name = "_customColorCheckBox";
            this._customColorCheckBox.Size = new System.Drawing.Size(168, 17);
            this._customColorCheckBox.TabIndex = 0;
            this._customColorCheckBox.Text = "Use a custom active-line color";
            this._customColorCheckBox.UseVisualStyleBackColor = true;
            this._customColorCheckBox.CheckedChanged += new System.EventHandler(this.CustomColorCheckBox_CheckedChanged);
            //
            // _colorButton
            //
            this._colorButton.Location = new System.Drawing.Point(10, 43);
            this._colorButton.Name = "_colorButton";
            this._colorButton.Size = new System.Drawing.Size(98, 19);
            this._colorButton.TabIndex = 1;
            this._colorButton.Text = "Choose color...";
            this._colorButton.UseVisualStyleBackColor = true;
            this._colorButton.Click += new System.EventHandler(this.ChooseColor);
            // _okButton
            //
            this._okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this._okButton.Location = new System.Drawing.Point(277, 100);
            this._okButton.Name = "_okButton";
            this._okButton.Size = new System.Drawing.Size(75, 26);
            this._okButton.TabIndex = 2;
            this._okButton.Text = "OK";
            this._okButton.UseVisualStyleBackColor = true;
            //
            // _cancelButton
            //
            this._cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this._cancelButton.Location = new System.Drawing.Point(358, 100);
            this._cancelButton.Name = "_cancelButton";
            this._cancelButton.Size = new System.Drawing.Size(76, 26);
            this._cancelButton.TabIndex = 3;
            this._cancelButton.Text = "Cancel";
            this._cancelButton.UseVisualStyleBackColor = true;
            //
            // label1
            //
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(8, 9);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(28, 13);
            this.label1.TabIndex = 6;
            this.label1.Text = "LRC";
            // CustomViewSettingsForm
            //
            this.AcceptButton = this._okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.GradientInactiveCaption;
            this.CancelButton = this._cancelButton;
            this.ClientSize = new System.Drawing.Size(446, 136);
            this.Controls.Add(this.label1);
            this.Controls.Add(this._cancelButton);
            this.Controls.Add(this._okButton);
            this.Controls.Add(this._colorButton);
            this.Controls.Add(this._customColorCheckBox);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "CustomViewSettingsForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.CheckBox _customColorCheckBox;
        private System.Windows.Forms.Button _colorButton;
        private System.Windows.Forms.Button _okButton;
        private System.Windows.Forms.Button _cancelButton;
        private System.Windows.Forms.Label label1;
    }
}
