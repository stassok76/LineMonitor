using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using LineMonitor.Core.Models;

namespace LineMonitor.Wpf.Converters;

public class StateToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not DeviceState state) return Brushes.Gray;

        return state switch
        {
            DeviceState.Idle => Brushes.Gold,
            DeviceState.Running => Brushes.LimeGreen,
            DeviceState.Alarm => Brushes.OrangeRed,
            DeviceState.EStop => Brushes.Red,
            _ => Brushes.Gray
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}