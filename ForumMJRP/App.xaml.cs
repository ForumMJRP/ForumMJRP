using System.Windows;
using Velopack;

namespace ForumMJRP
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // 1. Инициализация Velopack. 
            // Эта строка должна быть ПЕРВОЙ в OnStartup.
            // Она обрабатывает команды установщика (--velo-install и т.д.)
            // Если это процесс установки, приложение закроется после выполнения этой строки.
            VelopackApp.Build().Run();

            base.OnStartup(e);

            // 2. Запуск твоего основного окна
            // Мы не меняем логику запуска MainWindow, просто продолжаем работу
            MainWindow mainWindow = new MainWindow();
            mainWindow.Show();
        }
    }
}