using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Data;
using ItemsViewer;
using System.Windows.Shapes;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;

namespace DataTable
{
    public class SearchControl : Border, INotifyPropertyChanged
    {
        private bool isSearch = true;
        private bool isReplace = true;
        private bool isLevelsFilter = false;
        private TextBox SearchText;
        private TextBox ReplaceText;
        private CheckBox Reg;
        private TextBox LevelFilterText;

        private Table Table;

        public event PropertyChangedEventHandler PropertyChanged;

        public bool IsSearch { get => isSearch; set { if (isSearch != value) { isSearch = value; NotifyPropertyChanged(); } } }

        public bool IsReplace { get => isReplace; set { if (isReplace != value) { isReplace = value; NotifyPropertyChanged(); } } }

        public bool IsLevelsFilter { get => isLevelsFilter; set { if (isLevelsFilter != value) { isLevelsFilter = value; NotifyPropertyChanged(); } } }

        public SearchControl(Table parent)
        {
            Table = parent;

            Width = 250;
            Grid.SetRow(this, 1);
            HorizontalAlignment = HorizontalAlignment.Right;
            VerticalAlignment = VerticalAlignment.Top;
            Visibility = Visibility.Collapsed;
            FocusVisualStyle = null;
            PreviewKeyDown += SearchControl_PreviewKeyDown;
            BorderThickness = new Thickness(1);
            BorderBrush = Brushes.Gray;
            Background = Brushes.LightGray;
            Margin = new Thickness(0, -1, 0, 0);

            Grid grid = new Grid();
            Child = grid;

            grid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());

            GridSplitter gridSplitter = new GridSplitter() { Width = 5, HorizontalAlignment = HorizontalAlignment.Stretch, Focusable = false };
            gridSplitter.SetBinding(GridSplitter.BackgroundProperty, new Binding(nameof(Background)) { Source = this });
            gridSplitter.DragDelta += GridSplitter_DragDelta; Grid.SetColumn(gridSplitter, 0);
            grid.Children.Add(gridSplitter);

            StackPanel stackPanel = new StackPanel() { Margin = new Thickness(6) };
            Grid.SetColumn(stackPanel, 1);
            grid.Children.Add(stackPanel);

            string cn = Thread.CurrentThread.CurrentUICulture.Name;

            Grid g1 = new Grid();
            TextBlock hb = new TextBlock() { Text = cn == "ru-RU" ? "Поиск и замена" : "Search and Replace" };
            Path p = new Path() { Stretch = Stretch.None, Data = Geometry.Parse("M0,0 L8,8 M0,8 L8,0"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, StrokeThickness = 1.5 };
            Border cb = new Border() { HorizontalAlignment = HorizontalAlignment.Right, Focusable = false, Background = new SolidColorBrush(new Color()), Child = p };
            Setter setterA = new Setter() { Property = Border.BorderBrushProperty, Value = Table.IconColor };
            Trigger trigger = new Trigger() { Property = Border.IsMouseOverProperty, Value = true, Setters = { setterA }, };
            Setter setterE = new Setter(Border.BorderBrushProperty, Table.EnabledIconColor);
            cb.Style = new Style(typeof(Border)) { Triggers = { trigger }, Setters = { setterE } };
            p.SetBinding(Path.StrokeProperty, new Binding(nameof(Border.BorderBrush)) { Source = cb });

            cb.MouseDown += SearchCloseButton_Click;
            g1.Children.Add(hb);
            g1.Children.Add(cb);

            Grid g2 = new Grid() { Height = 22, Margin = new Thickness(0, 8, 0, 0) };
            g2.SetBinding(GridSplitter.IsEnabledProperty, new Binding(nameof(IsSearch)) { Source = this });
            g2.ColumnDefinitions.Add(new ColumnDefinition() { MaxWidth = 45 });
            g2.ColumnDefinitions.Add(new ColumnDefinition());
            g2.ColumnDefinitions.Add(new ColumnDefinition() { MaxWidth = 80 });
            TextBlock pt = new TextBlock() { Text = cn == "ru-RU" ? "Поиск" : "Search" };
            SearchText = new TextBox();
            Button pb = new Button() { Content = cn == "ru-RU" ? "Найти" : "Find", Margin = new Thickness(5, 0, 0, 0) };
            pb.Click += SearchButton_Click;
            Grid.SetColumn(SearchText, 1);
            Grid.SetColumn(pb, 2);
            g2.Children.Add(pt);
            g2.Children.Add(SearchText);
            g2.Children.Add(pb);

            Grid g3 = new Grid() { Height = 22, Margin = new Thickness(0, 5, 0, 0) };
            g3.SetBinding(GridSplitter.IsEnabledProperty, new Binding(nameof(IsReplace)) { Source = this });
            g3.ColumnDefinitions.Add(new ColumnDefinition() { MaxWidth = 45 });
            g3.ColumnDefinitions.Add(new ColumnDefinition());
            g3.ColumnDefinitions.Add(new ColumnDefinition() { MaxWidth = 80 });
            TextBlock rt = new TextBlock() { Text = cn == "ru-RU" ? "Замена" : "Replacement" };
            ReplaceText = new TextBox();
            Button rb = new Button() { Content = cn == "ru-RU" ? "Заменить" : "Replace", Margin = new Thickness(5, 0, 0, 0) };
            rb.Click += ReplaceButton_Click;
            Grid.SetColumn(ReplaceText, 1);
            Grid.SetColumn(rb, 2);
            g3.Children.Add(rt);
            g3.Children.Add(ReplaceText);
            g3.Children.Add(rb);

            Reg = new CheckBox() { Content = cn == "ru-RU" ? "Учитывать регистр" : "Match case", Margin = new Thickness(0, 5, 0, 0) };

            Grid g4 = new Grid() { Height = 22, Margin = new Thickness(0, 20, 0, 10) };
            g4.SetBinding(GridSplitter.VisibilityProperty, new Binding(nameof(IsLevelsFilter)) { Source = this, Converter = new BooleanToVisibilityConverter() });
            g4.ColumnDefinitions.Add(new ColumnDefinition() { MaxWidth = 45 });
            g4.ColumnDefinitions.Add(new ColumnDefinition());
            g4.ColumnDefinitions.Add(new ColumnDefinition() { MaxWidth = 80 });
            TextBlock lt = new TextBlock() { Text = cn == "ru-RU" ? "Уровни" : "Levels" };
            LevelFilterText = new TextBox();
            Button fb = new Button() { Content = cn == "ru-RU" ? "Применить" : "Apply", Margin = new Thickness(5, 0, 0, 0) };
            fb.Click += FilterButton_Click;
            Grid.SetColumn(LevelFilterText, 1);
            Grid.SetColumn(fb, 2);
            g4.Children.Add(lt);
            g4.Children.Add(LevelFilterText);
            g4.Children.Add(fb);

            stackPanel.Children.Add(g1);
            stackPanel.Children.Add(g2);
            stackPanel.Children.Add(g3);
            stackPanel.Children.Add(Reg);
            stackPanel.Children.Add(g4);
        }

