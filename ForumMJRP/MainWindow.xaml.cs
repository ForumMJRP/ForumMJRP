using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Media.Animation;
using Microsoft.Web.WebView2.Core;
using Velopack;
using Velopack.Sources;

namespace ForumMJRP
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int HOTKEY_ID = 9000;
        private const uint MOD_CONTROL = 0x0002;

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
            DataContext = this;

            Loaded += async (s, e) =>
            {
                UpdateHotkey();
                await CheckForUpdates();
            };
        }

        #region Updates (Velopack)
        private async Task CheckForUpdates()
        {
            try
            {
                var mgr = new UpdateManager(new GithubSource("https://github.com/твой_логин/твой_репозиторий", null, false));
                var newVersion = await mgr.CheckForUpdatesAsync();
                if (newVersion == null) return;

                await mgr.DownloadUpdatesAsync(newVersion);
                mgr.ApplyUpdatesAndRestart(newVersion);
            }
            catch
            {
                // ignore
            }
        }
        #endregion

        #region Forum UI tweaks (inside WebView2)
        private async Task HideForumHomeButtonAsync()
        {
            try
            {
                if (webView?.CoreWebView2 == null) return;

                // Скрипт: ищем ссылки/пункты меню с текстом "Главная" и скрываем их.
                // + добавляем style, чтобы оно не "возвращалось" при перестроении DOM.
                string js = @"
(() => {
  const STYLE_ID = 'mjrp-hide-home-style';

  // CSS fallback: hide elements that likely contain the Home item by text is not possible in CSS,
  // so we use JS to mark found nodes with data-attr, then CSS hides them.
  let style = document.getElementById(STYLE_ID);
  if (!style) {
    style = document.createElement('style');
    style.id = STYLE_ID;
    style.textContent = `[data-mjrp-hide-home='1'] { display: none !important; }`;
    (document.head || document.documentElement).appendChild(style);
  }

  const textNeedle = 'главная';

  // collect clickable menu elements
  const candidates = Array.from(document.querySelectorAll('a, span, div, li, button'))
    .filter(el => (el.innerText || '').trim().length > 0);

  let hiddenCount = 0;

  for (const el of candidates) {
    const t = (el.innerText || '').trim().toLowerCase();
    if (t === textNeedle) {
      // hide the nearest sensible container (link or menu item)
      const target = el.closest('a, li, button') || el;
      target.setAttribute('data-mjrp-hide-home', '1');
      hiddenCount++;
    }
  }

  return hiddenCount;
})();
";
                await webView.CoreWebView2.ExecuteScriptAsync(js);
            }
            catch
            {
                // ignore
            }
        }
        #endregion

        #region Navigation
        private void WikiButton_Click(object sender, RoutedEventArgs e)
            => webView?.CoreWebView2?.Navigate("https://wiki.majestic-rp.ru/ru");

        private void WikiVehicles_Click(object sender, RoutedEventArgs e)
            => webView?.CoreWebView2?.Navigate("https://wiki.majestic-rp.ru/ru/vehicles");

        private void WikiClothes_Click(object sender, RoutedEventArgs e)
            => webView?.CoreWebView2?.Navigate("https://wiki.majestic-rp.ru/ru/clothes");

        private void WikiMap_Click(object sender, RoutedEventArgs e)
            => webView?.CoreWebView2?.Navigate("https://wiki.majestic-rp.ru/ru/map");

        private void YouTubeButton_Click(object sender, RoutedEventArgs e)
            => webView?.CoreWebView2?.Navigate("https://www.youtube.com/");

        private void HomeButton_Click(object sender, RoutedEventArgs e)
            => webView?.CoreWebView2?.Navigate("https://forum.majestic-rp.ru/");

        private void CloseButton_Click(object sender, RoutedEventArgs e)
            => Application.Current.Shutdown();

        private void GoBackButton_Click(object sender, RoutedEventArgs e)
        {
            if (webView != null && webView.CanGoBack)
                webView.GoBack();
        }

        private async void webView_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (GoBackButton != null)
                GoBackButton.IsEnabled = webView.CanGoBack;

            // Убираем пункт "Главная" в шапке форума
            await HideForumHomeButtonAsync();
        }
        #endregion

        #region Wiki dropdown
        private bool _wikiMenuVisible;
        private bool _mouseOverWikiButtonOrArea;
        private bool _mouseOverWikiMenu;

        private void WikiArea_MouseEnter(object sender, MouseEventArgs e)
        {
            _mouseOverWikiButtonOrArea = true;
            ShowWikiMenu();
        }

        private async void WikiArea_MouseLeave(object sender, MouseEventArgs e)
        {
            _mouseOverWikiButtonOrArea = false;
            await Task.Delay(80);
            TryHideWikiMenu();
        }

        private void WikiDropDown_MouseEnter(object sender, MouseEventArgs e)
        {
            _mouseOverWikiMenu = true;
        }

        private async void WikiDropDown_MouseLeave(object sender, MouseEventArgs e)
        {
            _mouseOverWikiMenu = false;
            await Task.Delay(80);
            TryHideWikiMenu();
        }

        private void TryHideWikiMenu()
        {
            if (_mouseOverWikiButtonOrArea || _mouseOverWikiMenu)
                return;

            HideWikiMenu();
        }

        private void ShowWikiMenu()
        {
            if (_wikiMenuVisible) return;
            _wikiMenuVisible = true;

            WikiPopup.IsOpen = true;
            WikiDropDown.Opacity = 0;

            var sb = new Storyboard();

            var opacity = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(opacity, WikiDropDown);
            Storyboard.SetTargetProperty(opacity, new PropertyPath(OpacityProperty));
            sb.Children.Add(opacity);

            var slide = new DoubleAnimation(-6, 0, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(slide, WikiDropDown);
            Storyboard.SetTargetProperty(slide, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
            sb.Children.Add(slide);

            sb.Begin();
        }

        private void HideWikiMenu()
        {
            if (!_wikiMenuVisible) return;
            _wikiMenuVisible = false;

            var sb = new Storyboard();

            var opacity = new DoubleAnimation(WikiDropDown.Opacity, 0, TimeSpan.FromMilliseconds(120))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(opacity, WikiDropDown);
            Storyboard.SetTargetProperty(opacity, new PropertyPath(OpacityProperty));
            sb.Children.Add(opacity);

            var slide = new DoubleAnimation(0, -6, TimeSpan.FromMilliseconds(120))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(slide, WikiDropDown);
            Storyboard.SetTargetProperty(slide, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
            sb.Children.Add(slide);

            sb.Completed += (_, __) =>
            {
                if (_mouseOverWikiButtonOrArea || _mouseOverWikiMenu)
                {
                    _wikiMenuVisible = true;
                    return;
                }

                WikiPopup.IsOpen = false;
            };

            sb.Begin();
        }
        #endregion

        #region Hotkeys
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
                if (_isHidden) { Show(); Activate(); } else { Hide(); }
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