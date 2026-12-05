namespace ImageManager
{
    partial class IMain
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
            this.SelectedFolderButtonEdit = new System.Windows.Forms.TextBox();
            this.BrowseFolderButton = new System.Windows.Forms.Button();
            this.labelControl1 = new System.Windows.Forms.Label();
            this.SubFoldersCheckEdit = new System.Windows.Forms.CheckBox();
            this.labelControl2 = new System.Windows.Forms.Label();
            this.ConvertButton = new System.Windows.Forms.Button();
            this.progressBarControl1 = new System.Windows.Forms.ProgressBar();
            this.labelControl3 = new System.Windows.Forms.Label();
            this.ProgressLabel = new System.Windows.Forms.Label();
            this.CreaetLibrariesButton = new System.Windows.Forms.Button();
            this.FolderDialog = new System.Windows.Forms.FolderBrowserDialog();
            this.simpleButton1 = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // SelectedFolderButtonEdit
            // 
            this.SelectedFolderButtonEdit.Location = new System.Drawing.Point(113, 12);
            this.SelectedFolderButtonEdit.Name = "SelectedFolderButtonEdit";
            this.SelectedFolderButtonEdit.Size = new System.Drawing.Size(152, 20);
            this.SelectedFolderButtonEdit.TabIndex = 1;
            this.SelectedFolderButtonEdit.Text = "C:\\Zircon Server\\Data Works\\Test";
            // 
            // BrowseFolderButton
            // 
            this.BrowseFolderButton.Location = new System.Drawing.Point(269, 11);
            this.BrowseFolderButton.Name = "BrowseFolderButton";
            this.BrowseFolderButton.Size = new System.Drawing.Size(28, 22);
            this.BrowseFolderButton.TabIndex = 10;
            this.BrowseFolderButton.Text = "...";
            this.BrowseFolderButton.UseVisualStyleBackColor = true;
            this.BrowseFolderButton.Click += new System.EventHandler(this.BrowseFolderButton_Click);
            // 
            // labelControl1
            // 
            this.labelControl1.AutoSize = true;
            this.labelControl1.Location = new System.Drawing.Point(41, 15);
            this.labelControl1.Name = "labelControl1";
            this.labelControl1.Size = new System.Drawing.Size(66, 13);
            this.labelControl1.TabIndex = 2;
            this.labelControl1.Text = "Select Folder:";
            // 
            // SubFoldersCheckEdit
            // 
            this.SubFoldersCheckEdit.Location = new System.Drawing.Point(113, 38);
            this.SubFoldersCheckEdit.Name = "SubFoldersCheckEdit";
            this.SubFoldersCheckEdit.Size = new System.Drawing.Size(75, 19);
            this.SubFoldersCheckEdit.TabIndex = 3;
            this.SubFoldersCheckEdit.UseVisualStyleBackColor = true;
            // 
            // labelControl2
            // 
            this.labelControl2.AutoSize = true;
            this.labelControl2.Location = new System.Drawing.Point(12, 41);
            this.labelControl2.Name = "labelControl2";
            this.labelControl2.Size = new System.Drawing.Size(95, 13);
            this.labelControl2.TabIndex = 4;
            this.labelControl2.Text = "Include SubFolders:";
            // 
            // ConvertButton
            // 
            this.ConvertButton.Location = new System.Drawing.Point(113, 63);
            this.ConvertButton.Name = "ConvertButton";
            this.ConvertButton.Size = new System.Drawing.Size(184, 23);
            this.ConvertButton.TabIndex = 5;
            this.ConvertButton.Text = "Convert Libraries";
            this.ConvertButton.UseVisualStyleBackColor = true;
            this.ConvertButton.Click += new System.EventHandler(this.ConvertLibrariesButton_Click);
            // 
            // progressBarControl1
            // 
            this.progressBarControl1.Location = new System.Drawing.Point(12, 152);
            this.progressBarControl1.Name = "progressBarControl1";
            this.progressBarControl1.Size = new System.Drawing.Size(297, 18);
            this.progressBarControl1.TabIndex = 6;
            // 
            // labelControl3
            // 
            this.labelControl3.AutoSize = true;
            this.labelControl3.Location = new System.Drawing.Point(12, 133);
            this.labelControl3.Name = "labelControl3";
            this.labelControl3.Size = new System.Drawing.Size(46, 13);
            this.labelControl3.TabIndex = 7;
            this.labelControl3.Text = "Progress:";
            // 
            // ProgressLabel
            // 
            this.ProgressLabel.AutoSize = true;
            this.ProgressLabel.Location = new System.Drawing.Point(64, 133);
            this.ProgressLabel.Name = "ProgressLabel";
            this.ProgressLabel.Size = new System.Drawing.Size(41, 13);
            this.ProgressLabel.TabIndex = 8;
            this.ProgressLabel.Text = "<None>";
            // 
            // CreaetLibrariesButton
            // 
            this.CreaetLibrariesButton.Location = new System.Drawing.Point(113, 92);
            this.CreaetLibrariesButton.Name = "CreaetLibrariesButton";
            this.CreaetLibrariesButton.Size = new System.Drawing.Size(184, 23);
            this.CreaetLibrariesButton.TabIndex = 0;
            this.CreaetLibrariesButton.Text = "Create Libraries";
            this.CreaetLibrariesButton.UseVisualStyleBackColor = true;
            this.CreaetLibrariesButton.Click += new System.EventHandler(this.CreaetLibrariesButton_Click);
            // 
            // FolderDialog
            // 
            this.FolderDialog.SelectedPath = "C:\\Zircon Server\\Data Works\\Test";
            // 
            // simpleButton1
            // 
            this.simpleButton1.Location = new System.Drawing.Point(32, 92);
            this.simpleButton1.Name = "simpleButton1";
            this.simpleButton1.Size = new System.Drawing.Size(75, 23);
            this.simpleButton1.TabIndex = 9;
            this.simpleButton1.Text = "simpleButton1";
            this.simpleButton1.UseVisualStyleBackColor = true;
            this.simpleButton1.Click += new System.EventHandler(this.simpleButton1_Click);
            // 
            // IMain
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(321, 182);
            this.Controls.Add(this.simpleButton1);
            this.Controls.Add(this.ProgressLabel);
            this.Controls.Add(this.labelControl3);
            this.Controls.Add(this.progressBarControl1);
            this.Controls.Add(this.ConvertButton);
            this.Controls.Add(this.labelControl2);
            this.Controls.Add(this.SubFoldersCheckEdit);
            this.Controls.Add(this.labelControl1);
            this.Controls.Add(this.BrowseFolderButton);
            this.Controls.Add(this.SelectedFolderButtonEdit);
            this.Controls.Add(this.CreaetLibrariesButton);
            this.Name = "IMain";
            this.Text = "Image Manager";
            this.Load += new System.EventHandler(this.IMain_Load);
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.TextBox SelectedFolderButtonEdit;
        private System.Windows.Forms.Button BrowseFolderButton;
        private System.Windows.Forms.Label labelControl1;
        private System.Windows.Forms.CheckBox SubFoldersCheckEdit;
        private System.Windows.Forms.Label labelControl2;
        private System.Windows.Forms.Button ConvertButton;
        private System.Windows.Forms.ProgressBar progressBarControl1;
        private System.Windows.Forms.Label labelControl3;
        private System.Windows.Forms.Label ProgressLabel;
        private System.Windows.Forms.Button CreaetLibrariesButton;
        private System.Windows.Forms.FolderBrowserDialog FolderDialog;
        private System.Windows.Forms.Button simpleButton1;
    }
}
