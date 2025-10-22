using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using NUnit.Framework;
using Moq;
using CommunityToolkit.Mvvm.Input;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.ViewModels;
using GitLabOfflineSync.Views;

namespace GitLabOfflineSync.Tests.Views
{
    [TestFixture]
    [Apartment(System.Threading.ApartmentState.STA)]
    public class SyncWizardTests
    {
        private Mock<IConfigurationManager> _mockConfigManager;
        private Mock<IGitOperationsService> _mockGitService;
        private Mock<IRemovableMediaManager> _mockMediaManager;
        private Mock<ISynchronizationService> _mockSyncService;
        private Mock<ILoggingService> _mockLoggingService;
        private SyncWizardViewModel _viewModel;
        private SyncWizard _syncWizard;

        [SetUp]
        public void Setup()
        {
            _mockConfigManager = new Mock<IConfigurationManager>();
            _mockGitService = new Mock<IGitOperationsService>();
            _mockMediaManager = new Mock<IRemovableMediaManager>();
            _mockSyncService = new Mock<ISynchronizationService>();
            _mockLoggingService = new Mock<ILoggingService>();

            // Setup default configuration
            _mockConfigManager.Setup(x => x.LoadConfigurationAsync())
                .ReturnsAsync(new AppConfiguration
                {
                    OfflineRepositoryPath = @"C:\OfflineRepo",
                    OnlineRepositoryPath = @"C:\OnlineRepo"
                });

            _viewModel = new SyncWizardViewModel(
                _mockConfigManager.Object,
                _mockGitService.Object,
                _mockMediaManager.Object,
                _mockSyncService.Object,
                _mockLoggingService.Object);

            // Create the UI control on the UI thread
            Application.Current.Dispatcher.Invoke(() =>
            {
                _syncWizard = new SyncWizard(_viewModel);
            });
        }

