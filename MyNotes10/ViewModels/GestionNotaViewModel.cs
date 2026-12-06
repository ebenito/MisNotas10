using MyNotes10.Models;
using MyNotes10.Services.DialogService;
using MyNotes10.Services.NavigationService;
using MyNotes10.Services.NotaService;
using MyNotes10.ViewModels.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Security;
using Windows.ApplicationModel.Email;
using Windows.ApplicationModel.Resources.Core;
using Windows.UI;
using Windows.Foundation;
using Windows.UI.Notifications;
using Windows.UI.Popups;
using Windows.UI.Xaml;
using Windows.UI.StartScreen;
using Windows.UI.Xaml.Navigation;

namespace MyNotes10.ViewModels
{
    public class GestionNotaViewModel : ViewModelBase
    {
        #region Properties

        private IDialogService _dialogService;
        private INotaService _notaService;
        private INavigationService _navigationService;
        private Nota auxNota = new Nota();
        private ObservableCollection<Nota> parentCandidates = new ObservableCollection<Nota>();
        private ObservableCollection<string> categories = new ObservableCollection<string>();

        //private int id;
        //private string asunto;
        //private string detalle;
        //private DateTime fecha;
        //private int fsize;
        //private string cfondo;

        public Nota AuxNota
        {
            get { return auxNota; }
            set
            {
                auxNota = value;
                App.SelNota = (auxNota != null) ? auxNota.Id : 0;
                RaisePropertyChanged();
                RaisePropertyChanged(nameof(CanDeleteNota));
            }
        }

        public bool CanDeleteNota
        {
            get { return AuxNota != null && AuxNota.Id > 0; }
        }

        public ObservableCollection<Nota> ParentCandidates
        {
            get { return parentCandidates; }
            set
            {
                parentCandidates = value;
                RaisePropertyChanged();
            }
        }

        public ObservableCollection<string> Categories
        {
            get { return categories; }
            set
            {
                categories = value;
                RaisePropertyChanged();
            }
        }

        //public int ID
        //{
        //    get { return auxNota.Id; }
        //    set
        //    {
        //        id = value;
        //        RaisePropertyChanged("ID");
        //    }
        //}

        //public string Asunto
        //{
        //    get { return auxNota.Asunto; }
        //    set
        //    {
        //        asunto = value;
        //        RaisePropertyChanged("Asunto");
        //    }
        //}

        //public string Detalle
        //{
        //    get { return auxNota.Detalle; }
        //    set
        //    {
        //        detalle = value;
        //        RaisePropertyChanged("Detalle");
        //    }
        //}

        //public DateTime Fecha
        //{
        //    get { return auxNota.Fecha; }
        //    set
        //    {
        //        fecha = value;
        //        RaisePropertyChanged("Fecha");
        //    }
        //}
        //public int FSize
        //{
        //    get { return auxNota.FSize; }
        //    set
        //    {
        //        fsize = value;
        //        RaisePropertyChanged("FSize");
        //    }
        //}

        //public string CFondo
        //{
        //    get { return auxNota.CFondo; }
        //    set
        //    {
        //        cfondo = value;
        //        RaisePropertyChanged("CFondo");
        //    }
        //}

        private string _msgAccionActual;
        public string MsgAccionActual
        {
            get { return _msgAccionActual; }
            set
            {
                _msgAccionActual = value;
                RaisePropertyChanged();
            }
        }

        #endregion




        #region Methods

        public GestionNotaViewModel(IDialogService dialogService, INotaService notaService, INavigationService navigationService)
        {
            _notaService = notaService;
            _dialogService = dialogService;
            _navigationService = navigationService;
        }

        private void NuevaNota(int parentId = 0)
        {
            AuxNota = null;
            AuxNota = new Nota();

            AuxNota.Fecha = DateTime.Now;
            AuxNota.FSize = 22;
            AuxNota.CFondo = "#ED341D";
            AuxNota.Categoria = "General";
            AuxNota.ParentId = parentId;
            AuxNota.IsDeleted = false;

            LoadParentCandidates(0);
            LoadCategories();

            if (parentId > 0)
            {
                AuxNota.ParentId = parentId;
                RaisePropertyChanged(nameof(AuxNota));
            }
        }


