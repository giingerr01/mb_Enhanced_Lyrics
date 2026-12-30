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

    public partial class LRCSettings : UserControl
    {
        private string _font = "Lucida Sans";
        private int _fontSize = 10;
        private FontStyle _fontStyle = FontStyle.Regular;
        private Color _activeColor = Color.Black;
        private bool _initializing;
        private bool _useCustomColor;
        public event Action<string, int, FontStyle> FontSelectionChanged;
        public event Action<Color, bool> ActiveColorChanged;
        public event Action<bool> CustomPanelSettingsChanged;
        public event Action<StringAlignment> LyricsAlignmentChanged;
        public event Action<bool> VerseBasedAlignmentChanged;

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
                false)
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
            bool verseBasedAlignment)
        {
            InitializeComponent();
            this.BackColor = bgColor;
            LyricsLabel.BackColor = Color.Transparent;
            fontSizeBox.BackColor = bgColor;
            _initializing = true;
            _font = font;
            _fontSize = fontSize;
            _fontStyle = fontStyle;
            _activeColor = activeColor;
            _useCustomColor = useCustomColor;

            PreviewFontStyle();

            alignmentComboBox.SelectedIndex = GetAlignmentIndex(lyricsAlignment, verseBasedAlignment);
            CustomPanelSettingsCheckBox.Checked = useCustomPanelSettings;
            _customColorCheckBox.Checked = useCustomColor;
            UpdateCustomColorControlState();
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

        private void ChooseActiveColor(object sender, EventArgs e)
        {
            if (!_colorButton.Enabled)
            {
                return;
            }

            using (var colorDialog = new ColorDialog
            {
                Color = _activeColor,
                FullOpen = true
            })
            {
                if (colorDialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                _activeColor = colorDialog.Color;
                ActiveColorChanged?.Invoke(_activeColor, _useCustomColor);
            }
        }

        private void CustomPanelSettingsCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            bool useCustomPanelSettings = CustomPanelSettingsCheckBox.Checked;
            UpdateCustomColorControlState();
            if (!_initializing)
            {
                CustomPanelSettingsChanged?.Invoke(useCustomPanelSettings);
            }
        }

        private void UpdateCustomColorControlState()
        {
            _customColorCheckBox.Enabled = CustomPanelSettingsCheckBox.Checked;
            _colorButton.Enabled = _customColorCheckBox.Enabled && _customColorCheckBox.Checked;
        }

        private void CustomColorCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            _useCustomColor = _customColorCheckBox.Checked;
            UpdateCustomColorControlState();
            if (!_initializing)
            {
                ActiveColorChanged?.Invoke(_activeColor, _useCustomColor);
            }
        }
    }
}