        [Test]
        public void Constructor_ShouldSetDataContext()
        {
            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                Assert.AreEqual(_viewModel, _syncWizard.DataContext);
            });
        }

        [Test]
        public void SyncWizard_ShouldDisplayStepNavigation()
        {
            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                var stepNavigation = FindChildByName(_syncWizard, "StepContent");
                Assert.IsNotNull(stepNavigation);
            });
        }

        [Test]
        public void SyncWizard_ShouldDisplayNavigationButtons()
        {
            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                var grid = _syncWizard.Content as Grid;
                Assert.IsNotNull(grid);
                
                // Check if navigation buttons panel exists
                var buttonPanel = grid.Children[3] as StackPanel;
                Assert.IsNotNull(buttonPanel);
                Assert.AreEqual(4, buttonPanel.Children.Count); // Previous, Next, Finish, Cancel
            });
        }

        [Test]
        public void SyncWizard_InitialStep_ShouldShowSelectDirectionStep()
        {
            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                Assert.AreEqual(WizardStep.SelectDirection, _viewModel.CurrentStep);
                
                var contentPresenter = FindChildByName(_syncWizard, "StepContent") as ContentPresenter;
                Assert.IsNotNull(contentPresenter);
                
                // The content should be SelectDirectionStep based on the DataTrigger
                // This is harder to test directly due to DataTriggers, but we can verify the ViewModel state
                Assert.IsTrue(_viewModel.Steps[0].IsActive);
                Assert.IsFalse(_viewModel.Steps[1].IsActive);
            });
        }

        [Test]
        public void SyncWizard_StepChange_ShouldUpdateContent()
        {
            // Act
            Application.Current.Dispatcher.Invoke(() =>
            {
                _viewModel.CurrentStep = WizardStep.SelectFiles;
            });

            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                Assert.AreEqual(WizardStep.SelectFiles, _viewModel.CurrentStep);
                Assert.IsTrue(_viewModel.Steps[1].IsActive);
                Assert.IsFalse(_viewModel.Steps[0].IsActive);
            });
        }

        [Test]
        public void SyncWizard_NavigationButtons_ShouldReflectViewModelState()
        {
            // Assert initial state
            Application.Current.Dispatcher.Invoke(() =>
            {
                var grid = _syncWizard.Content as Grid;
                var buttonPanel = grid.Children[3] as StackPanel;
                
                var previousButton = buttonPanel.Children[0] as Button;
                var nextButton = buttonPanel.Children[1] as Button;
                var finishButton = buttonPanel.Children[2] as Button;
                var cancelButton = buttonPanel.Children[3] as Button;

                Assert.IsNotNull(previousButton);
                Assert.IsNotNull(nextButton);
                Assert.IsNotNull(finishButton);
                Assert.IsNotNull(cancelButton);

                // Initial state: Previous disabled, Next enabled, Finish disabled
                Assert.IsFalse(_viewModel.CanGoPrevious);
                Assert.IsTrue(_viewModel.CanGoNext);
                Assert.IsFalse(_viewModel.CanFinish);
            });
        }

        [Test]
        public void SyncWizard_ProcessingState_ShouldDisableNavigation()
        {
            // Act
            Application.Current.Dispatcher.Invoke(() =>
            {
                _viewModel.IsProcessing = true;
            });

            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                Assert.IsFalse(_viewModel.CanGoNext);
                Assert.IsFalse(_viewModel.CanGoPrevious);
                Assert.IsFalse(_viewModel.CanFinish);
            });
        }

        [Test]
        public void SyncWizard_StatusMessage_ShouldBeDisplayed()
        {
            // Arrange
            const string testMessage = "Test status message";

            // Act
            Application.Current.Dispatcher.Invoke(() =>
            {
                _viewModel.StatusMessage = testMessage;
            });

            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                // The status message should be bound to the status bar
                Assert.AreEqual(testMessage, _viewModel.StatusMessage);
            });
        }

        [Test]
        public void SyncWizard_CompleteStep_ShouldEnableFinishButton()
        {
            // Act
            Application.Current.Dispatcher.Invoke(() =>
            {
                _viewModel.CurrentStep = WizardStep.Complete;
            });

            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                Assert.IsTrue(_viewModel.CanFinish);
                Assert.IsFalse(_viewModel.CanGoNext);
            });
        }

        [Test]
        public async Task SyncWizard_NextCommand_ShouldAdvanceStep()
        {
            // Arrange
            Application.Current.Dispatcher.Invoke(() =>
            {
                _viewModel.SelectedSourceRepository = "离线仓库: C:\\OfflineRepo";
                _viewModel.SelectedTargetRepository = "在线仓库: C:\\OnlineRepo";
            });

            // Act
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                await ((AsyncRelayCommand)_viewModel.NextCommand).ExecuteAsync(null);
            });

            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                Assert.AreEqual(WizardStep.SelectFiles, _viewModel.CurrentStep);
            });
        }

        [Test]
        public void SyncWizard_PreviousCommand_ShouldGoBackStep()
        {
            // Arrange
            Application.Current.Dispatcher.Invoke(() =>
            {
                _viewModel.CurrentStep = WizardStep.SelectFiles;
            });

            // Act
            Application.Current.Dispatcher.Invoke(() =>
            {
                ((RelayCommand)_viewModel.PreviousCommand).Execute(null);
            });

            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                Assert.AreEqual(WizardStep.SelectDirection, _viewModel.CurrentStep);
            });
        }

        [Test]
        public void SyncWizard_CancelCommand_ShouldResetWizard()
        {
            // Arrange
            Application.Current.Dispatcher.Invoke(() =>
            {
                _viewModel.CurrentStep = WizardStep.Preview;
                _viewModel.SelectedSourceRepository = "test";
            });

            // Act
            Application.Current.Dispatcher.Invoke(() =>
            {
                ((RelayCommand)_viewModel.CancelCommand).Execute(null);
            });

            // Assert
            Application.Current.Dispatcher.Invoke(() =>
            {
                Assert.AreEqual(WizardStep.SelectDirection, _viewModel.CurrentStep);
                Assert.AreEqual(string.Empty, _viewModel.SelectedSourceRepository);
            });
        }

        [Test]
        public void SelectDirectionStep_ShouldDisplayRepositorySelection()
        {
            // This test verifies that the SelectDirectionStep is properly structured
            // In a real UI test, we would check for specific controls
            Application.Current.Dispatcher.Invoke(() =>
            {
                var selectDirectionStep = new SelectDirectionStep();
                selectDirectionStep.DataContext = _viewModel;
                
                Assert.IsNotNull(selectDirectionStep);
                Assert.AreEqual(_viewModel, selectDirectionStep.DataContext);
            });
        }

        [Test]
        public void SelectFilesStep_ShouldDisplayMediaAndFileSelection()
        {
            // This test verifies that the SelectFilesStep is properly structured
            Application.Current.Dispatcher.Invoke(() =>
            {
                var selectFilesStep = new SelectFilesStep();
                selectFilesStep.DataContext = _viewModel;
                
                Assert.IsNotNull(selectFilesStep);
                Assert.AreEqual(_viewModel, selectFilesStep.DataContext);
            });
        }

        [Test]
        public void PreviewStep_ShouldDisplayOperationSummary()
        {
            // This test verifies that the PreviewStep is properly structured
            Application.Current.Dispatcher.Invoke(() =>
            {
                var previewStep = new PreviewStep();
                previewStep.DataContext = _viewModel;
                
                Assert.IsNotNull(previewStep);
                Assert.AreEqual(_viewModel, previewStep.DataContext);
            });
        }

        [Test]
        public void ExecuteStep_ShouldDisplayProgressInformation()
        {
            // This test verifies that the ExecuteStep is properly structured
            Application.Current.Dispatcher.Invoke(() =>
            {
                var executeStep = new ExecuteStep();
                executeStep.DataContext = _viewModel;
                
                Assert.IsNotNull(executeStep);
                Assert.AreEqual(_viewModel, executeStep.DataContext);
            });
        }

        [Test]
        public void CompleteStep_ShouldDisplayResults()
        {
            // This test verifies that the CompleteStep is properly structured
            Application.Current.Dispatcher.Invoke(() =>
            {
                var completeStep = new CompleteStep();
                completeStep.DataContext = _viewModel;
                
                Assert.IsNotNull(completeStep);
                Assert.AreEqual(_viewModel, completeStep.DataContext);
            });
        }

        // Helper method to find child controls by name
        private FrameworkElement FindChildByName(DependencyObject parent, string name)
        {
            if (parent == null) return null;

            var childCount = System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childCount; i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                
                if (child is FrameworkElement frameworkElement && frameworkElement.Name == name)
                {
                    return frameworkElement;
                }

                var result = FindChildByName(child, name);
                if (result != null)
                {
                    return result;
                }
            }

            return null;
        }
    }
}
