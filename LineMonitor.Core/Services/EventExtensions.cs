using Serilog;

namespace LineMonitor.Core.Services;

public static class EventExtensions
{
    public static void SafeInvoke<T>(this Action<T>? handler, T arg)
    {
        if (handler == null) return;

        foreach (Action<T> subscriber in handler.GetInvocationList())
        {
            try
            {
                subscriber(arg);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "事件订阅者 {Method} 出错", subscriber.Method.Name);
            }
        }
    }

    public static void SafeInvoke<T1, T2>(this Action<T1, T2>? handler, T1 arg1, T2 arg2)
    {
        if (handler == null) return;

        foreach (Action<T1, T2> subscriber in handler.GetInvocationList())
        {
            try
            {
                subscriber(arg1, arg2);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "事件订阅者 {Method} 出错", subscriber.Method.Name);
            }
        }
    }
}