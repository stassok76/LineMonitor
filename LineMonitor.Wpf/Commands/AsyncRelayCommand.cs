using System.Windows.Input;
using Serilog;

namespace LineMonitor.Wpf.Commands;

public class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExecute;     // 新增
    private bool _isRunning;

    // 新增第二个参数，可以不传
    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    // 改：执行中不能点；另外还要看外部传进来的条件
    public bool CanExecute(object? parameter)
        => !_isRunning && (_canExecute?.Invoke() ?? true);

    // 新增：让外部通知按钮"重新判断一下能不能点"
    public void RaiseCanExecuteChanged()
        => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    public async void Execute(object? parameter)
    {
        _isRunning = true;
        RaiseCanExecuteChanged();
        try
        {
            await _execute();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "命令执行失败");
        }
        finally
        {
            _isRunning = false;
            RaiseCanExecuteChanged();
        }
    }
}