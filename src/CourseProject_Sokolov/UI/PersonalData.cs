using System;
using System.Text;

namespace CourseProject_Sokolov.UI
{
    internal static class PersonalData
    {
        public static string FormatPhone(string digits)
        {
            string clean = OnlyDigits(digits);
            if (clean.Length != 10) return digits ?? string.Empty;

            return "+7 (" + clean.Substring(0, 3) + ") " +
                   clean.Substring(3, 3) + "-" +
                   clean.Substring(6, 2) + "-" +
                   clean.Substring(8, 2);
        }

        public static string MaskPhone(string digits)
        {
            string clean = OnlyDigits(digits);
            if (clean.Length != 10) return digits ?? string.Empty;

            return "+7 (" + clean.Substring(0, 3) + ") ***-**-" + clean.Substring(8, 2);
        }

        public static string ShortName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return string.Empty;

            string[] parts = fullName.Trim().Split(new[] { ' ' },
                                                   StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return fullName;

            var builder = new StringBuilder(parts[0]);
            for (int i = 1; i < parts.Length && i < 3; i++)
                builder.Append(' ').Append(char.ToUpper(parts[i][0])).Append('.');
            return builder.ToString();
        }

        public static string OnlyDigits(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var builder = new StringBuilder(value.Length);
            foreach (char c in value)
                if (c >= '0' && c <= '9')
                    builder.Append(c);
            return builder.ToString();
        }

        public static bool IsValidPhone(string value)
        {
            string clean = OnlyDigits(value);
            return clean.Length == 10 && clean[0] != '0';
        }
    }
}
