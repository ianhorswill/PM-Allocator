using CommunityToolkit.Maui.Storage;
using PM_Allocator.Allocator;
using System.ComponentModel;
using System.Diagnostics;

namespace PM_Allocator.Pages
{
    public partial class MainPage : ContentPage
    {
        public static MainPage Singleton =null!;
        public static string Clingo => Singleton.ClingoPath.Text;

        public MainPage(MainPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
            ProjectDirectory.Text = Preferences.Get("ProjectDirectory", "");
            ClingoPath.Text = Preferences.Get("ClingoPath", "");
            Singleton = this;
        }

        private async void SelectProjectButton_OnClicked(object? sender, EventArgs e)
        {
            var result = await FolderPicker.Default.PickAsync();
            if (result.IsSuccessful)
                ProjectDirectory.Text = result.Folder.Path;
        }

        private async void OnProjectChanged(object? sender, PropertyChangedEventArgs e)
        {
            var dir = ((Entry)sender!).Text;
            Project.Current = null;
            if (Directory.Exists(dir))
            {
                Preferences.Set("ProjectDirectory", dir);
                var exception = Project.SetProject(dir);
                if (exception != null)
                {
                    await DisplayAlertAsync("Error", exception.Message, "OK");
                }

                Output.Text = Warnings.Text = "";
            }
            else 
                Project.Current = null;
        }

        private void OnClingoChanged(object? sender, PropertyChangedEventArgs e)
        {
            var file = ((Entry)sender!).Text;
            Project.Current = null;
            if (File.Exists(file)) Preferences.Set("ClingoPath", file);
        }

        public static async Task AddWarning(string s)
        {
            Singleton.Warnings.Text = $"{Singleton.Warnings.Text}{s}\n";
            await Task.Delay(10);
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            Singleton.WarningScroller.ScrollToAsync(Singleton.WarningScroller.Content, ScrollToPosition.End, false);
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        }

        public static void SetOutput(string output) => Singleton.Output.Text = output;
        public static async Task AddOutput(string output)
        {
            Singleton.Output.Text = $"{Singleton.Output.Text}{output}\n";
            await Task.Delay(10);
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            Singleton.OutputScroller.ScrollToAsync(Singleton.OutputScroller.Content, ScrollToPosition.End, false);
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        }

        private async void RunAllocator(object? sender, EventArgs ev)
        {
            Warnings.Text = "";

            if (Project.Current == null && Directory.Exists(ProjectDirectory.Text))
            {
                var exception = Project.SetProject(ProjectDirectory.Text);
                if (exception != null)
                {
                    await DisplayAlertAsync("Error", exception.Message, "OK");
                }
            }
                
            if (Project.Current != null)
            {
                Warnings.Text = "";
                Output.Text = "Starting ...";
                await Task.Delay(10);
                try
                {
                    await AddOutput("Loading project...");
                    await Project.Current.LoadProject();
                    await AddOutput("Solving...");
                    await Project.Current.Solve();
                }
                catch (Exception e)
                {
                    await DisplayAlertAsync("Error", e.Message, "OK");
                }
            }
        }

        private void StopAllocator(object? sender, EventArgs e)
        {
            Project.Current?.KillClingo();
        }

        private async void OpenProjectButton_OnClickedProjectButton_OnClicked(object? sender, EventArgs e)
        {
            var dir = ProjectDirectory.Text;
            if (!Directory.Exists(dir))
                return;
            try
            {
                // Open the folder in File Explorer
                Process.Start(new ProcessStartInfo()
                {
                    FileName = dir,
                    UseShellExecute = true // Required for opening folders
                });
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Error opening folder", ex.Message, "OK");
            }
        }
    }
}