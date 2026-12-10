using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using LineMonitor.Wpf.Commands;
using System.Collections.ObjectModel;
using System.Windows;
using LineMonitor.Core.Config;        
using LineMonitor.Modbus;

public class MainViewModel : ViewModelBase
{
    private double _temperature;
    public double Temperature { get => _temperature; set => SetProperty(ref _temperature, value); }

    private double _voltage;
    public double Voltage { get => _voltage; set => SetProperty(ref _voltage, value); }

    private double _resistance;
    public double Resistance { get => _resistance; set => SetProperty(ref _resistance, value); }

    private string _stateText = "未连接";
    public string StateText { get => _stateText; set => SetProperty(ref _stateText, value); }

    private bool _isConnected;
    public bool IsConnected { get => _isConnected; set => SetProperty(ref _isConnected, value); }

    private readonly PollingService _polling;

    private readonly PlcService _plc;

    private readonly AlarmService _alarm;

    private DeviceState _state = DeviceState.Idle;

    private readonly ModbusMaster _master;

    public AsyncRelayCommand StartCommand { get; }
    public AsyncRelayCommand StopCommand { get; }
    public AsyncRelayCommand ResetCommand { get; }

    public ObservableCollection<AlarmEvent> Alarms { get; } = new();

    public DeviceState State { get => _state; set => SetProperty(ref _state, value); }

    public MainViewModel(AppSettings settings)
    {
        _master = ModbusMasterFactory.Create(settings.Plc);
        _plc = new PlcService(_master);
        _polling = new PollingService(_plc);
        _alarm = new AlarmService(_polling);


        _polling.StatusUpdated += OnStatusUpdated;
        _polling.ConnectionChanged += c =>
        {
            IsConnected = c;
            Application.Current.Dispatcher.BeginInvoke(RefreshCommands);
        };
        _alarm.AlarmChanged += a => Application.Current.Dispatcher.BeginInvoke(() => Alarms.Insert(0, a));

        StartCommand = new AsyncRelayCommand(()=> _plc.StartAsync(),()=>IsConnected && _state == DeviceState.Idle);

        StopCommand = new AsyncRelayCommand(() => _plc.StopAsync(),()=>_state==DeviceState.Running);

        ResetCommand = new AsyncRelayCommand(()=>_plc.ResetAsync(),()=> _state is DeviceState.Alarm or DeviceState.EStop);
    }

    public void Start() => _polling.Start();
    public void Stop() => _polling.Stop();

    private void OnStatusUpdated(LineStatus s)
    {
        if (s.State != State)
        {
            State = s.State;   
            Application.Current.Dispatcher.BeginInvoke(RefreshCommands);
        }

        Temperature = s.Temperature;
        Voltage = s.Voltage;
        Resistance = s.Resistance;
        StateText = s.State switch
        {
            DeviceState.Idle => "待机",
            DeviceState.Running => "运行",
            DeviceState.Alarm => "报警",
            DeviceState.EStop => "急停",
            _ => "未知"
        };
    }

    private void RefreshCommands()
    {
        StartCommand.RaiseCanExecuteChanged();
        StopCommand.RaiseCanExecuteChanged();
        ResetCommand.RaiseCanExecuteChanged();
    }
}