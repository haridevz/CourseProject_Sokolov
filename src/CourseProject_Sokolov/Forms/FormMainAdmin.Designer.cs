namespace CourseProject_Sokolov.Forms
{
    partial class FormMainAdmin
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.tableRoot = new System.Windows.Forms.TableLayoutPanel();
            this.panelHeader = new System.Windows.Forms.Panel();
            this.labelUser = new System.Windows.Forms.Label();
            this.labelSubtitle = new System.Windows.Forms.Label();
            this.labelTitle = new System.Windows.Forms.Label();
            this.pictureLogo = new System.Windows.Forms.PictureBox();
            this.panelBody = new System.Windows.Forms.Panel();
            this.tableButtons = new System.Windows.Forms.TableLayoutPanel();
            this.buttonCategories = new System.Windows.Forms.Button();
            this.buttonUsers = new System.Windows.Forms.Button();
            this.buttonSettings = new System.Windows.Forms.Button();
            this.buttonSignOut = new System.Windows.Forms.Button();
            this.panelFooter = new System.Windows.Forms.Panel();
            this.labelHint = new System.Windows.Forms.Label();
            this.tableRoot.SuspendLayout();
            this.panelHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureLogo)).BeginInit();
            this.panelBody.SuspendLayout();
            this.tableButtons.SuspendLayout();
            this.panelFooter.SuspendLayout();
            this.SuspendLayout();
            this.tableRoot.ColumnCount = 1;
            this.tableRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableRoot.Controls.Add(this.panelHeader, 0, 0);
            this.tableRoot.Controls.Add(this.panelBody, 0, 1);
            this.tableRoot.Controls.Add(this.panelFooter, 0, 2);
            this.tableRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableRoot.Location = new System.Drawing.Point(0, 0);
            this.tableRoot.Margin = new System.Windows.Forms.Padding(0);
            this.tableRoot.Name = "tableRoot";
            this.tableRoot.RowCount = 3;
            this.tableRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 112F));
            this.tableRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.tableRoot.Size = new System.Drawing.Size(820, 486);
            this.tableRoot.TabIndex = 0;
            this.panelHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(198)))), ((int)(((byte)(124)))), ((int)(((byte)(42)))));
            this.panelHeader.Controls.Add(this.labelUser);
            this.panelHeader.Controls.Add(this.labelSubtitle);
            this.panelHeader.Controls.Add(this.labelTitle);
            this.panelHeader.Controls.Add(this.pictureLogo);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelHeader.Location = new System.Drawing.Point(0, 0);
            this.panelHeader.Margin = new System.Windows.Forms.Padding(0);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Size = new System.Drawing.Size(820, 112);
            this.panelHeader.TabIndex = 0;
            this.labelUser.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.labelUser.BackColor = System.Drawing.Color.Transparent;
            this.labelUser.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.labelUser.ForeColor = System.Drawing.Color.White;
            this.labelUser.Location = new System.Drawing.Point(360, 24);
            this.labelUser.Name = "labelUser";
            this.labelUser.Size = new System.Drawing.Size(436, 60);
            this.labelUser.TabIndex = 3;
            this.labelUser.Text = "Системный администратор — ФИО";
            this.labelUser.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.labelSubtitle.AutoSize = true;
            this.labelSubtitle.BackColor = System.Drawing.Color.Transparent;
            this.labelSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.labelSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(240)))), ((int)(((byte)(222)))));
            this.labelSubtitle.Location = new System.Drawing.Point(117, 66);
            this.labelSubtitle.Name = "labelSubtitle";
            this.labelSubtitle.Size = new System.Drawing.Size(124, 17);
            this.labelSubtitle.TabIndex = 2;
            this.labelSubtitle.Text = "Сувенирная лавка";
            this.labelTitle.AutoSize = true;
            this.labelTitle.BackColor = System.Drawing.Color.Transparent;
            this.labelTitle.Font = new System.Drawing.Font("Segoe UI", 20F, System.Drawing.FontStyle.Bold);
            this.labelTitle.ForeColor = System.Drawing.Color.White;
            this.labelTitle.Location = new System.Drawing.Point(112, 22);
            this.labelTitle.Name = "labelTitle";
            this.labelTitle.Size = new System.Drawing.Size(190, 37);
            this.labelTitle.TabIndex = 1;
            this.labelTitle.Text = "Главное меню";
            this.pictureLogo.BackColor = System.Drawing.Color.Transparent;
            this.pictureLogo.Image = global::CourseProject_Sokolov.Properties.Resources.logo;
            this.pictureLogo.Location = new System.Drawing.Point(24, 20);
            this.pictureLogo.Name = "pictureLogo";
            this.pictureLogo.Size = new System.Drawing.Size(72, 72);
            this.pictureLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictureLogo.TabIndex = 0;
            this.pictureLogo.TabStop = false;
            this.panelBody.BackColor = System.Drawing.Color.White;
            this.panelBody.Controls.Add(this.tableButtons);
            this.panelBody.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelBody.Location = new System.Drawing.Point(0, 112);
            this.panelBody.Margin = new System.Windows.Forms.Padding(0);
            this.panelBody.Name = "panelBody";
            this.panelBody.Padding = new System.Windows.Forms.Padding(90, 20, 90, 16);
            this.panelBody.Size = new System.Drawing.Size(820, 328);
            this.panelBody.TabIndex = 1;
            this.tableButtons.ColumnCount = 1;
            this.tableButtons.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableButtons.Controls.Add(this.buttonCategories, 0, 0);
            this.tableButtons.Controls.Add(this.buttonUsers, 0, 1);
            this.tableButtons.Controls.Add(this.buttonSettings, 0, 2);
            this.tableButtons.Controls.Add(this.buttonSignOut, 0, 3);
            this.tableButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableButtons.Location = new System.Drawing.Point(90, 20);
            this.tableButtons.Margin = new System.Windows.Forms.Padding(0);
            this.tableButtons.Name = "tableButtons";
            this.tableButtons.RowCount = 4;
            this.tableButtons.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 25.0F));
            this.tableButtons.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 25.0F));
            this.tableButtons.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 25.0F));
            this.tableButtons.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 25.0F));
            this.tableButtons.Size = new System.Drawing.Size(640, 292);
            this.tableButtons.TabIndex = 0;
            this.buttonCategories.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttonCategories.Font = new System.Drawing.Font("Segoe UI", 12F);
            this.buttonCategories.Location = new System.Drawing.Point(3, 5);
            this.buttonCategories.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            this.buttonCategories.Name = "buttonCategories";
            this.buttonCategories.Size = new System.Drawing.Size(634, 63);
            this.buttonCategories.TabIndex = 0;
            this.buttonCategories.Text = "Категории";
            this.buttonCategories.UseVisualStyleBackColor = true;
            this.buttonCategories.Click += new System.EventHandler(this.buttonCategories_Click);
            this.buttonUsers.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttonUsers.Font = new System.Drawing.Font("Segoe UI", 12F);
            this.buttonUsers.Location = new System.Drawing.Point(3, 78);
            this.buttonUsers.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            this.buttonUsers.Name = "buttonUsers";
            this.buttonUsers.Size = new System.Drawing.Size(634, 63);
            this.buttonUsers.TabIndex = 1;
            this.buttonUsers.Text = "Пользователи";
            this.buttonUsers.UseVisualStyleBackColor = true;
            this.buttonUsers.Click += new System.EventHandler(this.buttonUsers_Click);
            this.buttonSettings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttonSettings.Font = new System.Drawing.Font("Segoe UI", 12F);
            this.buttonSettings.Location = new System.Drawing.Point(3, 151);
            this.buttonSettings.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            this.buttonSettings.Name = "buttonSettings";
            this.buttonSettings.Size = new System.Drawing.Size(634, 63);
            this.buttonSettings.TabIndex = 2;
            this.buttonSettings.Text = "Настройки";
            this.buttonSettings.UseVisualStyleBackColor = true;
            this.buttonSettings.Click += new System.EventHandler(this.buttonSettings_Click);
            this.buttonSignOut.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttonSignOut.Font = new System.Drawing.Font("Segoe UI", 12F);
            this.buttonSignOut.Location = new System.Drawing.Point(3, 224);
            this.buttonSignOut.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            this.buttonSignOut.Name = "buttonSignOut";
            this.buttonSignOut.Size = new System.Drawing.Size(634, 63);
            this.buttonSignOut.TabIndex = 3;
            this.buttonSignOut.Text = "Выйти из учетной записи";
            this.buttonSignOut.UseVisualStyleBackColor = true;
            this.buttonSignOut.Click += new System.EventHandler(this.buttonSignOut_Click);
            this.panelFooter.BackColor = System.Drawing.Color.White;
            this.panelFooter.Controls.Add(this.labelHint);
            this.panelFooter.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelFooter.Location = new System.Drawing.Point(0, 440);
            this.panelFooter.Margin = new System.Windows.Forms.Padding(0);
            this.panelFooter.Name = "panelFooter";
            this.panelFooter.Size = new System.Drawing.Size(820, 46);
            this.panelFooter.TabIndex = 2;
            this.labelHint.Dock = System.Windows.Forms.DockStyle.Fill;
            this.labelHint.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.labelHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(120)))), ((int)(((byte)(112)))), ((int)(((byte)(104)))));
            this.labelHint.Location = new System.Drawing.Point(0, 0);
            this.labelHint.Name = "labelHint";
            this.labelHint.Size = new System.Drawing.Size(820, 46);
            this.labelHint.TabIndex = 0;
            this.labelHint.Text = "Выход из программы выполняется с формы авторизации.";
            this.labelHint.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(820, 486);
            this.Controls.Add(this.tableRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.Icon = global::CourseProject_Sokolov.Properties.Resources.appIcon;
            this.MinimumSize = new System.Drawing.Size(740, 466);
            this.Name = "FormMainAdmin";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Главное меню (Системный администратор) — Сувенирная лавка";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FormMainAdmin_FormClosing);
            this.Load += new System.EventHandler(this.FormMainAdmin_Load);
            this.tableRoot.ResumeLayout(false);
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureLogo)).EndInit();
            this.panelBody.ResumeLayout(false);
            this.tableButtons.ResumeLayout(false);
            this.panelFooter.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableRoot;
        private System.Windows.Forms.Panel panelHeader;
        private System.Windows.Forms.PictureBox pictureLogo;
        private System.Windows.Forms.Label labelTitle;
        private System.Windows.Forms.Label labelSubtitle;
        private System.Windows.Forms.Label labelUser;
        private System.Windows.Forms.Panel panelBody;
        private System.Windows.Forms.TableLayoutPanel tableButtons;
        private System.Windows.Forms.Button buttonCategories;
        private System.Windows.Forms.Button buttonUsers;
        private System.Windows.Forms.Button buttonSettings;
        private System.Windows.Forms.Button buttonSignOut;
        private System.Windows.Forms.Panel panelFooter;
        private System.Windows.Forms.Label labelHint;
    }
}
