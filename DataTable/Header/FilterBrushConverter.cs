using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Media;
using ItemsViewer.Collection;

namespace DataTable.Header
{
    internal class FilterBrushConverter : IMultiValueConverter
    {
        private int Column;

        public FilterBrushConverter(int column)
        {
            Column = column;
        }

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values != null && values.Length == 3 && values[0] is Brush def && values[1] is Brush enabled && values[2] is FilterManager.ColumnGetter getter)
                return getter.Contains(Column) ? def : enabled;
            return Brushes.Transparent;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
