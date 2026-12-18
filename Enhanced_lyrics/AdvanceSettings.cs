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
using System;
using System.Drawing;
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{
    internal sealed partial class CustomViewSettingsForm : Form
    {
        private Color _activeColor;

        public CustomViewSettingsForm()
            : this(Color.Black, false, true, true)
        {
        }

        public CustomViewSettingsForm(
            Color activeColor,
            bool useCustomColor,
            bool animationEnabled,
            bool wordAnimationEnabled)
        {
            _activeColor = activeColor;
            InitializeComponent();

            _customColorCheckBox.Checked = useCustomColor;
            _colorButton.Enabled = useCustomColor;
            _lineAnimationCheckBox.Checked = animationEnabled;
            _wordAnimationCheckBox.Checked = wordAnimationEnabled;
        }

        public Color ActiveColor { get { return _activeColor; } }
        public bool UseCustomColor { get { return _customColorCheckBox.Checked; } }
        public bool AnimationEnabled { get { return _lineAnimationCheckBox.Checked; } }
        public bool WordAnimationEnabled { get { return _wordAnimationCheckBox.Checked; } }

        private void ChooseColor(object sender, EventArgs e)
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

        private void CustomColorCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            _colorButton.Enabled = _customColorCheckBox.Checked;
        }

        private void CustomViewSettingsForm_Load(object sender, EventArgs e)
        {

        }

        private void _lineAnimationCheckBox_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {

        }
    }
}