        public override Task OnNavigatedFrom(NavigationEventArgs args)
        {
            return null;
        }
        
        public async override Task OnNavigatedTo(NavigationEventArgs args)
        {
            LoadParentCandidates(0);
            LoadCategories();

            var parameter = args.Parameter?.ToString() ?? "New";
            var isNewChild = parameter.StartsWith("NewChild:", StringComparison.OrdinalIgnoreCase);

            if (parameter == "Edit" && App.SelNota == 0)
            {
                _dialogService.ShowMessage(traduce("MsgNoNotaEditar"), traduce("NameApp"));
                if (((Windows.UI.Xaml.Controls.Frame)Windows.UI.Xaml.Window.Current.Content).CanGoBack)
                {
                    AppFrame.Navigate(typeof(MyNotes10.Views.MainPage));
                }
                else
                {
                    App.HasError = true;
                }

                return;
            }

            if (parameter == "New" || isNewChild)
            {
                MsgAccionActual = traduce("LabelAccionNueva");
                if (await CheckIfIsCanAddNewNoteAsync())
                {
                    App.SelNota = 0;
                    var parentId = 0;

                    if (isNewChild)
                    {
                        int.TryParse(parameter.Replace("NewChild:", string.Empty), out parentId);
                    }

                    NuevaNota(parentId);
                }
                else
                {
                    MsgAccionActual = traduce("TituloTrial");
                }
            }
            else
            {
                MsgAccionActual = traduce("LabelAccionEditar");
                if (App.SelNota > 0)
                {
                    AuxNota = _notaService.GetNota(App.SelNota);
                    LoadParentCandidates(AuxNota.Id);
                    LoadCategories();
                }
            }
        }

        async Task<bool> CheckIfIsCanAddNewNoteAsync()
        {
            if ((App.Current as App).IsTrial)
            {
                var messageDialog = new MessageDialog(traduce("MsgTrial"), traduce("TituloTrial"));
                messageDialog.Commands.Add(new Windows.UI.Popups.UICommand(traduce("txtSi")) { Id = 0 });
                messageDialog.Commands.Add(new Windows.UI.Popups.UICommand(traduce("txtNo")) { Id = 1 });

                messageDialog.DefaultCommandIndex = 0;
                messageDialog.CancelCommandIndex = 1;

                var result = await messageDialog.ShowAsync();

                if ((int)result.Id == 0)
                {
                    const string productId = "9NBLGGH08MCR"; //My Notes
                    var uri = new Uri("ms-windows-store://pdp/?ProductId=" + productId);
                    await Windows.System.Launcher.LaunchUriAsync(uri);

                    return false;
                }
                else
                {
                    if (_notaService.CountNotas() < 3) //Si es Trial solo dejo crear 3 notas
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }
            }
            else
            {
                return true;
            }
        }



        private void LoadParentCandidates(int excludedId)
        {
            var all = _notaService.GetNotas();
            var excluded = new HashSet<int>();

            if (excludedId > 0)
            {
                excluded = new HashSet<int>(GetDescendantIds(all, excludedId));
                excluded.Add(excludedId);
            }

            var items = all
                .Where(n => !excluded.Contains(n.Id))
                .Select(n => new Nota
                {
                    Id = n.Id,
                    Asunto = n.Asunto,
                    TreeLevel = n.TreeLevel
                })
                .ToList();

            items.Insert(0, new Nota { Id = 0, Asunto = traduce("ParentNone"), TreeLevel = 0 });
            ParentCandidates = new ObservableCollection<Nota>(items);

            if (AuxNota != null && !ParentCandidates.Any(x => x.Id == AuxNota.ParentId))
            {
                AuxNota.ParentId = 0;
                RaisePropertyChanged(nameof(AuxNota));
            }
        }

        private void LoadCategories()
        {
            var all = _notaService.GetCategorias();
            if (AuxNota != null && !string.IsNullOrWhiteSpace(AuxNota.Categoria) && !all.Contains(AuxNota.Categoria))
            {
                all.Add(AuxNota.Categoria);
            }

            if (!all.Contains("General"))
            {
                all.Insert(0, "General");
            }

            Categories = new ObservableCollection<string>(all.Distinct().OrderBy(x => x));
        }

