using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
//using PM_Allocator.Models;

namespace PM_Allocator.PageModels
{
    public partial class MainPageModel : ObservableObject  //, IProjectTaskPageModel
    {
       //[ObservableProperty]
       // private Project? selectedProject;

        public MainPageModel(/*SeedDataService seedDataService, ProjectRepository projectRepository,
            TaskRepository taskRepository, CategoryRepository categoryRepository, ModalErrorHandler errorHandler*/)
        {
            //_projectRepository = projectRepository;
            //_taskRepository = taskRepository;
            //_categoryRepository = categoryRepository;
            //_errorHandler = errorHandler;
            //_seedDataService = seedDataService;
        }
        
        [RelayCommand]
        private async Task Refresh()
        {
            //try
            //{
            //    IsRefreshing = true;
            //    await LoadData();
            //}
            //catch (Exception e)
            //{
            //    _errorHandler.HandleError(e);
            //}
            //finally
            //{
            //    IsRefreshing = false;
            //}
        }

        [RelayCommand]
        private void NavigatedTo()
        {
        }

        [RelayCommand]
        private void NavigatedFrom()
        {
        }

        [RelayCommand]
        private async Task Appearing()
        {
            //if (!_dataLoaded)
            //{
            //    //await InitData(_seedDataService);
            //    _dataLoaded = true;
            //    await Refresh();
            //}
            //// This means we are being navigated to
            //else if (!_isNavigatedTo)
            //{
            //    await Refresh();
            //}
        }

        

        //[RelayCommand]
        //private Task? NavigateToProject(Project project)
        //    => project is null ? null : Shell.Current.GoToAsync($"project?id={project.ID}");

        //[RelayCommand]
        //private Task NavigateToTask(ProjectTask task)
        //    => Shell.Current.GoToAsync($"task?id={task.ID}");

    }
}