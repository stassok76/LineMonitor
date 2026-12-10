using LineMonitor.Core.Config;
using System.Configuration;
using System.Data;
using System.IO;
using System.Windows;

namespace LineMonitor.Wpf
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var settings = SettingsLoader.Load(
            Path.Combine(AppContext.BaseDirectory, "appsettings.json"));

            var vm = new MainViewModel(settings);
            new MainWindow(vm).Show();
        }
    }

}
