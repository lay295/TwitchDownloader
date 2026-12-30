using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls;

namespace TwitchDownloaderWPF.Extensions
{
    public static class TextBoxExtensions
    {
        public static bool TryInsertAtCaret([AllowNull] this TextBox textBox, string textToInsert)
        {
            if (textBox is null || string.IsNullOrEmpty(textToInsert))
            {
                return false;
            }

            var selectionStart = textBox.SelectionStart;
            if (selectionStart < 0)
            {
                return false;
            }

            if (textBox.IsSelectionActive)
            {
                textBox.Text = textBox.Text.Remove(selectionStart, textBox.SelectionLength);
            }

            textBox.Text = textBox.Text.Insert(selectionStart, textToInsert);
            textBox.CaretIndex = selectionStart + textToInsert.Length;
            return true;
        }
    }
}