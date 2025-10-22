using System.Windows;
using GitLabOfflineSync.ViewModels;

namespace GitLabOfflineSync.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}