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
﻿using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MusicBeePlugin.Enhanced_lyrics
{

    public partial class LRCSettings : UserControl
    {
        private string _font = "Lucida Sans";
        private int _fontSize = 10;
        private FontStyle _fontStyle = FontStyle.Regular;
        private Color _activeColor = Color.Black;
        private Color _defaultCheckBoxForeColor;
        private bool _initializing;
        public event Action<string, int, FontStyle> FontSelectionChanged;
        public event Action<Color, bool> ActiveColorChanged;
        public event Action<bool> CustomPanelSettingsChanged;
        public event Action<StringAlignment> LyricsAlignmentChanged;
        public event Action<bool> VerseBasedAlignmentChanged;
        public event Action<bool> AnimationEnabledChanged;
        public event Action<bool> WordAnimationEnabledChanged;

        public LRCSettings()
            : this(
                "Lucida Sans",
                10,
                SystemColors.Control,
                FontStyle.Regular,
                Color.Black,
                false,
                false,
                StringAlignment.Center,
                false,
                true,
                true)
        {
        }

        public LRCSettings(
            string font,
            int fontSize,
            Color bgColor,
            FontStyle fontStyle,
            Color activeColor,
            bool useCustomColor,
            bool useCustomPanelSettings,
            StringAlignment lyricsAlignment,
            bool verseBasedAlignment,
            bool animationEnabled,
            bool wordAnimationEnabled
            )
        {
            InitializeComponent();
            _defaultCheckBoxForeColor = CustomColorCheckBox.ForeColor;
            this.BackColor = bgColor;
            LyricsLabel.BackColor = Color.Transparent;
            fontSizeBox.BackColor = bgColor;
            CustomColorCheckBox.UseVisualStyleBackColor = false;
            CustomColorCheckBox.BackColor = bgColor;
            _initializing = true;
            _font = font;
            _fontSize = fontSize;
            _fontStyle = fontStyle;
            _activeColor = activeColor;

            PreviewFontStyle();

            alignmentComboBox.SelectedIndex = GetAlignmentIndex(lyricsAlignment, verseBasedAlignment);
            CustomColorCheckBox.Checked = useCustomColor;
            CustomColorCheckBox.ForeColor = useCustomColor
                ? activeColor
                : _defaultCheckBoxForeColor;
            CustomPanelSettingsCheckBox.Checked = useCustomPanelSettings;
            CustomColorCheckBox.Enabled = useCustomPanelSettings;
            CheckAnimBox.Checked = animationEnabled;
            CheckWordAnimBox.Checked = wordAnimationEnabled;
            _initializing = false;
        }

        private void PreviewFontStyle()
        {
            fontSizeBox.Text = $"{_font}, {_fontStyle}, {_fontSize}pt";

        }

        private static int GetAlignmentIndex(StringAlignment alignment, bool verseBasedAlignment)
        {
            if (verseBasedAlignment)
            {
                return 3;
            }

            switch (alignment)
            {
                case StringAlignment.Near:
                    return 1;
                case StringAlignment.Far:
                    return 2;
                default:
                    return 0;
            }
        }

        private void AlignmentComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_initializing)
            {
                return;
            }

            bool verseBasedAlignment = alignmentComboBox.SelectedIndex == 3;
            StringAlignment alignment;
            switch (alignmentComboBox.SelectedIndex)
            {
                case 1:
                    alignment = StringAlignment.Near;
                    break;
                case 2:
                    alignment = StringAlignment.Far;
                    break;
                default:
                    alignment = StringAlignment.Center;
                    break;
            }

            VerseBasedAlignmentChanged?.Invoke(verseBasedAlignment);
            LyricsAlignmentChanged?.Invoke(alignment);
        }

        private void LRCSettings_Load(object sender, EventArgs e)
        {

        }

        private void LyricsLabel_Click(object sender, EventArgs e)
        {

        }

        private void FontSelctor_Click(object sender, EventArgs e)
        {
            using (FontDialog fontDialog = new FontDialog())
            using (Font currentFont = new Font(_font, _fontSize, _fontStyle))
            {
                fontDialog.Font = currentFont;

                if (fontDialog.ShowDialog() == DialogResult.OK)
                {
                    using (Font selectedFont = fontDialog.Font)
                    {
                        _font = selectedFont.Name;
                        _fontSize = (int)selectedFont.Size;
                        _fontStyle = selectedFont.Style;
                    }

                    PreviewFontStyle();
                    FontSelectionChanged?.Invoke(_font, _fontSize, _fontStyle);
                }
            }

        }

        private void FontSizeBox_TextChanged(object sender, EventArgs e)
        {

        }

        private void CustomColorCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (_initializing)
            {
                return;
            }

            if (CustomColorCheckBox.Checked)
            {
                using (ColorDialog colorDialog = new ColorDialog())
                {
                    colorDialog.Color = _activeColor;
                    colorDialog.FullOpen = true;

                    if (colorDialog.ShowDialog() == DialogResult.OK)
                    {
                        _activeColor = colorDialog.Color;
                        CustomColorCheckBox.ForeColor = _activeColor;
                        ActiveColorChanged?.Invoke(_activeColor, true);
                    }
                    else
                    {
                        _initializing = true;
                        CustomColorCheckBox.Checked = false;
                        CustomColorCheckBox.ForeColor = _defaultCheckBoxForeColor;
                        _initializing = false;
                    }
                }
            }
            else
            {
                CustomColorCheckBox.ForeColor = _defaultCheckBoxForeColor;
                ActiveColorChanged?.Invoke(_activeColor, false);
            }

        }

        private void CustomPanelSettingsCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            bool useCustomPanelSettings = CustomPanelSettingsCheckBox.Checked;
            CustomColorCheckBox.Enabled = useCustomPanelSettings;
            if (!_initializing)
            {
                CustomPanelSettingsChanged?.Invoke(useCustomPanelSettings);
            }
        }

        private void CheckAnimBox_CheckedChanged(object sender, EventArgs e)
        {
            if (_initializing)
            {
                return;
            }

            AnimationEnabledChanged?.Invoke(CheckAnimBox.Checked);
        }

        private void CheckWordAnimBox_CheckedChanged(object sender, EventArgs e)
        {
            if (_initializing)
            {
                return;
            }

            WordAnimationEnabledChanged?.Invoke(CheckWordAnimBox.Checked);
        }
    }
}
