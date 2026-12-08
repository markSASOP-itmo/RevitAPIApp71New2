using RevitAPIApp71.ViewModels;
using System.Windows;

namespace RevitAPIApp71.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            viewModel.RequestClose += ok => DialogResult = ok;
        }
    }
}
