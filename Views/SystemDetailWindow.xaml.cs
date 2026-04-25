using System.Windows;
using System.Windows.Input;

namespace SmartDeployTool.Views
{
    public partial class SystemDetailWindow : Window
    {
        public SystemDetailWindow()
        {
            InitializeComponent();

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) Close();
            };
        }
    }
}
