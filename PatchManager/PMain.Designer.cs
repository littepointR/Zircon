namespace PatchManager
{
    partial class PMain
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

        private void InitializeComponent()
        {
            this.labelControl1 = new System.Windows.Forms.Label();
            this.CleanClientButtonEdit = new System.Windows.Forms.TextBox();
            this.BrowseCleanClientButton = new System.Windows.Forms.Button();
            this.labelControl2 = new System.Windows.Forms.Label();
            this.UsernameTextEdit = new System.Windows.Forms.TextBox();
            this.UseLoginCheckEdit = new System.Windows.Forms.CheckBox();
            this.labelControl3 = new System.Windows.Forms.Label();
            this.labelControl4 = new System.Windows.Forms.Label();
            this.labelControl5 = new System.Windows.Forms.Label();
            this.HostTextEdit = new System.Windows.Forms.TextBox();
            this.PasswordTextEdit = new System.Windows.Forms.TextBox();
            this.UploadPatchButton = new System.Windows.Forms.Button();
            this.labelControl6 = new System.Windows.Forms.Label();
            this.StatusLabel = new System.Windows.Forms.Label();
            this.labelControl8 = new System.Windows.Forms.Label();
            this.UploadSizeLabel = new System.Windows.Forms.Label();
            this.TotalProgressBar = new System.Windows.Forms.ProgressBar();
            this.UploadSpeedLabel = new System.Windows.Forms.Label();
            this.labelControl10 = new System.Windows.Forms.Label();
            this.FolderDialog = new System.Windows.Forms.FolderBrowserDialog();
            this.ProtocolDropDown = new System.Windows.Forms.ComboBox();
            this.labelControl7 = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // labelControl1
            // 
            this.labelControl1.AutoSize = true;
            this.labelControl1.Location = new System.Drawing.Point(12, 15);
            this.labelControl1.Name = "labelControl1";
            this.labelControl1.Size = new System.Drawing.Size(61, 13);
            this.labelControl1.TabIndex = 0;
            this.labelControl1.Text = "Clean Client:";
            // 
            // CleanClientButtonEdit
            // 
            this.CleanClientButtonEdit.Location = new System.Drawing.Point(79, 12);
            this.CleanClientButtonEdit.Name = "CleanClientButtonEdit";
            this.CleanClientButtonEdit.Size = new System.Drawing.Size(201, 20);
            this.CleanClientButtonEdit.TabIndex = 1;
            this.CleanClientButtonEdit.TextChanged += new System.EventHandler(this.CleanClientButtonEdit_TextChanged);
            // 
            // BrowseCleanClientButton
            // 
            this.BrowseCleanClientButton.Location = new System.Drawing.Point(284, 11);
            this.BrowseCleanClientButton.Name = "BrowseCleanClientButton";
            this.BrowseCleanClientButton.Size = new System.Drawing.Size(28, 22);
            this.BrowseCleanClientButton.TabIndex = 20;
            this.BrowseCleanClientButton.Text = "...";
            this.BrowseCleanClientButton.UseVisualStyleBackColor = true;
            this.BrowseCleanClientButton.Click += new System.EventHandler(this.BrowseCleanClientButton_Click);
            // 
            // labelControl2
            // 
            this.labelControl2.AutoSize = true;
            this.labelControl2.Location = new System.Drawing.Point(47, 41);
            this.labelControl2.Name = "labelControl2";
            this.labelControl2.Size = new System.Drawing.Size(26, 13);
            this.labelControl2.TabIndex = 2;
            this.labelControl2.Text = "Host:";
            // 
            // UsernameTextEdit
            // 
            this.UsernameTextEdit.Location = new System.Drawing.Point(79, 117);
            this.UsernameTextEdit.Name = "UsernameTextEdit";
            this.UsernameTextEdit.Size = new System.Drawing.Size(233, 20);
            this.UsernameTextEdit.TabIndex = 3;
            this.UsernameTextEdit.TextChanged += new System.EventHandler(this.UsernameTextEdit_TextChanged);
            // 
            // UseLoginCheckEdit
            // 
            this.UseLoginCheckEdit.Location = new System.Drawing.Point(79, 92);
            this.UseLoginCheckEdit.Name = "UseLoginCheckEdit";
            this.UseLoginCheckEdit.Size = new System.Drawing.Size(75, 19);
            this.UseLoginCheckEdit.TabIndex = 4;
            this.UseLoginCheckEdit.UseVisualStyleBackColor = true;
            this.UseLoginCheckEdit.CheckedChanged += new System.EventHandler(this.UseLoginCheckEdit_CheckedChanged);
            // 
            // labelControl3
            // 
            this.labelControl3.AutoSize = true;
            this.labelControl3.Location = new System.Drawing.Point(23, 95);
            this.labelControl3.Name = "labelControl3";
            this.labelControl3.Size = new System.Drawing.Size(50, 13);
            this.labelControl3.TabIndex = 5;
            this.labelControl3.Text = "Use Login:";
            // 
            // labelControl4
            // 
            this.labelControl4.AutoSize = true;
            this.labelControl4.Location = new System.Drawing.Point(21, 120);
            this.labelControl4.Name = "labelControl4";
            this.labelControl4.Size = new System.Drawing.Size(52, 13);
            this.labelControl4.TabIndex = 6;
            this.labelControl4.Text = "Username:";
            // 
            // labelControl5
            // 
            this.labelControl5.AutoSize = true;
            this.labelControl5.Location = new System.Drawing.Point(23, 146);
            this.labelControl5.Name = "labelControl5";
            this.labelControl5.Size = new System.Drawing.Size(50, 13);
            this.labelControl5.TabIndex = 7;
            this.labelControl5.Text = "Password:";
            // 
            // HostTextEdit
            // 
            this.HostTextEdit.Location = new System.Drawing.Point(79, 38);
            this.HostTextEdit.Name = "HostTextEdit";
            this.HostTextEdit.Size = new System.Drawing.Size(233, 20);
            this.HostTextEdit.TabIndex = 8;
            this.HostTextEdit.TextChanged += new System.EventHandler(this.HostTextEdit_TextChanged);
            // 
            // PasswordTextEdit
            // 
            this.PasswordTextEdit.Location = new System.Drawing.Point(79, 143);
            this.PasswordTextEdit.Name = "PasswordTextEdit";
            this.PasswordTextEdit.PasswordChar = '*';
            this.PasswordTextEdit.Size = new System.Drawing.Size(233, 20);
            this.PasswordTextEdit.TabIndex = 9;
            this.PasswordTextEdit.TextChanged += new System.EventHandler(this.PasswordTextEdit_TextChanged);
            // 
            // UploadPatchButton
            // 
            this.UploadPatchButton.Location = new System.Drawing.Point(79, 169);
            this.UploadPatchButton.Name = "UploadPatchButton";
            this.UploadPatchButton.Size = new System.Drawing.Size(233, 23);
            this.UploadPatchButton.TabIndex = 10;
            this.UploadPatchButton.Text = "Upload Patch";
            this.UploadPatchButton.UseVisualStyleBackColor = true;
            this.UploadPatchButton.Click += new System.EventHandler(this.UploadPatchButton_Click);
            // 
            // labelControl6
            // 
            this.labelControl6.AutoSize = true;
            this.labelControl6.Location = new System.Drawing.Point(14, 210);
            this.labelControl6.Name = "labelControl6";
            this.labelControl6.Size = new System.Drawing.Size(35, 13);
            this.labelControl6.TabIndex = 11;
            this.labelControl6.Text = "Status:";
            // 
            // StatusLabel
            // 
            this.StatusLabel.AutoSize = true;
            this.StatusLabel.Location = new System.Drawing.Point(55, 210);
            this.StatusLabel.Name = "StatusLabel";
            this.StatusLabel.Size = new System.Drawing.Size(41, 13);
            this.StatusLabel.TabIndex = 12;
            this.StatusLabel.Text = "<None>";
            // 
            // labelControl8
            // 
            this.labelControl8.AutoSize = true;
            this.labelControl8.Location = new System.Drawing.Point(12, 229);
            this.labelControl8.Name = "labelControl8";
            this.labelControl8.Size = new System.Drawing.Size(37, 13);
            this.labelControl8.TabIndex = 13;
            this.labelControl8.Text = "Upload:";
            // 
            // UploadSizeLabel
            // 
            this.UploadSizeLabel.AutoSize = true;
            this.UploadSizeLabel.Location = new System.Drawing.Point(55, 229);
            this.UploadSizeLabel.Name = "UploadSizeLabel";
            this.UploadSizeLabel.Size = new System.Drawing.Size(41, 13);
            this.UploadSizeLabel.TabIndex = 14;
            this.UploadSizeLabel.Text = "<None>";
            // 
            // TotalProgressBar
            // 
            this.TotalProgressBar.Location = new System.Drawing.Point(12, 248);
            this.TotalProgressBar.Maximum = 100;
            this.TotalProgressBar.Name = "TotalProgressBar";
            this.TotalProgressBar.Size = new System.Drawing.Size(300, 18);
            this.TotalProgressBar.TabIndex = 15;
            // 
            // UploadSpeedLabel
            // 
            this.UploadSpeedLabel.AutoSize = true;
            this.UploadSpeedLabel.Location = new System.Drawing.Point(262, 229);
            this.UploadSpeedLabel.Name = "UploadSpeedLabel";
            this.UploadSpeedLabel.Size = new System.Drawing.Size(41, 13);
            this.UploadSpeedLabel.TabIndex = 17;
            this.UploadSpeedLabel.Text = "<None>";
            // 
            // labelControl10
            // 
            this.labelControl10.AutoSize = true;
            this.labelControl10.Location = new System.Drawing.Point(222, 229);
            this.labelControl10.Name = "labelControl10";
            this.labelControl10.Size = new System.Drawing.Size(34, 13);
            this.labelControl10.TabIndex = 16;
            this.labelControl10.Text = "Speed:";
            // 
            // ProtocolDropDown
            // 
            this.ProtocolDropDown.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.ProtocolDropDown.FormattingEnabled = true;
            this.ProtocolDropDown.Items.AddRange(new object[] { "Ftp", "SFtp" });
            this.ProtocolDropDown.Location = new System.Drawing.Point(79, 65);
            this.ProtocolDropDown.Name = "ProtocolDropDown";
            this.ProtocolDropDown.Size = new System.Drawing.Size(100, 21);
            this.ProtocolDropDown.TabIndex = 18;
            this.ProtocolDropDown.SelectedIndexChanged += new System.EventHandler(this.ProtocolDropDown_SelectedIndexChanged);
            // 
            // labelControl7
            // 
            this.labelControl7.AutoSize = true;
            this.labelControl7.Location = new System.Drawing.Point(30, 68);
            this.labelControl7.Name = "labelControl7";
            this.labelControl7.Size = new System.Drawing.Size(43, 13);
            this.labelControl7.TabIndex = 19;
            this.labelControl7.Text = "Protocol:";
            // 
            // PMain
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(325, 276);
            this.Controls.Add(this.labelControl7);
            this.Controls.Add(this.ProtocolDropDown);
            this.Controls.Add(this.UploadSpeedLabel);
            this.Controls.Add(this.labelControl10);
            this.Controls.Add(this.TotalProgressBar);
            this.Controls.Add(this.UploadSizeLabel);
            this.Controls.Add(this.labelControl8);
            this.Controls.Add(this.StatusLabel);
            this.Controls.Add(this.labelControl6);
            this.Controls.Add(this.UploadPatchButton);
            this.Controls.Add(this.PasswordTextEdit);
            this.Controls.Add(this.HostTextEdit);
            this.Controls.Add(this.labelControl5);
            this.Controls.Add(this.labelControl4);
            this.Controls.Add(this.labelControl3);
            this.Controls.Add(this.UseLoginCheckEdit);
            this.Controls.Add(this.UsernameTextEdit);
            this.Controls.Add(this.labelControl2);
            this.Controls.Add(this.BrowseCleanClientButton);
            this.Controls.Add(this.CleanClientButtonEdit);
            this.Controls.Add(this.labelControl1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Name = "PMain";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Patch Manager";
            this.TopMost = true;
            this.Load += new System.EventHandler(this.PMain_Load);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.Label labelControl1;
        private System.Windows.Forms.TextBox CleanClientButtonEdit;
        private System.Windows.Forms.Button BrowseCleanClientButton;
        private System.Windows.Forms.Label labelControl2;
        private System.Windows.Forms.TextBox UsernameTextEdit;
        private System.Windows.Forms.CheckBox UseLoginCheckEdit;
        private System.Windows.Forms.Label labelControl3;
        private System.Windows.Forms.Label labelControl4;
        private System.Windows.Forms.Label labelControl5;
        private System.Windows.Forms.TextBox HostTextEdit;
        private System.Windows.Forms.TextBox PasswordTextEdit;
        private System.Windows.Forms.Button UploadPatchButton;
        private System.Windows.Forms.Label labelControl6;
        private System.Windows.Forms.Label StatusLabel;
        private System.Windows.Forms.Label labelControl8;
        private System.Windows.Forms.Label UploadSizeLabel;
        private System.Windows.Forms.ProgressBar TotalProgressBar;
        private System.Windows.Forms.Label UploadSpeedLabel;
        private System.Windows.Forms.Label labelControl10;
        private System.Windows.Forms.FolderBrowserDialog FolderDialog;
        private System.Windows.Forms.ComboBox ProtocolDropDown;
        private System.Windows.Forms.Label labelControl7;
    }
}
