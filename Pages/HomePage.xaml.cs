using System.Windows.Controls;

namespace TaskbarLumos.Pages
{
    public partial class HomePage : Page
    {
        public HomePage()
        {
            InitializeComponent();
        }

        public void UpdateStatus(string status)
        {
            StatusText.Text = status;
        }
    }
}
