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
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(CustomViewSettingsForm));
            this._customColorCheckBox = new System.Windows.Forms.CheckBox();
            this._colorButton = new System.Windows.Forms.Button();
            this._lineAnimationCheckBox = new System.Windows.Forms.CheckBox();
            this._wordAnimationCheckBox = new System.Windows.Forms.CheckBox();
            this._okButton = new System.Windows.Forms.Button();
            this._cancelButton = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.dimmingCheckBox = new System.Windows.Forms.CheckBox();
            this.infoToolTip = new System.Windows.Forms.ToolTip(this.components);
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
            this._colorButton.Location = new System.Drawing.Point(10, 41);
            this._colorButton.Name = "_colorButton";
            this._colorButton.Size = new System.Drawing.Size(98, 19);
            this._colorButton.TabIndex = 1;
            this._colorButton.Text = "Choose color...";
            this._colorButton.UseVisualStyleBackColor = true;
            this._colorButton.Click += new System.EventHandler(this.ChooseColor);
            // 
            // _lineAnimationCheckBox
            // 
            this._lineAnimationCheckBox.AutoSize = true;
            this._lineAnimationCheckBox.Location = new System.Drawing.Point(11, 61);
            this._lineAnimationCheckBox.Name = "_lineAnimationCheckBox";
            this._lineAnimationCheckBox.Size = new System.Drawing.Size(146, 17);
            this._lineAnimationCheckBox.TabIndex = 2;
            this._lineAnimationCheckBox.Text = "Enable Pseudo animation";
            this.infoToolTip.SetToolTip(this._lineAnimationCheckBox, resources.GetString("_lineAnimationCheckBox.ToolTip"));
            this._lineAnimationCheckBox.UseVisualStyleBackColor = true;
            this._lineAnimationCheckBox.CheckedChanged += new System.EventHandler(this._lineAnimationCheckBox_CheckedChanged);
            // 
            // _wordAnimationCheckBox
            // 
            this._wordAnimationCheckBox.AutoSize = true;
            this._wordAnimationCheckBox.Location = new System.Drawing.Point(213, 25);
            this._wordAnimationCheckBox.Name = "_wordAnimationCheckBox";
            this._wordAnimationCheckBox.Size = new System.Drawing.Size(173, 17);
            this._wordAnimationCheckBox.TabIndex = 3;
            this._wordAnimationCheckBox.Text = "Enable word-by-word animation";
            this._wordAnimationCheckBox.UseVisualStyleBackColor = true;
            // 
            // _okButton
            // 
            this._okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this._okButton.Location = new System.Drawing.Point(277, 140);
            this._okButton.Name = "_okButton";
            this._okButton.Size = new System.Drawing.Size(75, 26);
            this._okButton.TabIndex = 4;
            this._okButton.Text = "OK";
            this._okButton.UseVisualStyleBackColor = true;
            // 
            // _cancelButton
            // 
            this._cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this._cancelButton.Location = new System.Drawing.Point(358, 140);
            this._cancelButton.Name = "_cancelButton";
            this._cancelButton.Size = new System.Drawing.Size(76, 26);
            this._cancelButton.TabIndex = 5;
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
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(210, 9);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(35, 13);
            this.label2.TabIndex = 7;
            this.label2.Text = "ELRC";
            // 
            // dimmingCheckBox
            // 
            this.dimmingCheckBox.AutoSize = true;
            this.dimmingCheckBox.Location = new System.Drawing.Point(213, 42);
            this.dimmingCheckBox.Name = "dimmingCheckBox";
            this.dimmingCheckBox.Size = new System.Drawing.Size(100, 17);
            this.dimmingCheckBox.TabIndex = 8;
            this.dimmingCheckBox.Text = "Enable dimming";
            this.dimmingCheckBox.UseVisualStyleBackColor = true;
            this.dimmingCheckBox.CheckedChanged += new System.EventHandler(this.checkBox1_CheckedChanged);
            // 
            // infoToolTip
            // 
            this.infoToolTip.ToolTipTitle = "Line-by-line animation";
            // 
            // CustomViewSettingsForm
            // 
            this.AcceptButton = this._okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.GradientInactiveCaption;
            this.CancelButton = this._cancelButton;
            this.ClientSize = new System.Drawing.Size(446, 176);
            this.Controls.Add(this.dimmingCheckBox);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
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
            this.Load += new System.EventHandler(this.CustomViewSettingsForm_Load);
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
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.CheckBox dimmingCheckBox;
        private System.Windows.Forms.ToolTip infoToolTip;
    }
}