        private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void Open()
        {
            Visibility = Visibility.Visible;
            if (SearchText != null)
            {
                string t = SearchText.Text;
                SearchText.Text = null;
                SearchText.SelectedText = t;
                SearchText.Focus();
            }
        }

        public void Close()
        {
            Visibility = Visibility.Collapsed;
            Table.Focus();
        }

        private void SearchCloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void SearchControl_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool handled = true;
            Key key = e.Key;
            switch (key)
            {
                case Key.Escape:
                    SearchCloseButton_Click(null, null);
                    break;
                case Key.Enter:
                    if (ReplaceText.IsFocused)
                    {
                        ReplaceButton_Click(sender, e);
                    }
                    else if (LevelFilterText.IsFocused)
                    {
                        FilterButton_Click(sender, e);
                    }
                    else
                    {
                        SearchButton_Click(null, null);
                    }

                    break;
                default:
                    handled = false;
                    break;
            }
            if (handled)
            {
                e.Handled = true;
            }
            else
            {
                base.OnKeyDown(e);
            }
        }

        private void GridSplitter_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
        {
            double ns = ActualWidth - e.HorizontalChange;
            if (ns > 150 && ns < Table.ItemsBorder.ActualWidth)
            {
                Width = ns;
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            Table table = Table;
            int iCount = table.ItemsCollection.Count;
            bool reg = Reg.IsChecked.Value;
            string sValue = reg ? SearchText.Text : SearchText.Text.ToLower();
            if (iCount == 0 || string.IsNullOrEmpty(sValue))
            {
                return;
            }

            ITableRow row = table.FocusItem == null ? table.ItemsCollection.GetItem(0) as ITableRow : table.FocusItem.Source as ITableRow;
            ViewItem item = table.FocusItem == null ? table.ItemsCollection.GetViewItem(0) : table.FocusItem;
            if (row == null || item == null)
            {
                return;
            }

            int fc = Searcher(row, table.FocusColumn + 1, sValue, reg);
            if (fc > -1)
            {
                table.FocusColumn = fc;
                return;
            }
            for (int i = item.Index + 1; i < iCount; i++)
            {
                fc = Searcher(table.ItemsCollection.GetItem(i) as ITableRow, 0, sValue, reg);
                if (fc > -1)
                {
                    table.FocusColumn = fc;
                    table.SetFocus(table.ItemsCollection.GetViewItem(i).Index);
                    return;
                }
            }
            for (int i = 0; i <= item.Index; i++)
            {
                fc = Searcher(table.ItemsCollection.GetItem(i) as ITableRow, 0, sValue, reg);
                if (fc > -1)
                {
                    table.FocusColumn = fc;
                    table.SetFocus(table.ItemsCollection.GetViewItem(i).Index);
                    return;
                }
            }
        }

        private static int Searcher(ITableRow row, int startColumn, string sValue, bool reg)
        {
            if (row != null && row.GetRowInfo() is CellInfo[] cells)
            {
                for (int i = startColumn; i < cells.Length; i++)
                {
                    if ((reg ? cells[i].Value : cells[i].Value?.ToLower())?.Contains(sValue) == true)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        private void ReplaceButton_Click(object sender, RoutedEventArgs e)
        {
            Table table = Table;
            int iCount = table.ItemsCollection.Count;
            bool reg = Reg.IsChecked.Value;
            string sValue = reg ? SearchText.Text : SearchText.Text.ToLower();
            string rValue = ReplaceText.Text;
            if (iCount == 0 || string.IsNullOrEmpty(sValue))
            {
                return;
            }

            List<UndoRedoManager.ReadCommand> comands = new List<UndoRedoManager.ReadCommand>();
            for (int j = 0; j < iCount; j++)
            {
                if (table.ItemsCollection.GetItem(j) is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
                {
                    for (int i = 0; i < cells.Length; i++)
                    {
                        if (!cells[i].ReadOnly && cells[i].Value is string value && !string.IsNullOrEmpty(value))
                        {
                            if ((reg ? value.Replace(sValue, rValue) : ReplaceIgnoreCase(value, sValue, rValue)) is string newVal && newVal != value)
                            {
                                row.SetValue(i, newVal);
                                comands.Add(new UndoRedoManager.ReadCommand(row, value, newVal, i));
                            }
                        }
                    }
                }
            }

            if (table.IsUndoRedo && comands.Count > 0)
            {
                table.UndoRedoManager.RegistredNewCommand(comands);
            }
        }

        private static string ReplaceIgnoreCase(string input, string pattern, string replacement)
        {

            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(pattern))
            {
                return input;
            }

            string il = input.ToLower();
            string pl = pattern.ToLower();
            string ret = input;
            for (int i = input.Length - pattern.Length; i >= 0; i--)
            {
                if (il.Substring(i, pl.Length) == pl)
                {
                    ret = input.Substring(0, i) + replacement + input.Substring(i + pl.Length, input.Length - (i + pl.Length));
                }
            }

            return ret;
        }

        private void FilterButton_Click(object sender, RoutedEventArgs e)
        {
            Table table = Table;
            table.ItemsCollection.Filter.Remove(table.ItemsCollection.Filter.GetItems(-1));
            if (ToIntArray(LevelFilterText.Text) is List<int> items && items.Any())
            {
                foreach (int item in items)
                {
                    table.ItemsCollection.Filter.Add(new Header.FilterItem((byte)item));
                }
            }
        }

        public static List<int> ToIntArray(string value) => ToIntArray(value, new char[] { '…', '.', '—', '–', '−', '-', ':' }, new char[] { ' ', ',', ';' });

        public static List<int> ToIntArray(string value, char[] rangeSeparators, char[] separators)
        {
            List<int> array = new List<int>();
            if (!string.IsNullOrEmpty(value) && rangeSeparators?.Length > 0 && separators?.Length > 0)
            {
                char rc = rangeSeparators.First();
                char sc = separators.First();
                for (int i = 0; i < rangeSeparators.Length; i++)
                {
                    value = value.Replace(rangeSeparators[i], rc);
                }

                for (int i = 0; i < separators.Length; i++)
                {
                    value = value.Replace(separators[i], sc);
                }

                value = new string(value.Where(c => char.IsDigit(c) || c == rc || c == sc).ToArray());
                string[] values = value.Split(sc);
                for (int i = 0; i < values.Length; i++)
                {
                    int[] range = values[i].Split(rc).Select(x => int.TryParse(x, out int v) ? v : 0).Where(x => x > 0).ToArray();
                    if (range.Length == 1)
                    {
                        array.Add(range[0]);
                    }
                    else
                    {
                        for (int j = 1; j < range.Length; j++)
                        {
                            array.AddRange(Enumerable.Range(Math.Min(range[j - 1], range[j]), Math.Abs(range[j - 1] - range[j]) + 1));
                        }
                    }
                }
            }
            return array.Distinct().OrderBy(x => x).ToList();
        }
    }
}
