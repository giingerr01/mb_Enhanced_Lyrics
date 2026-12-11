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
using System.Drawing;
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{
    internal sealed class CustomViewSettingsForm : Form
    {
        private readonly CheckBox _customColorCheckBox;
        private readonly Button _colorButton;
        private readonly CheckBox _lineAnimationCheckBox;
        private readonly CheckBox _wordAnimationCheckBox;
        private Color _activeColor;

        public CustomViewSettingsForm(
            Color activeColor,
            bool useCustomColor,
            bool animationEnabled,
            bool wordAnimationEnabled)
        {
            _activeColor = activeColor;
            Text = "Custom View Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(360, 176);

            _customColorCheckBox = new CheckBox
            {
                AutoSize = true,
                Location = new Point(16, 16),
                Text = "Use a custom active-line color",
                Checked = useCustomColor
            };
            Controls.Add(_customColorCheckBox);

            _colorButton = new Button
            {
                Location = new Point(36, 44),
                Size = new Size(140, 26),
                Text = "Choose color...",
                Enabled = useCustomColor
            };
            _colorButton.Click += ChooseColor;
            Controls.Add(_colorButton);

            _lineAnimationCheckBox = new CheckBox
            {
                AutoSize = true,
                Location = new Point(16, 82),
                Text = "Enable line-by-line animation",
                Checked = animationEnabled
            };
            Controls.Add(_lineAnimationCheckBox);

            _wordAnimationCheckBox = new CheckBox
            {
                AutoSize = true,
                Location = new Point(16, 108),
                Text = "Enable word-by-word animation",
                Checked = wordAnimationEnabled
            };
            Controls.Add(_wordAnimationCheckBox);

            _customColorCheckBox.CheckedChanged += (sender, args) =>
                _colorButton.Enabled = _customColorCheckBox.Checked;

            var okButton = new Button
            {
                DialogResult = DialogResult.OK,
                Location = new Point(188, 140),
                Size = new Size(72, 26),
                Text = "OK"
            };
            Controls.Add(okButton);

            var cancelButton = new Button
            {
                DialogResult = DialogResult.Cancel,
                Location = new Point(268, 140),
                Size = new Size(76, 26),
                Text = "Cancel"
            };
            Controls.Add(cancelButton);
            AcceptButton = okButton;
            CancelButton = cancelButton;
        }

        public Color ActiveColor { get { return _activeColor; } }
        public bool UseCustomColor { get { return _customColorCheckBox.Checked; } }
        public bool AnimationEnabled { get { return _lineAnimationCheckBox.Checked; } }
        public bool WordAnimationEnabled { get { return _wordAnimationCheckBox.Checked; } }

        private void ChooseColor(object sender, System.EventArgs e)
        {
            using (var colorDialog = new ColorDialog
            {
                Color = _activeColor,
                FullOpen = true
            })
            {
                if (colorDialog.ShowDialog(this) == DialogResult.OK)
                {
                    _activeColor = colorDialog.Color;
                }
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // CustomViewSettingsForm
            // 
            this.BackColor = System.Drawing.SystemColors.InactiveCaption;
            this.ClientSize = new System.Drawing.Size(523, 183);
            this.Name = "CustomViewSettingsForm";
            this.ResumeLayout(false);

        }
    }
}
