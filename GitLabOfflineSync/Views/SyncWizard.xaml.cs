using System.Windows.Controls;
using GitLabOfflineSync.ViewModels;

namespace GitLabOfflineSync.Views
{
    /// <summary>
    /// SyncWizard.xaml 的交互逻辑
    /// </summary>
    public partial class SyncWizard : UserControl
    {
        public SyncWizard()
        {
            InitializeComponent();
        }

        public SyncWizard(SyncWizardViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }
    }
}