using System;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace CourseProject_Sokolov.UI
{
    internal static class InputRules
    {
        private const string RussianLower = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";
        private const string RussianUpper = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ";
        private const string LatinLower = "abcdefghijklmnopqrstuvwxyz";
        private const string LatinUpper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string Digits = "0123456789";
        private const string LoginSpecials = "_-.@";

        public static void SwitchToRussian(object sender, EventArgs e)
        {
            SwitchLayout("ru");
        }

        public static void SwitchToEnglish(object sender, EventArgs e)
        {
            SwitchLayout("en");
        }

        private static void SwitchLayout(string twoLetterCode)
        {
            try
            {
                foreach (InputLanguage language in InputLanguage.InstalledInputLanguages)
                {
                    if (string.Equals(language.Culture.TwoLetterISOLanguageName,
                                      twoLetterCode, StringComparison.OrdinalIgnoreCase))
                    {
                        InputLanguage.CurrentInputLanguage = language;
                        return;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        public static void FullNameKeyPress(object sender, KeyPressEventArgs e)
        {
            Filter(sender, e, RussianLower + RussianUpper + "- ", true);
        }

        public static void LoginKeyPress(object sender, KeyPressEventArgs e)
        {
            Filter(sender, e, LatinLower + LatinUpper + Digits + LoginSpecials, false);
        }

        public static void DigitsKeyPress(object sender, KeyPressEventArgs e)
        {
            Filter(sender, e, Digits, false);
        }

        public static void DecimalKeyPress(object sender, KeyPressEventArgs e)
        {
            var box = sender as TextBox;
            if (char.IsControl(e.KeyChar)) return;

            if (e.KeyChar == ',' || e.KeyChar == '.')
            {
                e.KeyChar = ',';
                if (box != null && box.Text.IndexOf(',') >= 0) e.Handled = true;
                return;
            }
            if (Digits.IndexOf(e.KeyChar) < 0) e.Handled = true;
        }

        public static void ArticleKeyPress(object sender, KeyPressEventArgs e)
        {
            Filter(sender, e, LatinLower + LatinUpper + Digits + "-", false);
        }

        public static void ProductNameKeyPress(object sender, KeyPressEventArgs e)
        {
            Filter(sender, e, RussianLower + RussianUpper + LatinLower + LatinUpper +
                              Digits + "«»\".,-№ ", true);
        }

        public static void DescriptionKeyPress(object sender, KeyPressEventArgs e)
        {
            Filter(sender, e, RussianLower + RussianUpper + LatinLower + LatinUpper +
                              Digits + "«»\".,:;()-–—/%№ ", true);
        }

        private static void Filter(object sender, KeyPressEventArgs e, string allowed,
                                   bool blockDoubleSpace)
        {
            if (char.IsControl(e.KeyChar)) return;

            if (allowed.IndexOf(e.KeyChar) < 0)
            {
                e.Handled = true;
                return;
            }

            if (!blockDoubleSpace) return;
            if (e.KeyChar != ' ' && e.KeyChar != '-') return;

            var box = sender as TextBoxBase;
            if (box == null) return;

            int caret = box.SelectionStart;
            if (caret == 0)
            {
                e.Handled = true;
                return;
            }

            char previous = box.Text[caret - 1];
            if (previous == ' ' || previous == '-')
                e.Handled = true;
        }

        public static void CapitalizeWords(object sender, EventArgs e)
        {
            var box = sender as TextBox;
            if (box == null || box.Text.Length == 0) return;

            string formatted = CapitalizeWords(box.Text);
            if (formatted == box.Text) return;

            int caret = box.SelectionStart;
            box.Text = formatted;
            box.SelectionStart = Math.Min(caret, box.Text.Length);
        }

        public static void CapitalizeFirst(object sender, EventArgs e)
        {
            var box = sender as TextBox;
            if (box == null || box.Text.Length == 0) return;

            string formatted = CapitalizeFirst(box.Text);
            if (formatted == box.Text) return;

            int caret = box.SelectionStart;
            box.Text = formatted;
            box.SelectionStart = Math.Min(caret, box.Text.Length);
        }

        public static string CapitalizeWords(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            var builder = new StringBuilder(value.Length);
            bool startOfWord = true;
            foreach (char c in value)
            {
                builder.Append(startOfWord ? char.ToUpper(c, CultureInfo.CurrentCulture)
                                           : char.ToLower(c, CultureInfo.CurrentCulture));
                startOfWord = (c == ' ' || c == '-');
            }
            return builder.ToString();
        }

        public static string CapitalizeFirst(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return char.ToUpper(value[0], CultureInfo.CurrentCulture) + value.Substring(1);
        }

        public static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var builder = new StringBuilder(value.Length);
            bool previousSpace = false;
            foreach (char c in value.Trim())
            {
                bool isSpace = c == ' ';
                if (isSpace && previousSpace) continue;
                builder.Append(c);
                previousSpace = isSpace;
            }
            return builder.ToString();
        }
    }
}
