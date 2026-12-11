namespace MusicBeePlugin.Enhanced_lyrics
{
    partial class CustomViewSettingsForm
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
            this._customColorCheckBox = new System.Windows.Forms.CheckBox();
            this._colorButton = new System.Windows.Forms.Button();
            this._lineAnimationCheckBox = new System.Windows.Forms.CheckBox();
            this._wordAnimationCheckBox = new System.Windows.Forms.CheckBox();
            this._okButton = new System.Windows.Forms.Button();
            this._cancelButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // _customColorCheckBox
            // 
            this._customColorCheckBox.AutoSize = true;
            this._customColorCheckBox.Location = new System.Drawing.Point(16, 16);
            this._customColorCheckBox.Name = "_customColorCheckBox";
            this._customColorCheckBox.Size = new System.Drawing.Size(179, 17);
            this._customColorCheckBox.TabIndex = 0;
            this._customColorCheckBox.Text = "Use a custom active-line color";
            this._customColorCheckBox.UseVisualStyleBackColor = true;
            this._customColorCheckBox.CheckedChanged += new System.EventHandler(this.CustomColorCheckBox_CheckedChanged);
            // 
            // _colorButton
            // 
            this._colorButton.Location = new System.Drawing.Point(36, 44);
            this._colorButton.Name = "_colorButton";
            this._colorButton.Size = new System.Drawing.Size(140, 26);
            this._colorButton.TabIndex = 1;
            this._colorButton.Text = "Choose color...";
            this._colorButton.UseVisualStyleBackColor = true;
            this._colorButton.Click += new System.EventHandler(this.ChooseColor);
            // 
            // _lineAnimationCheckBox
            // 
            this._lineAnimationCheckBox.AutoSize = true;
            this._lineAnimationCheckBox.Location = new System.Drawing.Point(16, 82);
            this._lineAnimationCheckBox.Name = "_lineAnimationCheckBox";
            this._lineAnimationCheckBox.Size = new System.Drawing.Size(172, 17);
            this._lineAnimationCheckBox.TabIndex = 2;
            this._lineAnimationCheckBox.Text = "Enable line-by-line animation";
            this._lineAnimationCheckBox.UseVisualStyleBackColor = true;
            // 
            // _wordAnimationCheckBox
            // 
            this._wordAnimationCheckBox.AutoSize = true;
            this._wordAnimationCheckBox.Location = new System.Drawing.Point(16, 108);
            this._wordAnimationCheckBox.Name = "_wordAnimationCheckBox";
            this._wordAnimationCheckBox.Size = new System.Drawing.Size(177, 17);
            this._wordAnimationCheckBox.TabIndex = 3;
            this._wordAnimationCheckBox.Text = "Enable word-by-word animation";
            this._wordAnimationCheckBox.UseVisualStyleBackColor = true;
            // 
            // _okButton
            // 
            this._okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this._okButton.Location = new System.Drawing.Point(188, 140);
            this._okButton.Name = "_okButton";
            this._okButton.Size = new System.Drawing.Size(72, 26);
            this._okButton.TabIndex = 4;
            this._okButton.Text = "OK";
            this._okButton.UseVisualStyleBackColor = true;
            // 
            // _cancelButton
            // 
            this._cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this._cancelButton.Location = new System.Drawing.Point(268, 140);
            this._cancelButton.Name = "_cancelButton";
            this._cancelButton.Size = new System.Drawing.Size(76, 26);
            this._cancelButton.TabIndex = 5;
            this._cancelButton.Text = "Cancel";
            this._cancelButton.UseVisualStyleBackColor = true;
            // 
            // CustomViewSettingsForm
            // 
            this.AcceptButton = this._okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this._cancelButton;
            this.ClientSize = new System.Drawing.Size(360, 176);
            this.Controls.Add(this._cancelButton);
            this.Controls.Add(this._okButton);
            this.Controls.Add(this._wordAnimationCheckBox);
            this.Controls.Add(this._lineAnimationCheckBox);
            this.Controls.Add(this._colorButton);
            this.Controls.Add(this._customColorCheckBox);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "CustomViewSettingsForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Custom View Settings";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.CheckBox _customColorCheckBox;
        private System.Windows.Forms.Button _colorButton;
        private System.Windows.Forms.CheckBox _lineAnimationCheckBox;
        private System.Windows.Forms.CheckBox _wordAnimationCheckBox;
        private System.Windows.Forms.Button _okButton;
        private System.Windows.Forms.Button _cancelButton;
    }
}
