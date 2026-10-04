using CommunityToolkit.Mvvm.Input;
using PM_Allocator.Models;

namespace PM_Allocator.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}