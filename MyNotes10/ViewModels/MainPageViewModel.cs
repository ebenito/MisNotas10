using MyNotes10.Models;
using MyNotes10.Services.DialogService;
using MyNotes10.Services.LoaderService;
using MyNotes10.Services.NotaService;
using MyNotes10.ViewModels.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Windows.ApplicationModel.Email;
using Windows.System;
using Windows.UI.Popups;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace MyNotes10.ViewModels
{
    public class MainPageViewModel : ViewModelBase
    {

        #region Properties

        private readonly ILoaderService _loaderService;
        private readonly IDialogService _dialogService;
        private readonly INotaService _notaService;
        private Nota auxNota = new Nota();
        private bool _isTrashMode;
        private string _selectedCategory;
        private bool _isUpdatingFilter;

        public Nota AuxNota
        {
            get { return auxNota; }
            set
            {
                auxNota = value;
                App.SelNota = (auxNota != null) ? auxNota.Id : 0;
                RaisePropertyChanged();
                RaisePropertyChanged(nameof(HasSelectedNota));
            }
        }

        public bool HasSelectedNota
        {
            get { return AuxNota != null && AuxNota.Id > 0; }
        }

        public bool IsTrashMode
        {
            get { return _isTrashMode; }
            set
            {
                _isTrashMode = value;
                RaisePropertyChanged();
                RaisePropertyChanged(nameof(TrashButtonLabel));
            }
        }

        public string SelectedCategory
        {
            get { return _selectedCategory; }
            set
            {
                _selectedCategory = value;
                RaisePropertyChanged();

                if (!_isUpdatingFilter && !IsTrashMode)
                {
                    RefreshListNota();
                }
            }
        }

        public string TrashButtonLabel
        {
            get { return IsTrashMode ? Traduce("ExitTrash") : Traduce("MenuPapelera"); }
        }

        #endregion



        #region Collections

        private ObservableCollection<Nota> notaList;
        public ObservableCollection<Nota> NotaList
        {
            get { return notaList; }
            set
            {
                notaList = value;
                RaisePropertyChanged();
            }
        }

        private ObservableCollection<string> categories;
        public ObservableCollection<string> Categories
        {
            get { return categories; }
            set
            {
                categories = value;
                RaisePropertyChanged();
            }
        }

        #endregion




        #region Methods

        public MainPageViewModel(IDialogService dialogService, INotaService notaService, ILoaderService loaderService)
        {
            _dialogService = dialogService;
            _notaService = notaService;
            _loaderService = loaderService;
            Categories = new ObservableCollection<string>();
        }

        public override Task OnNavigatedFrom(NavigationEventArgs args)
        {
            return null;
        }

        public override Task OnNavigatedTo(NavigationEventArgs args)
        {
            if (args.Parameter != null && args.Parameter.ToString() == "Backup")
            {
                App.SelMenu = "Backup";
            }

            RefreshCategories();
            RefreshListNota();
            return null;
        }

        private void RefreshCategories()
        {
            _isUpdatingFilter = true;

            var allCategoryLabel = Traduce("CategoryAll");
            var categoryList = _notaService.GetCategorias();
            categoryList.Insert(0, allCategoryLabel);
            Categories = new ObservableCollection<string>(categoryList);

            if (string.IsNullOrWhiteSpace(SelectedCategory) || !Categories.Contains(SelectedCategory))
            {
                SelectedCategory = allCategoryLabel;
            }

            _isUpdatingFilter = false;
        }

        private void RefreshListNota()
        {
            IEnumerable<Nota> notas;

            if (IsTrashMode)
            {
                notas = _notaService.GetTrashNotas();
            }
            else if (!string.IsNullOrWhiteSpace(SelectedCategory) && SelectedCategory != Traduce("CategoryAll"))
            {
                notas = _notaService.GetNotasByCategory(SelectedCategory);
            }
            else
            {
                notas = _notaService.GetNotas();
            }

            NotaList = new ObservableCollection<Nota>(notas);
            ClearNota();
        }

        private void ClearNota()
        {
            AuxNota = null;
            AuxNota = new Nota();
        }

        private bool ValidateSelectedNote()
        {
            if (!HasSelectedNota)
            {
                _dialogService.ShowMessage(Traduce("MsgNoNotaEditarNoAbre"), Traduce("NameApp"));
                return false;
            }

            return true;
        }

        #endregion




        #region Commands

        private DelegateCommand insertOrUpdateNotaCommand;
        private DelegateCommand newNotaCommand;
        private DelegateCommand deleteNotaCommand;
        private DelegateCommand openPrivacyCommand;
        private DelegateCommand openStoreCommand;
        private DelegateCommand toggleTrashModeCommand;
        private DelegateCommand restoreNotaCommand;
        private DelegateCommand sendSelectedNotaCommand;
        private DelegateCommand createChildNotaCommand;
        private DelegateCommand<string> _textoABuscarCommand;

        public ICommand InsertOrUpdateNotaCommand
        {
            get { return insertOrUpdateNotaCommand = insertOrUpdateNotaCommand ?? new DelegateCommand(InsertOrUpdateNotaCommandExecute); }
        }

        public ICommand NewNotaCommand
        {
            get { return newNotaCommand = newNotaCommand ?? new DelegateCommand(NewNotaCommandExecute); }
        }

        public ICommand DeleteNotaCommand
        {
            get { return deleteNotaCommand = deleteNotaCommand ?? new DelegateCommand(DeleteNotaCommandExecute); }
        }

        public ICommand OpenStoreCommand
        {
            get { return openStoreCommand = openStoreCommand ?? new DelegateCommand(OpenStoreCommandExecute); }
        }

        public ICommand OpenPrivacyCommand
        {
            get { return openPrivacyCommand = openPrivacyCommand ?? new DelegateCommand(OpenPrivacyCommandExecute); }
        }

        public ICommand ToggleTrashModeCommand
        {
            get { return toggleTrashModeCommand = toggleTrashModeCommand ?? new DelegateCommand(ToggleTrashModeCommandExecute); }
        }

        public ICommand RestoreNotaCommand
        {
            get { return restoreNotaCommand = restoreNotaCommand ?? new DelegateCommand(RestoreNotaCommandExecute); }
        }

        public ICommand SendSelectedNotaCommand
        {
            get { return sendSelectedNotaCommand = sendSelectedNotaCommand ?? new DelegateCommand(SendSelectedNotaCommandExecute); }
        }

        public ICommand CreateChildNotaCommand
        {
            get { return createChildNotaCommand = createChildNotaCommand ?? new DelegateCommand(CreateChildNotaCommandExecute); }
        }

        public ICommand SortCommand
        {
            get { return new DelegateCommand<string>(SortCommandExecute); }
        }

        public ICommand TextoABuscarCommand
        {
            get { return _textoABuscarCommand = _textoABuscarCommand ?? new DelegateCommand<string>(TextoABuscarCommandExecute); }
        }

        private void InsertOrUpdateNotaCommandExecute()
        {
            _notaService.InsertOrUpdateNota(auxNota);
            RefreshCategories();
            RefreshListNota();
        }

        private void NewNotaCommandExecute()
        {
            ClearNota();
        }

        private async void DeleteNotaCommandExecute()
        {
            if (!ValidateSelectedNote())
            {
                return;
            }

            var messageDialog = new MessageDialog(Traduce("MsgAlertBorraNota"));
            messageDialog.Commands.Add(new Windows.UI.Popups.UICommand(Traduce("txtSi")) { Id = 0 });
            messageDialog.Commands.Add(new Windows.UI.Popups.UICommand(Traduce("txtNo")) { Id = 1 });
            messageDialog.DefaultCommandIndex = 0;
            messageDialog.CancelCommandIndex = 1;

            var result = await messageDialog.ShowAsync();

            if ((int)result.Id == 0)
            {
                _notaService.DeleteNota(AuxNota);
                RefreshCategories();
                RefreshListNota();
            }
        }

        private void ToggleTrashModeCommandExecute()
        {
            IsTrashMode = !IsTrashMode;
            RefreshListNota();
        }

        private void RestoreNotaCommandExecute()
        {
            if (!ValidateSelectedNote())
            {
                return;
            }

            _notaService.RestoreNota(AuxNota);
            RefreshCategories();
            RefreshListNota();
        }

        private async void SendSelectedNotaCommandExecute()
        {
            if (!ValidateSelectedNote())
            {
                return;
            }

            EmailMessage emailMessage = new EmailMessage
            {
                Subject = AuxNota.Asunto,
                Body = AuxNota.Detalle
            };

            await EmailManager.ShowComposeNewEmailAsync(emailMessage);
        }

        private void CreateChildNotaCommandExecute()
        {
            if (!ValidateSelectedNote())
            {
                return;
            }

            AppFrame?.Navigate(typeof(Views.GestionNota), $"NewChild:{AuxNota.Id}");
        }

        private void SortCommandExecute(string sortOrder)
        {
            if (IsTrashMode)
            {
                NotaList = new ObservableCollection<Nota>(_notaService.GetTrashNotas());
            }
            else
            {
                NotaList = new ObservableCollection<Nota>(_notaService.SortNotas(sortOrder));
            }

            ClearNota();
        }

        private void TextoABuscarCommandExecute(string busca)
        {
            if (string.IsNullOrWhiteSpace(busca))
            {
                RefreshListNota();
                return;
            }

            if (IsTrashMode)
            {
                NotaList = new ObservableCollection<Nota>(_notaService.GetTrashNotas()
                    .Where(n => (n.Asunto ?? string.Empty).Contains(busca) || (n.Detalle ?? string.Empty).Contains(busca)));
            }
            else
            {
                var notas = _notaService.SearchNotas(busca);
                if (!string.IsNullOrWhiteSpace(SelectedCategory) && SelectedCategory != Traduce("CategoryAll"))
                {
                    notas = notas.Where(n => n.Categoria == SelectedCategory).ToList();
                }

                NotaList = new ObservableCollection<Nota>(notas);
            }

            ClearNota();
        }

        string Traduce(string cadena)
        {
            return _loaderService.getString(cadena);
        }

        private async void OpenStoreCommandExecute()
        {
            await OpenStore();
        }

        public async Task OpenStore()
        {
            const string productId = "9NBLGGH08MCR";
            var uri = new Uri("ms-windows-store://review/?ProductId=" + productId);
            await Launcher.LaunchUriAsync(uri);
        }

        private void OpenPrivacyCommandExecute()
        {
            Frame rootFrame = Window.Current.Content as Frame;
            rootFrame?.Navigate(typeof(Views.PrivacyPage));
        }

        #endregion
    }
}
