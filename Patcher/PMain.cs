using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Patcher
{
    public partial class PMain : Form
    {
        public PMain()
        {
            InitializeComponent();
        }

        public void SetCaption(string caption)
        {
            this.CaptionLabel.Text = caption;
        }

        public void SetDescription(string description)
        {
            this.DescriptionLabel.Text = description;
        }

        private async void PMain_Load(object sender, EventArgs e)
        {
            try
            {
                string patchFrom = Program.Arguments[0];
                string patchTo = Program.Arguments[1];

                SetDescription("Waiting 5 seconds Launcher to close...");

                await Task.Delay(TimeSpan.FromSeconds(5));

                if (File.Exists(patchTo))
                    File.Delete(patchTo);

                SetDescription("Updating Launcher...");

                await Task.Delay(TimeSpan.FromSeconds(3));

                File.Move(patchFrom, patchTo);
                Process.Start(patchTo);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Update Failed.");
            }

            Close();
        }
    }
}
