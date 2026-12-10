using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace LineMonitor.Wpf
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm = new();
        
        public MainWindow()
        {
            InitializeComponent();
            DataContext = _vm;
            Loaded += (_, _) => _vm.Start();    // 窗口加载完开始轮询
            Closed += (_, _) => _vm.Stop();     // 窗口关闭时停止
        }

        
    }
}