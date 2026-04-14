using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Velopack;
using Velopack.Sources;

namespace ForumMJRP
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        // Системные импорты для хоткеев
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int HOTKEY_ID = 9000;
        private const uint MOD_CONTROL = 0x0002; // CTRL
        private Key _currentKey = Key.Z;
        private bool _isListening = false;
        private bool _isHidden = false;

        private string _hotkeyText = "CTRL + Z";
        public string CurrentHotkeyText
        {
            get => _hotkeyText;
            set { _hotkeyText = value; OnPropertyChanged(nameof(CurrentHotkeyText)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public MainWindow()
        {
            InitializeComponent();
            this.DataContext = this;

            this.Loaded += async (s, e) => 
            {
                UpdateHotkey();
                // Запуск автоматической проверки обновлений при старте
                await CheckForUpdates();
            };
        }

        #region Система обновлений (Velopack)
        private async Task CheckForUpdates()
        {
            try
            {
                // Замени ссылку на свой репозиторий GitHub, когда создашь его
                var mgr = new UpdateManager(new GithubSource("https://github.com/твой_логин/твой_репозиторий", null, false));
                
                // Проверяем наличие новой версии
                var newVersion = await mgr.CheckForUpdatesAsync();
                if (newVersion == null) return;

                // Если обновление есть — скачиваем
                await mgr.DownloadUpdatesAsync(newVersion);

                // Применяем и перезапускаем (можно добавить MessageBox с вопросом)
                mgr.ApplyUpdatesAndRestart(newVersion);
            }
            catch (Exception)
            {
                // Если интернета нет или GitHub недоступен, просто работаем дальше
            }
        }
        #endregion

        #region Навигация
        private void WikiButton_Click(object sender, RoutedEventArgs e) 
            => webView?.CoreWebView2?.Navigate("https://wiki.majestic-rp.ru/ru");

        private void YouTubeButton_Click(object sender, RoutedEventArgs e) 
            => webView?.CoreWebView2?.Navigate("https://www.youtube.com/");

        private void HomeButton_Click(object sender, RoutedEventArgs e) 
            => webView?.CoreWebView2?.Navigate("https://forum.majestic-rp.ru/");

        private void CloseButton_Click(object sender, RoutedEventArgs e) 
            => Application.Current.Shutdown();

        private void GoBackButton_Click(object sender, RoutedEventArgs e) 
        { 
            if (webView != null && webView.CanGoBack) webView.GoBack(); 
        }

        private void webView_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (GoBackButton != null) GoBackButton.IsEnabled = webView.CanGoBack;
        }
        #endregion

        #region Логика Хоткеев
        private void HotkeyBtn_Click(object sender, RoutedEventArgs e) 
        { 
            _isListening = true; 
            CurrentHotkeyText = "..."; 
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_isListening && e.Key != Key.LeftCtrl && e.Key != Key.RightCtrl)
            {
                _currentKey = e.Key;
                _isListening = false;
                UpdateHotkey();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        private void UpdateHotkey()
        {
            var helper = new WindowInteropHelper(this);
            UnregisterHotKey(helper.Handle, HOTKEY_ID);
            uint vKey = (uint)KeyInterop.VirtualKeyFromKey(_currentKey);
            RegisterHotKey(helper.Handle, HOTKEY_ID, MOD_CONTROL, vKey);
            CurrentHotkeyText = $"CTRL + {_currentKey.ToString().ToUpper()}";
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            source?.AddHook(HwndHook);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x0312 && wParam.ToInt32() == HOTKEY_ID)
            {
                if (_isHidden) { this.Show(); this.Activate(); } else { this.Hide(); }
                _isHidden = !_isHidden;
                handled = true;
            }
            return IntPtr.Zero;
        }
        #endregion

        protected void OnPropertyChanged(string name) 
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}