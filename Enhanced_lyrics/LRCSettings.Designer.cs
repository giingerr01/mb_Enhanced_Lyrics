/*
    Copyright (C) 2026 Aditya Sharma (giingerr01)

    This file is part of mb_Enhanced_Lyrics.

    mb_Enhanced_Lyrics is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    mb_Enhanced_Lyrics is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with mb_Enhanced_Lyrics. If not, see <http://www.gnu.org/licenses/>.

*/
namespace MusicBeePlugin.Enhanced_lyrics
{
    partial class LRCSettings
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

        #region Component Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.LyricsLabel = new System.Windows.Forms.Label();
            this.fontSizeBox = new System.Windows.Forms.TextBox();
            this.alignmentComboBox = new System.Windows.Forms.ComboBox();
            this.CustomPanelSettingsCheckBox = new System.Windows.Forms.CheckBox();
            this._customColorCheckBox = new System.Windows.Forms.CheckBox();
            this._colorButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // LyricsLabel
            // 
            this.LyricsLabel.AutoSize = true;
            this.LyricsLabel.Font = new System.Drawing.Font("Segoe UI Semibold", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.LyricsLabel.Location = new System.Drawing.Point(-2, 0);
            this.LyricsLabel.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.LyricsLabel.Name = "LyricsLabel";
            this.LyricsLabel.Size = new System.Drawing.Size(81, 17);
            this.LyricsLabel.TabIndex = 0;
            this.LyricsLabel.Text = "ELRC Lyrics :";
            this.LyricsLabel.Click += new System.EventHandler(this.LyricsLabel_Click);
            // 
            // fontSizeBox
            // 
            this.fontSizeBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.fontSizeBox.Cursor = System.Windows.Forms.Cursors.Arrow;
            this.fontSizeBox.Location = new System.Drawing.Point(82, 28);
            this.fontSizeBox.Margin = new System.Windows.Forms.Padding(2, 3, 2, 3);
            this.fontSizeBox.Name = "fontSizeBox";
            this.fontSizeBox.ReadOnly = true;
            this.fontSizeBox.Size = new System.Drawing.Size(178, 20);
            this.fontSizeBox.TabIndex = 1;
            this.fontSizeBox.Click += new System.EventHandler(this.FontSelctor_Click);
            // 
            // alignmentComboBox
            // 
            this.alignmentComboBox.BackColor = System.Drawing.SystemColors.Control;
            this.alignmentComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.alignmentComboBox.Font = new System.Drawing.Font("Comic Sans MS", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.alignmentComboBox.FormattingEnabled = true;
            this.alignmentComboBox.Items.AddRange(new object[] {
            "Default Text Alignment",
            "Left Text Alignment",
            "Right Text Alignment",
            "Verse Based Alignment"});
            this.alignmentComboBox.Location = new System.Drawing.Point(82, 3);
            this.alignmentComboBox.Margin = new System.Windows.Forms.Padding(2, 3, 2, 3);
            this.alignmentComboBox.Name = "alignmentComboBox";
            this.alignmentComboBox.Size = new System.Drawing.Size(178, 24);
            this.alignmentComboBox.TabIndex = 4;
            this.alignmentComboBox.SelectedIndexChanged += new System.EventHandler(this.AlignmentComboBox_SelectedIndexChanged);
            // 
            // CustomPanelSettingsCheckBox
            // 
            this.CustomPanelSettingsCheckBox.AccessibleRole = System.Windows.Forms.AccessibleRole.None;
            this.CustomPanelSettingsCheckBox.AutoSize = true;
            this.CustomPanelSettingsCheckBox.Font = new System.Drawing.Font("Arial", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.CustomPanelSettingsCheckBox.Location = new System.Drawing.Point(82, 48);
            this.CustomPanelSettingsCheckBox.Margin = new System.Windows.Forms.Padding(2, 3, 2, 3);
            this.CustomPanelSettingsCheckBox.Name = "CustomPanelSettingsCheckBox";
            this.CustomPanelSettingsCheckBox.Size = new System.Drawing.Size(157, 18);
            this.CustomPanelSettingsCheckBox.TabIndex = 5;
            this.CustomPanelSettingsCheckBox.Text = "Use skin color  background";
            this.CustomPanelSettingsCheckBox.UseVisualStyleBackColor = true;
            this.CustomPanelSettingsCheckBox.CheckedChanged += new System.EventHandler(this.CustomPanelSettingsCheckBox_CheckedChanged);
            // 
            // _customColorCheckBox
            // 
            this._customColorCheckBox.AutoSize = true;
            this._customColorCheckBox.Location = new System.Drawing.Point(82, 66);
            this._customColorCheckBox.Name = "_customColorCheckBox";
            this._customColorCheckBox.Size = new System.Drawing.Size(159, 17);
            this._customColorCheckBox.TabIndex = 6;
            this._customColorCheckBox.Text = "Use custom active-line color";
            this._customColorCheckBox.UseVisualStyleBackColor = true;
            this._customColorCheckBox.CheckedChanged += new System.EventHandler(this.CustomColorCheckBox_CheckedChanged);
            // 
            // _colorButton
            // 
            this._colorButton.BackColor = System.Drawing.SystemColors.Control;
            this._colorButton.ForeColor = System.Drawing.SystemColors.ControlText;
            this._colorButton.Location = new System.Drawing.Point(81, 82);
            this._colorButton.Name = "_colorButton";
            this._colorButton.Size = new System.Drawing.Size(110, 23);
            this._colorButton.TabIndex = 7;
            this._colorButton.Text = "Choose color...";
            this._colorButton.UseVisualStyleBackColor = false;
            this._colorButton.Click += new System.EventHandler(this.ChooseActiveColor);
            // 
            // LRCSettings
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoSize = true;
            this.BackColor = System.Drawing.SystemColors.Control;
            this.Controls.Add(this._colorButton);
            this.Controls.Add(this._customColorCheckBox);
            this.Controls.Add(this.CustomPanelSettingsCheckBox);
            this.Controls.Add(this.alignmentComboBox);
            this.Controls.Add(this.fontSizeBox);
            this.Controls.Add(this.LyricsLabel);
            this.Margin = new System.Windows.Forms.Padding(2, 3, 2, 3);
            this.Name = "LRCSettings";
            this.Size = new System.Drawing.Size(557, 112);
            this.Load += new System.EventHandler(this.LRCSettings_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label LyricsLabel;
        private System.Windows.Forms.TextBox fontSizeBox;
        private System.Windows.Forms.ComboBox alignmentComboBox;
        private System.Windows.Forms.CheckBox CustomPanelSettingsCheckBox;
        private System.Windows.Forms.CheckBox _customColorCheckBox;
        private System.Windows.Forms.Button _colorButton;
    }
}
