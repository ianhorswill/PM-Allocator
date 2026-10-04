using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
//using PM_Allocator.Models;

namespace PM_Allocator.PageModels
{
    public partial class ManageMetaPageModel : ObservableObject
    {
        //private readonly CategoryRepository _categoryRepository;
        //private readonly TagRepository _tagRepository;
        //private readonly SeedDataService _seedDataService;

        //[ObservableProperty]
        //private ObservableCollection<Category> _categories = [];

        //[ObservableProperty]
        //private ObservableCollection<Tag> _tags = [];

        public ManageMetaPageModel(/*CategoryRepository categoryRepository, TagRepository tagRepository, SeedDataService seedDataService*/)
        {
            //_categoryRepository = categoryRepository;
            //_tagRepository = tagRepository;
            //_seedDataService = seedDataService;
        }

        private async Task LoadData()
        {
            //var categoriesList = await _categoryRepository.ListAsync();
            //Categories = new ObservableCollection<Category>(categoriesList);
            //var tagsList = await _tagRepository.ListAsync();
            //Tags = new ObservableCollection<Tag>(tagsList);
        }

        [RelayCommand]
        private Task Appearing()
            => LoadData();

        
    }
}