        private static List<int> GetDescendantIds(List<Nota> allNotes, int rootId)
        {
            var result = new List<int>();
            var queue = new Queue<int>();
            queue.Enqueue(rootId);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var childId in allNotes.Where(n => n.ParentId == current).Select(n => n.Id))
                {
                    if (!result.Contains(childId))
                    {
                        result.Add(childId);
                        queue.Enqueue(childId);
                    }
                }
            }

            return result;
        }

        string traduce(string cadena)
        {
            var loader = new Windows.ApplicationModel.Resources.ResourceLoader();
            var str = loader.GetString(cadena);
            return str;
        }

        #endregion




        #region Commands

        private DelegateCommand insertOrUpdateNotaCommand;
        private DelegateCommand deleteNotaCommand;
        private DelegateCommand sendByEmailCommand;
        private DelegateCommand pinToStartCommand;

        public ICommand InsertOrUpdateNotaCommand
        {
            get { return insertOrUpdateNotaCommand = insertOrUpdateNotaCommand ?? new DelegateCommand(InsertOrUpdateNotaCommandExecute); }
        }
        public ICommand DeleteNotaCommand
        {
            get { return deleteNotaCommand = deleteNotaCommand ?? new DelegateCommand(deleteNotaCommandExecute); }
        }
        public ICommand SendByEmailCommand
        {
            get { return sendByEmailCommand = sendByEmailCommand ?? new DelegateCommand(sendByEmailCommandExecute); }
        }
        public ICommand PinToStartCommand
        {
            get { return pinToStartCommand = pinToStartCommand ?? new DelegateCommand(pinToStartCommandExecute); }
        }

        private void InsertOrUpdateNotaCommandExecute()
        {
            //Nota editedNota = new Nota();
            //editedNota.Id = this.ID;
            //editedNota.Asunto = this.Asunto;
            //editedNota.Detalle = this.Detalle;
            //editedNota.Fecha = this.Fecha;
            //editedNota.FSize = this.FSize;
            //editedNota.CFondo = this.CFondo;

            try
            {
                _notaService.InsertOrUpdateNota(AuxNota);
                RaisePropertyChanged(nameof(CanDeleteNota));

                if (App.SelNota > 0)
                {
                    _dialogService.ShowMessage(traduce("MsgNotaActualizada"), traduce("NameApp"));
                }
                else
                {
                    _dialogService.ShowMessage(traduce("MsgNotaCreada"), traduce("NameApp"));
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowMessage(traduce("MsgNotaCreadaError") + " " + ex.Message, traduce("NameApp"));
            }
        }

        private void deleteNotaCommandExecute()
        {
            try
            {
                _notaService.DeleteNota(AuxNota);

                _dialogService.ShowMessage(traduce("MsgNotaBorrada"), traduce("NameApp"));
                //AppFrame.Navigate(typeof(MyNotes10.Views.MainPage));
                if (AppFrame.CanGoBack)
                    AppFrame.GoBack();
            }
            catch (Exception ex)
            {
                _dialogService.ShowMessage(traduce("MsgNotaBorradaError") + " " + ex.Message, traduce("NameApp"));
            }
        }


        private async void sendByEmailCommandExecute()
        {
            if (AuxNota.Id == 0)
            {
                _dialogService.ShowMessage(traduce("MsgSaveBeforeSend"), traduce("NameApp"));
            }
            else
            {
                EmailMessage emailMessage = new EmailMessage();
                string asunto = AuxNota.Asunto;
                string cuerpo = AuxNota.Detalle;

                emailMessage.Subject = asunto;
                emailMessage.Body = cuerpo;

                //StorageFolder MyFolder = Windows.ApplicationModel.Package.Current.InstalledLocation;
                //StorageFile attachmentFile = await MyFolder.GetFileAsync("MyTestFile.txt");
                //if (attachmentFile != null)
                //{
                //    var stream = Windows.Storage.Streams.RandomAccessStreamReference.CreateFromFile(attachmentFile);
                //    var attachment = new Windows.ApplicationModel.Email.EmailAttachment(
                //             attachmentFile.Name,
                //             stream);
                //    emailMessage.Attachments.Add(attachment);
                //}

                await EmailManager.ShowComposeNewEmailAsync(emailMessage);
            }
           
        }

        private async void pinToStartCommandExecute()
        {
            try
            {
                if (AuxNota.Id == 0)
                {
                    _dialogService.ShowMessage(traduce("MsgSaveBeforePin"), traduce("NameApp"));
                    return;
                }

                bool isWindows11 = IsWindows11OrNewer();

                // Prepare the images for our tile to be pinned.
                string tileID = AuxNota.Id.ToString();
                // Uri square150x150Logo = new Uri("ms-appx:///Assets/Imagenes/Square150x150Tile.png"); 
                Uri square150x150Logo = new Uri("ms-appx:///Assets/Imagenes/" + (isWindows11 ? GetRandomWindows11Icon() : traduce("ImgTileMediano")));
                Uri wide310x150Logo = new Uri("ms-appx:///Assets/Imagenes/Wide310x150Tile.png");

                // During creation of the secondary tile, an application may set additional arguments on the tile that will be passed in during activation.
                // These arguments should be meaningful to the application. In this sample, we'll pass in the date and time the secondary tile was pinned.
                string tileActivationArguments = tileID; // + " WasPinnedAt=" + DateTime.Now.ToLocalTime().ToString();

                // Create a Secondary tile with all the required properties and sets perfered size to Wide310x150.
                string noteName = AuxNota.Asunto;
                if (string.IsNullOrWhiteSpace(noteName))
                {
                    noteName = traduce("NameApp");
                }
                if (noteName.Length > 64)
                {
                    noteName = noteName.Substring(0, 64).TrimEnd();
                }

                string tileDisplayName = isWindows11
                    ? noteName
                    : traduce("NameApp");

                SecondaryTile secondaryTile = new SecondaryTile(tileID,
                                                                tileDisplayName,
                                                                tileActivationArguments,
                                                                square150x150Logo,
                                                                TileSize.Square150x150);

                // Adding the wide tile logo only for legacy live-tile modes.
                if (!isWindows11)
                {
                    secondaryTile.VisualElements.Wide310x150Logo = wide310x150Logo;
                }

                // On Windows 11, use the note title as the shortcut name and icon label.
                if (isWindows11)
                {
                    secondaryTile.VisualElements.Square44x44Logo = square150x150Logo;
                    secondaryTile.VisualElements.Square71x71Logo = square150x150Logo;
                    secondaryTile.VisualElements.ShowNameOnSquare150x150Logo = true;
                    secondaryTile.VisualElements.ShowNameOnWide310x150Logo = false;
                }
                else
                {
                    // The display of the app name can be controlled for each tile size.
                    secondaryTile.VisualElements.ShowNameOnSquare150x150Logo = true;
                    secondaryTile.VisualElements.ShowNameOnWide310x150Logo = true;
                }

                // Specify a foreground text value.
                // The tile background color is inherited from the parent unless a separate value is specified.
                secondaryTile.VisualElements.ForegroundText = ForegroundText.Dark;
                secondaryTile.VisualElements.BackgroundColor = GetRandomColor();

                bool pinSucceeded;
                if (SecondaryTile.Exists(tileID))
                {
                    pinSucceeded = await secondaryTile.UpdateAsync();
                }
                else
                {
                    Rect appBounds = Window.Current.Bounds;
                    Point invocationPoint = new Point(appBounds.Width / 2, appBounds.Height / 2);
                    pinSucceeded = await secondaryTile.RequestCreateAsync(invocationPoint);
                }

                if (!pinSucceeded)
                {
                    await ShowPinMessageAsync("Windows no ha permitido añadir o actualizar el acceso directo.", false);
                    return;
                }


                // Legacy live-tile content is intentionally not applied to Windows 11 shortcuts.
                if (!isWindows11)
                {
                    string tileXmlString = "<tile>"
                                        + "<visual version='2'>"
                                        + "<binding template='TileWide' branding='nameAndLogo'>"
                                        + "<text hint-style='subtitle' hint-align='center'>" + SecurityElement.Escape(AuxNota.Asunto) + "</text>"
                                        + "<text hint-style='captionSubtle' hint-wrap='true'>" + SecurityElement.Escape(AuxNota.Detalle.Replace("\r\n", " - ")) + "</text>"
                                        + "</binding>"
                                        + "<binding template='TileSquare150x150Text04' fallback='TileSquareText04' branding='none'>"
                                        + "<image placement='peek' src='Assets/Imagenes/" + traduce("ImgTileMediano") + "' />"
                                        + "<text id='1'>" + SecurityElement.Escape(AuxNota.Asunto + ": " + AuxNota.Detalle) + "</text>"
                                        + "</binding>"
                                        + "</visual>"
                                        + "</tile>";

                    Windows.Data.Xml.Dom.XmlDocument tileDOM = new Windows.Data.Xml.Dom.XmlDocument();
                    tileDOM.LoadXml(tileXmlString);
                    TileNotification tile = new TileNotification(tileDOM);

                    // Send the notification to the secondary tile by creating a secondary tile updater
                    TileUpdateManager.CreateTileUpdaterForSecondaryTile(tileID).Update(tile);
                }

                string _deviceFamily;

                var qualifiers = ResourceContext.GetForCurrentView().QualifierValues;
                _deviceFamily = qualifiers.First(q => q.Key.Equals("DeviceFamily")).Value;

                await ShowPinMessageAsync("La nota " + (string.IsNullOrWhiteSpace(noteName) ? traduce("NameApp") : "'" + noteName + "'") + " se ha anclado correctamente.", true);
            }
            catch (Exception ex)
            {
                string failureMessage;
                if ((uint)ex.HResult == 0x800710E0)
                {
                    failureMessage = "Windows ha rechazado la solicitud para anclar la nota. Comprueba que la política de Inicio permite mostrar aplicaciones ancladas y que Windows no tenga activado el modo restringido de cuenta.";
                }
                else
                {
                    failureMessage = "No se ha podido anclar la nota: " + ex.Message + " (0x" + ex.HResult.ToString("X8") + ")";
                }

                await ShowPinMessageAsync(failureMessage, false);
            }
        }


        private async Task ShowPinMessageAsync(string message, bool success)
        {
            string title = success
                ? "Nota anclada"
                : "No se ha podido anclar la nota";

            var messageDialog = new MessageDialog(message, title);
            messageDialog.Commands.Add(new UICommand("Aceptar") { Id = 0 });
            messageDialog.DefaultCommandIndex = 0;
            messageDialog.CancelCommandIndex = 0;

            await messageDialog.ShowAsync();
        }


        private bool IsWindows11OrNewer()
        {
            if (Windows.System.Profile.AnalyticsInfo.VersionInfo.DeviceFamily != "Windows.Desktop")
            {
                return false;
            }

            ulong version;
            if (!ulong.TryParse(Windows.System.Profile.AnalyticsInfo.VersionInfo.DeviceFamilyVersion, out version))
            {
                return false;
            }

            ushort build = (ushort)((version & 0x00000000FFFF0000UL) >> 16);
            return build >= 22000;
        }

        private string GetRandomWindows11Icon()
        {
            string[] iconNames =
            {
                "NoteIcon1.png",
                "NoteIcon2.png",
                "NoteIcon3.png",
                "NoteIcon4.png",
                "NoteIcon5.png",
                "NoteIcon6.png"
            };

            return iconNames[new Random().Next(iconNames.Length)];
        }


        private Color GetRandomColor()
        {
            //Para crear un color aleatorio
            Random random = new Random();
            Color cfondo = new Color();

            cfondo.A = 255;
            cfondo.R = (byte)random.Next(80, 150); //Evito fondos muy claros
            cfondo.G = (byte)random.Next(80, 150);
            cfondo.B = (byte)random.Next(80, 150);

            return cfondo;
        }

        #endregion



    }
}
