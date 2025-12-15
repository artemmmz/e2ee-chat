using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Layout;

namespace ChatClient.ViewModels;

public class MessageAlignmentConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isSentByMe)
        {
            if (isSentByMe)
                return HorizontalAlignment.Right;
            return HorizontalAlignment.Left;
        }
        return HorizontalAlignment.Stretch;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
