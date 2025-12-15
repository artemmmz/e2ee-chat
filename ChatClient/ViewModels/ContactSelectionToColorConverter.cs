using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace ChatClient.ViewModels;

public class ContactSelectionToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) {
        if (value is Models.Contact selectedContact && 
            parameter is Models.Contact currentContact)
        {
            if (selectedContact == currentContact)
            {
                return new SolidColorBrush(Color.Parse("#E0E0E0"));
            }
        }
            
        return Brushes.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) {
        throw new NotImplementedException();
    }
}