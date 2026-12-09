using System;
using System.Drawing;
using System.Windows.Forms;

namespace CourseProject_Sokolov.UI
{
    internal static class AppTheme
    {
        public const string AppName = "Сувенирная лавка";
        public const string FontFamily = "Segoe UI";

        public static readonly Color Background = Color.White;
        public static readonly Color Accent = Color.FromArgb(198, 124, 42);
        public static readonly Color AccentDark = Color.FromArgb(158, 96, 28);
        public static readonly Color AccentLight = Color.FromArgb(246, 233, 213);
        public static readonly Color Text = Color.FromArgb(38, 34, 30);
        public static readonly Color TextOnAccent = Color.White;
        public static readonly Color Muted = Color.FromArgb(120, 112, 104);
        public static readonly Color Danger = Color.FromArgb(176, 42, 42);
        public static readonly Color GridAlternate = Color.FromArgb(252, 249, 244);

        public static readonly Color StatusAccepted = Color.FromArgb(255, 255, 102);
        public static readonly Color StatusCompleted = Color.FromArgb(170, 255, 170);
        public static readonly Color StatusCancelled = Color.FromArgb(255, 182, 182);

        public static Font Regular(float size = 9.75f)
        {
            return new Font(FontFamily, size, FontStyle.Regular);
        }

        public static Font Bold(float size = 9.75f)
        {
            return new Font(FontFamily, size, FontStyle.Bold);
        }

        public static Color StatusColor(int statusId)
        {
            switch (statusId)
            {
                case Models.StatusId.Accepted: return StatusAccepted;
                case Models.StatusId.Completed: return StatusCompleted;
                case Models.StatusId.Cancelled: return StatusCancelled;
                default: return Background;
            }
        }

        public static readonly Color Disabled = Color.FromArgb(214, 210, 204);
        public static readonly Color DisabledText = Color.FromArgb(140, 136, 130);

        public static void MakePrimary(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = AccentDark;
            button.Cursor = Cursors.Hand;
            WatchEnabled(button, Accent, TextOnAccent);
        }

        public static void MakeSecondary(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Accent;
            button.FlatAppearance.MouseOverBackColor = AccentLight;
            button.Cursor = Cursors.Hand;
            WatchEnabled(button, Background, Text);
        }

        public static void InsertMenuButton(TableLayoutPanel buttons, Button signOut, string text, EventHandler click)
        {
            int row = buttons.GetRow(signOut);
            buttons.RowCount++;
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            foreach (RowStyle style in buttons.RowStyles)
                style.Height = 100F / buttons.RowCount;
            buttons.SetRow(signOut, row + 1);
            var button = new Button
            {
                Text = text, Dock = DockStyle.Fill, Margin = signOut.Margin, Font = signOut.Font,
                TabIndex = signOut.TabIndex
            };
            signOut.TabIndex++;
            MakeSecondary(button);
            button.Click += click;
            buttons.Controls.Add(button, 0, row);
        }

        private static void WatchEnabled(Button button, Color back, Color fore)
        {
            EventHandler apply = delegate
            {
                if (button.Enabled)
                {
                    button.BackColor = back;
                    button.ForeColor = fore;
                    button.FlatAppearance.BorderColor = Accent;
                    button.Cursor = Cursors.Hand;
                }
                else
                {
                    button.BackColor = Disabled;
                    button.ForeColor = DisabledText;
                    button.FlatAppearance.BorderColor = Disabled;
                    button.Cursor = Cursors.Default;
                }
            };

            button.EnabledChanged += apply;
            apply(button, EventArgs.Empty);
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.BackgroundColor = Background;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Accent;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = TextOnAccent;
            grid.ColumnHeadersDefaultCellStyle.Font = Bold();
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Accent;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 32;
            grid.AlternatingRowsDefaultCellStyle.BackColor = GridAlternate;
            grid.DefaultCellStyle.SelectionBackColor = AccentLight;
            grid.DefaultCellStyle.SelectionForeColor = Text;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.GridColor = Color.FromArgb(226, 216, 202);
            grid.RowTemplate.Height = 26;
        }
    }
}
