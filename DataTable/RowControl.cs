using DataTable.Header;
using ItemsViewer;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DataTable
{
    public interface IRowControl
    {
        Table ParentTable { get; }

        object DataContext { get; }

        ICellsContainer Cells { get; }
    }

    public interface ICellsContainer
    {
        int Count { get; }

        Grid GetCell(int index);
    }

    public class RowControl : Grid, IRowControl
    {
        private static readonly BooleanToVisibilityConverter BVC = new BooleanToVisibilityConverter();
        private static readonly BooleanToVisibilityConverter BVCI = new BooleanToVisibilityConverter() { Inversion = true };

        private Table _parent;
        private readonly ICellsContainer _cells;
        private object _dataContext;
        private bool _isDragCapture;
        private readonly Grid _rowGrid = new Grid() { Margin = new Thickness(1, 0, 0, 0) };
        private readonly Border _selectBorder = new Border() { Visibility = Visibility.Collapsed };
        private readonly Border _dropOverBorder = new Border() { Visibility = Visibility.Collapsed };
        private readonly Border _focusBorder = new Border() { BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 1, 1), Visibility = Visibility.Collapsed };
        private readonly ToggleButton _droppedMarker = new ToggleButton() { Width = 9, Height = 9, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, VerticalContentAlignment = VerticalAlignment.Top, HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(3, 6, 3, 3), Focusable = false, BorderThickness = new Thickness(0), Padding = new Thickness(0) };

        public Table ParentTable => _parent;

        public ICellsContainer Cells => _cells;

        private bool IsDragCapture
        {
            get => _isDragCapture;
            set
            {
                if (_isDragCapture == value)
                {
                    return;
                }

                _isDragCapture = value;
                RefreshDragOverMarker();
            }
        }

        public RowControl()
        {
            Background = new SolidColorBrush(new Color { A = 0, R = 0, G = 0, B = 0 });
            AllowDrop = true;

            DataContextChanged += TableItem_DataContextChanged;
            MouseMove += TableItem_MouseMove;
            DragOver += TableItem_DragOver;
            DragLeave += TableItem_DragLeave;
            PreviewDrop += TableItem_PreviewDrop;
            Children.Add(_selectBorder);
            Children.Add(_dropOverBorder);
            Children.Add(_rowGrid);
            _selectBorder.SetBinding(VisibilityProperty, new Binding(nameof(ViewItem.Selected)) { Converter = BVC });
            _focusBorder.SetBinding(VisibilityProperty, new Binding(nameof(ViewItem.Focused)) { Converter = BVC });
            _droppedMarker.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(IChildCollection.Dropped)) { Mode = BindingMode.TwoWay });
            _droppedMarker.SetBinding(VisibilityProperty, new Binding(nameof(IChildCollection.DropMarkVisible)) { Converter = BVC });
            _droppedMarker.Click += DroppedMarker_Click;
            Path p1 = new Path() { Data = Geometry.Parse("M 1,4.5 8,4.5"), Stroke = Brushes.Black };
            Path p2 = new Path() { Data = Geometry.Parse("M 4.5,1 4.5,8"), Stroke = Brushes.Black };
            p2.SetBinding(VisibilityProperty, new Binding(nameof(IChildCollection.Dropped)) { Converter = BVCI });
            _droppedMarker.Content = new Grid() { Children = { p1, p2 } };
            SetColumnSpan(_focusBorder, 2);
            _cells = new CellSelector(this);
        }

        private void DroppedMarker_Click(object sender, RoutedEventArgs e)
        {
            if (_parent != null && (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift && _dataContext is IChildCollection vc)
            {
                _parent.SetDrop(vc);
            }
        }


        //DragDrop

        private void TableItem_MouseMove(object sender, MouseEventArgs e)
        {
            if (_parent != null && !_parent.IsEditing && DataContext is ViewItem viewItem && _parent.DragDropOptions.IsPossibleDrag && Mouse.LeftButton == MouseButtonState.Pressed && viewItem.Selected &&
               PointToScreen(Mouse.GetPosition(this)) is Point npm && (Math.Abs(_parent.DragPoint.X - npm.X) > 2 || Math.Abs(_parent.DragPoint.Y - npm.Y) > 2))
            {
                List<object> items = _parent.GetSelectList<object>(out int level);
                ClipboardData data = new ClipboardData(level, _parent.ItemsCollection.SourceItemType, items);
                _parent.IsDoDragDrop = true;
                DragDrop.DoDragDrop(this, data, DragDropEffects.Move);
                if (data.IsRemove)
                {
                    _parent.Remove(_parent.IsUndoRedo, false);
                }

                _parent.IsDoDragDrop = false;
            }
        }

        private void TableItem_DragOver(object sender, DragEventArgs e)
        {
            e.Handled = true;
            if (_parent != null && _parent.DragDropOptions.IsPossibleDrop &&
                ((_parent.DragDropOptions.IsDropFiles && e.Data.GetDataPresent(DataFormats.FileDrop)) ||
                (e.Data.GetDataPresent(typeof(ClipboardData).FullName) &&
                (_parent.DragDropOptions.DropType == DragDropOptions.DropTypes.Full || (_parent.DragDropOptions.DropType == DragDropOptions.DropTypes.Local && _parent.IsDoDragDrop)))))
            {
                IsDragCapture = true;
                return;
            }
            IsDragCapture = false;
            e.Effects = DragDropEffects.None;
        }

        private void TableItem_DragLeave(object sender, DragEventArgs e)
        {
            IsDragCapture = false;
        }

        private void TableItem_PreviewDrop(object sender, DragEventArgs e)
        {
            IsDragCapture = false;
            e.Handled = true;
            if (_parent != null && _parent.DragDropOptions.IsPossibleDrop && DataContext is ViewItem viewItem)
            {
                if (_parent.DragDropOptions.IsDropFiles && e.Data.GetData(DataFormats.FileDrop) is string[] files)
                {
                    int level = DataContext is IChildCollection collection ? collection.DropLevel : 1;
                    if (_parent.DragDropOptions.IsDropFiles && _parent.FilesToItem(files, ref level) is List<object> items)
                    {
                        _parent.InsertItems(null, items, level, viewItem);
                    }
                }
                else if (e.Data.GetData(typeof(ClipboardData).FullName) is ClipboardData dp && dp.GetObject(_parent.ItemsCollection.SourceItemType, true) is List<object> items &&
                    (_parent.DragDropOptions.DropType == DragDropOptions.DropTypes.Full || (_parent.DragDropOptions.DropType == DragDropOptions.DropTypes.Local && _parent.IsDoDragDrop)))
                {
                    if (_parent.IsDoDragDrop)
                    {
                        _parent.InsertItems(_parent, items, dp.DropLevel, viewItem);
                    }
                    else
                    {
                        dp.IsRemove = true;
                        _parent.InsertItems(null, items, dp.DropLevel, viewItem);
                    }
                }
            }
        }

        //View

        private void TableItem_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is INotifyPropertyChanged oldChanged)
            {
                oldChanged.PropertyChanged -= ViewContext_PropertyChanged;
            }

            if (e.NewValue is INotifyPropertyChanged newChanged)
            {
                newChanged.PropertyChanged += ViewContext_PropertyChanged;
            }

            _dataContext = e.NewValue;
            Refresh();
        }

        private void ViewContext_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ViewItem.Selected) && e.PropertyName != nameof(ViewItem.Focused) && e.PropertyName != nameof(IChildCollection.Dropped))
            {
                Refresh();
            }
        }

        private void _parent_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Table.FocusColumn))
            {
                RefreshFocus();
            }
        }

        private void Cell_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left)
            {
                return;
            }

            if (_parent != null)
            {
                _parent.EndEdit(true);
                _parent.FocusColumn = _rowGrid.Children.IndexOf(sender as UIElement);
                _parent.DragPoint = PointToScreen(Mouse.GetPosition(this));
            }
            if (e.ClickCount > 1)
            {
                _parent.Edit();
                e.Handled = true;
            }
        }

        private void RefreshFocus()
        {
            if (DataContext is ViewItem vi && vi.Source is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
            {
                int focusColumn = CellInfo.GetFocusColumn(cells, _parent.FocusColumn);
                if (_focusBorder.Parent is Grid oldFocusCell && _rowGrid.Children.IndexOf(oldFocusCell) != focusColumn)
                {
                    oldFocusCell.Children.Remove(_focusBorder);
                }

                if (_focusBorder.Parent == null && focusColumn >= 0 && focusColumn < _rowGrid.Children.Count)
                {
                    ((Grid)_rowGrid.Children[focusColumn]).Children.Add(_focusBorder);
                }
            }
        }

        private void RefreshDragOverMarker()
        {
            if (IsDragCapture)
            {
                _dropOverBorder.Visibility = Visibility.Visible;
            }
            else
            {
                _dropOverBorder.Visibility = Visibility.Collapsed;
            }
        }

        protected virtual void Refresh()
        {
            if (Dispatcher.Thread != Thread.CurrentThread)
            {
                try
                {
                    Dispatcher.Invoke(Refresh);
                }
                catch (Exception)
                {

                }
                return;
            }
            if (_parent == null)
            {
                DependencyObject obj = VisualTreeHelper.GetParent(this);
                while (obj != null)
                {
                    if (obj is Table table)
                    {
                        _parent = table;
                        _parent.PropertyChanged += _parent_PropertyChanged;
                        _selectBorder.SetBinding(Border.BackgroundProperty, new Binding(nameof(Table.SelectBackground)) { Source = _parent });
                        _focusBorder.SetBinding(Border.BorderBrushProperty, new Binding(nameof(Table.FocusCellBorderBrush)) { Source = _parent });
                        _dropOverBorder.SetBinding(Border.BackgroundProperty, new Binding(nameof(Table.DropOverBackground)) { Source = _parent });
                        ContextMenu = _parent.GetItemContextMenu();
                        break;
                    }
                    else
                    {
                        obj = VisualTreeHelper.GetParent(obj);
                    }
                }
            }
            if (DataContext is ViewItem vi && vi.Source is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
            {
                //Удаление лишних ячеек
                int childrenCount = _rowGrid.Children.Count;
                if (childrenCount > cells.Length)
                {
                    _rowGrid.Children.RemoveRange(cells.Length, childrenCount - cells.Length);
                    _rowGrid.ColumnDefinitions.RemoveRange(cells.Length, childrenCount - cells.Length);
                }

                int sh = -1;
                int eh = -1;
                for (int i = 0; i < cells.Length; i++)
                {
                    //Добавление ячеек
                    if (i >= childrenCount)
                    {
                        ColumnDefinition cd = new ColumnDefinition();
                        if (_parent.IsNoneColumn)
                        {
                            cd.SetBinding(ColumnDefinition.WidthProperty, new Binding(nameof(_parent.ItemsBorder.ActualWidth)) { Source = _parent.ItemsBorder });
                        }
                        else
                        {
                            cd.SetBinding(ColumnDefinition.WidthProperty, new Binding(nameof(Header.HeaderCell.Width)) { Source = _parent.Header[i] });
                        }

                        _rowGrid.ColumnDefinitions.Add(cd);

                        Grid newCell = new Grid() { Background = new SolidColorBrush(new Color { A = 0, R = 0, G = 0, B = 0 }), AllowDrop = true };
                        Grid container = new Grid();
                        Border border = new Border() { BorderThickness = new Thickness(1), Margin = new Thickness(-1, -1, 0, 0) };
                        TextBlock textBlock = new TextBlock() { TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(3, 1, 3, 4) };
                        SetColumn(newCell, i);
                        container.Children.Add(textBlock);
                        newCell.Children.Add(border);
                        newCell.Children.Add(container);
                        _rowGrid.Children.Add(newCell);
                        newCell.MouseDown += Cell_MouseDown;
                        border.SetBinding(Border.BorderBrushProperty, new Binding(nameof(Table.BordersBrush)) { Source = _parent });
                        if (i == 0 && vi.Source is IChildCollection)
                        {
                            newCell.Children.Add(_droppedMarker);
                            ColumnDefinition dmcd = new ColumnDefinition();
                            newCell.ColumnDefinitions.Add(dmcd);
                            newCell.ColumnDefinitions.Add(new ColumnDefinition());
                            dmcd.SetBinding(ColumnDefinition.WidthProperty, new Binding(nameof(IChildCollection.DropLevel)) { Converter = new LevelToWidthConverter() });
                            SetColumnSpan(border, 2);
                            SetColumn(container, 2);
                        }
                        CellCreated();
                    }

                    //Обновление ячеек
                    Grid cell = _rowGrid.Children[i] as Grid;
                    cell.Background = new SolidColorBrush(cells[i].Background);
                    cell.ToolTip = cells[i].ToolTip;
                    TextBlock text = (TextBlock)((Grid)cell.Children[1]).Children[0];
                    text.Text = cells[i].Value;
                    text.TextWrapping = cells[i].TextWrapping;
                    text.TextAlignment = cells[i].TextAlignment;
                    SetColumnSpan(cell, (cells[i].ColumnSpan > 0 ? cells[i].ColumnSpan : 1));
                    if (i >= sh && i <= eh)
                    {
                        cell.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        cell.Visibility = Visibility.Visible;
                        sh = i;
                        eh = i + cells[i].ColumnSpan - 1;
                    }
                }
                RefreshFocus();
                _isDragCapture = false;
                RefreshDragOverMarker();
            }
            else
            {
                _rowGrid.Children.Clear();
                _rowGrid.ColumnDefinitions.Clear();
            }
        }

        protected virtual void CellCreated()
        {

        }

        public class CellSelector : ICellsContainer
        {
            private readonly RowControl _source;

            public int Count => _source._rowGrid.Children.Count;

            internal CellSelector(RowControl source)
            {
                _source = source;
            }

            public Grid GetCell(int index)
            {
                return _source != null && index >= 0 && index < _source._rowGrid.Children.Count ? (Grid)((Grid)_source._rowGrid.Children[index]).Children[1] : null;
            }
        }

        private class BooleanToVisibilityConverter : IValueConverter
        {
            public bool Inversion { get; set; }

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
                value is bool b && b == true ? (Inversion ? Visibility.Collapsed : Visibility.Visible) : (Inversion ? Visibility.Visible : Visibility.Collapsed);

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
        }
    }

    public class PropMngControl : Grid, IRowControl
    {
        private static readonly BooleanToVisibilityConverter BVC = new BooleanToVisibilityConverter();
        private static readonly BooleanToVisibilityConverter BVCI = new BooleanToVisibilityConverter() { Inversion = true };

        private Table _parent;
        private readonly ICellsContainer _cells;
        private object _dataContext;
        private bool _isDragCapture;
        private readonly Grid _rowGrid = new Grid() { Margin = new Thickness(1, 6, 4, 6) };
        private readonly Border _selectBorder = new Border() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, -1, 0, 0) };
        private readonly Border _dropOverBorder = new Border() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, -1, 0, 0) };
        private readonly Border _focusBorder = new Border() { BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 1, 1), Visibility = Visibility.Collapsed };
        private readonly ToggleButton _droppedMarker = new ToggleButton() { Width = 9, Height = 9, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, VerticalContentAlignment = VerticalAlignment.Top, HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(3, 6, 3, 3), Focusable = false, BorderThickness = new Thickness(0), Padding = new Thickness(0) };

        public Table ParentTable => _parent;

        public ICellsContainer Cells => _cells;

        private bool IsDragCapture
        {
            get => _isDragCapture;
            set
            {
                if (_isDragCapture == value)
                {
                    return;
                }

                _isDragCapture = value;
                RefreshDragOverMarker();
            }
        }

        public PropMngControl()
        {
            Background = new SolidColorBrush(new Color { A = 0, R = 0, G = 0, B = 0 });
            AllowDrop = true;

            DataContextChanged += TableItem_DataContextChanged;
            MouseMove += TableItem_MouseMove;
            DragOver += TableItem_DragOver;
            DragLeave += TableItem_DragLeave;
            PreviewDrop += TableItem_PreviewDrop;
            Children.Add(_selectBorder);
            Children.Add(_dropOverBorder);
            Children.Add(_rowGrid);
            _selectBorder.SetBinding(VisibilityProperty, new Binding(nameof(ViewItem.Selected)) { Converter = BVC });
            _focusBorder.SetBinding(VisibilityProperty, new Binding(nameof(ViewItem.Focused)) { Converter = BVC });
            _droppedMarker.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(IChildCollection.Dropped)) { Mode = BindingMode.TwoWay });
            _droppedMarker.SetBinding(VisibilityProperty, new Binding(nameof(IChildCollection.DropMarkVisible)) { Converter = BVC });
            _droppedMarker.Click += DroppedMarker_Click;
            Path p1 = new Path() { Data = Geometry.Parse("M 1,4.5 8,4.5"), Stroke = Brushes.Black };
            Path p2 = new Path() { Data = Geometry.Parse("M 4.5,1 4.5,8"), Stroke = Brushes.Black };
            p2.SetBinding(VisibilityProperty, new Binding(nameof(IChildCollection.Dropped)) { Converter = BVCI });
            _droppedMarker.Content = new Grid() { Children = { p1, p2 } };
            SetColumn(_focusBorder, 2);
            _cells = new CellSelector(this);
        }

        private void DroppedMarker_Click(object sender, RoutedEventArgs e)
        {
            if (_parent != null && (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift && _dataContext is IChildCollection vc)
            {
                _parent.SetDrop(vc);
            }
        }


        //DragDrop

        private void TableItem_MouseMove(object sender, MouseEventArgs e)
        {
            if (_parent != null && !_parent.IsEditing && DataContext is ViewItem viewItem && _parent.DragDropOptions.IsPossibleDrag && Mouse.LeftButton == MouseButtonState.Pressed && viewItem.Selected &&
               PointToScreen(Mouse.GetPosition(this)) is Point npm && (Math.Abs(_parent.DragPoint.X - npm.X) > 2 || Math.Abs(_parent.DragPoint.Y - npm.Y) > 2))
            {
                List<object> items = _parent.GetSelectList<object>(out int level);
                ClipboardData data = new ClipboardData(level, _parent.ItemsCollection.SourceItemType, items);
                _parent.IsDoDragDrop = true;
                DragDrop.DoDragDrop(this, data, DragDropEffects.Move);
                if (data.IsRemove)
                {
                    _parent.Remove(_parent.IsUndoRedo, false);
                }

                _parent.IsDoDragDrop = false;
            }
        }

        private void TableItem_DragOver(object sender, DragEventArgs e)
        {
            e.Handled = true;
            if (_parent != null && _parent.DragDropOptions.IsPossibleDrop &&
                ((_parent.DragDropOptions.IsDropFiles && e.Data.GetDataPresent(DataFormats.FileDrop)) ||
                (e.Data.GetDataPresent(typeof(ClipboardData).FullName) &&
                (_parent.DragDropOptions.DropType == DragDropOptions.DropTypes.Full || (_parent.DragDropOptions.DropType == DragDropOptions.DropTypes.Local && _parent.IsDoDragDrop)))))
            {
                IsDragCapture = true;
                return;
            }
            IsDragCapture = false;
            e.Effects = DragDropEffects.None;
        }

        private void TableItem_DragLeave(object sender, DragEventArgs e)
        {
            IsDragCapture = false;
        }

        private void TableItem_PreviewDrop(object sender, DragEventArgs e)
        {
            IsDragCapture = false;
            e.Handled = true;
            if (_parent != null && _parent.DragDropOptions.IsPossibleDrop && DataContext is ViewItem viewItem)
            {
                if (_parent.DragDropOptions.IsDropFiles && e.Data.GetData(DataFormats.FileDrop) is string[] files)
                {
                    int level = DataContext is IChildCollection collection ? collection.DropLevel : 1;
                    if (_parent.DragDropOptions.IsDropFiles && _parent.FilesToItem(files, ref level) is List<object> items)
                    {
                        _parent.InsertItems(null, items, level, viewItem);
                    }
                }
                else if (e.Data.GetData(typeof(ClipboardData).FullName) is ClipboardData dp && dp.GetObject(_parent.ItemsCollection.SourceItemType, true) is List<object> items &&
                    (_parent.DragDropOptions.DropType == DragDropOptions.DropTypes.Full || (_parent.DragDropOptions.DropType == DragDropOptions.DropTypes.Local && _parent.IsDoDragDrop)))
                {
                    if (_parent.IsDoDragDrop)
                    {
                        _parent.InsertItems(_parent, items, dp.DropLevel, viewItem);
                    }
                    else
                    {
                        dp.IsRemove = true;
                        _parent.InsertItems(null, items, dp.DropLevel, viewItem);
                    }
                }
            }
        }

        //View

        private void TableItem_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is INotifyPropertyChanged oldChanged)
            {
                oldChanged.PropertyChanged -= ViewContext_PropertyChanged;
            }

            if (e.NewValue is INotifyPropertyChanged newChanged)
            {
                newChanged.PropertyChanged += ViewContext_PropertyChanged;
            }

            _dataContext = e.NewValue;
            Refresh();
        }

        private void ViewContext_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ViewItem.Selected) && e.PropertyName != nameof(ViewItem.Focused) && e.PropertyName != nameof(IChildCollection.Dropped))
            {
                Refresh();
            }
        }

        private void _parent_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Table.FocusColumn))
            {
                RefreshFocus();
            }
        }

        private void Cell_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left)
            {
                return;
            }

            if (_parent != null)
            {
                _parent.EndEdit(true);
                _parent.FocusColumn = _rowGrid.Children.IndexOf(sender as UIElement);
                _parent.DragPoint = PointToScreen(Mouse.GetPosition(this));
            }
            if (e.ClickCount > 1)
            {
                _parent.Edit();
                e.Handled = true;
            }
        }

        private void RefreshFocus()
        {
            if (DataContext is ViewItem vi && vi.Source is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
            {
                int focusColumn = CellInfo.GetFocusColumn(cells, _parent.FocusColumn);
                if (_focusBorder.Parent is Grid oldFocusCell && _rowGrid.Children.IndexOf(oldFocusCell) != focusColumn)
                {
                    oldFocusCell.Children.Remove(_focusBorder);
                }

                if (_focusBorder.Parent == null && focusColumn >= 0 && focusColumn < _rowGrid.Children.Count)
                {
                    ((Grid)_rowGrid.Children[focusColumn]).Children.Add(_focusBorder);
                }
            }
        }

        private void RefreshDragOverMarker()
        {
            if (IsDragCapture)
            {
                _dropOverBorder.Visibility = Visibility.Visible;
            }
            else
            {
                _dropOverBorder.Visibility = Visibility.Collapsed;
            }
        }

        protected virtual void Refresh()
        {
            if (Dispatcher.Thread != Thread.CurrentThread)
            {
                try
                {
                    Dispatcher.Invoke(Refresh);
                }
                catch (Exception)
                {

                }
                return;
            }
            if (_parent == null)
            {
                DependencyObject obj = VisualTreeHelper.GetParent(this);
                while (obj != null)
                {
                    if (obj is Table table)
                    {
                        _parent = table;
                        _parent.PropertyChanged += _parent_PropertyChanged;
                        _selectBorder.SetBinding(Border.BackgroundProperty, new Binding(nameof(Table.SelectBackground)) { Source = _parent });
                        _focusBorder.SetBinding(Border.BorderBrushProperty, new Binding(nameof(Table.FocusCellBorderBrush)) { Source = _parent });
                        _dropOverBorder.SetBinding(Border.BackgroundProperty, new Binding(nameof(Table.DropOverBackground)) { Source = _parent });
                        ContextMenu = _parent.GetItemContextMenu();
                        break;
                    }
                    else
                    {
                        obj = VisualTreeHelper.GetParent(obj);
                    }
                }
            }
            if (DataContext is ViewItem vi && vi.Source is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
            {
                //Удаление лишних ячеек
                int childrenCount = _rowGrid.Children.Count;
                if (childrenCount > cells.Length)
                {
                    _rowGrid.Children.RemoveRange(cells.Length, childrenCount - cells.Length);
                    _rowGrid.RowDefinitions.RemoveRange(cells.Length, childrenCount - cells.Length);
                }

                int sh = -1;
                int eh = -1;
                for (int i = 0; i < cells.Length; i++)
                {
                    //Добавление ячеек
                    if (i >= childrenCount)
                    {
                        RowDefinition rd = new RowDefinition();
                        rd.Height = GridLength.Auto;
                        _rowGrid.RowDefinitions.Add(rd);

                        Grid newCell = new Grid() { Background = new SolidColorBrush(new Color { A = 0, R = 0, G = 0, B = 0 }), AllowDrop = true };
                        _rowGrid.Children.Add(newCell);
                        SetRow(newCell, i);
                        ColumnDefinition dmcd = new ColumnDefinition();
                        ColumnDefinition hcd = new ColumnDefinition();
                        ColumnDefinition ccd = new ColumnDefinition();
                        newCell.ColumnDefinitions.Add(dmcd);
                        newCell.ColumnDefinitions.Add(hcd);
                        newCell.ColumnDefinitions.Add(ccd);
                        hcd.Width = GridLength.Auto;
                        if (vi.Source is IChildCollection)
                        {
                            dmcd.SetBinding(ColumnDefinition.WidthProperty, new Binding(nameof(IChildCollection.DropLevel)) { Converter = new LevelToWidthConverter() });
                        }
                        else
                        {
                            dmcd.Width = new GridLength(0);
                        }
                        if (_parent?.Header is HeaderCellSelector wh && i < wh.Count)
                        {
                            hcd.Width = new GridLength(wh[i].Width, GridUnitType.Pixel);
                        }
                        else
                        {
                            hcd.Width = new GridLength(0);
                        }

                        TextBlock textBlockHead = new TextBlock() { TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(3, 1, 3, 4) };
                        SetColumn(textBlockHead, 1);
                        newCell.Children.Add(textBlockHead);

                        Border border = new Border() { BorderThickness = new Thickness(1), Margin = new Thickness(-1, -1, 0, 0) };
                        SetColumn(border, 2);
                        border.SetBinding(Border.BorderBrushProperty, new Binding(nameof(Table.BordersBrush)) { Source = _parent });
                        newCell.Children.Add(border);

                        Grid container = new Grid() { Margin = new Thickness(0, 0, 1, 0)};
                        SetColumn(container, 2);
                        newCell.Children.Add(container);
                        newCell.MouseDown += Cell_MouseDown;

                        TextBlock textBlockContent = new TextBlock() { TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(3, 0, 3, 4) };
                        container.Children.Add(textBlockContent);

                        if (i == 0 && vi.Source is IChildCollection)
                        {
                            newCell.Children.Add(_droppedMarker);
                        }

                        CellCreated();
                    }

                    //Обновление ячеек
                    Grid cell = (Grid)_rowGrid.Children[i];
                    cell.Background = new SolidColorBrush(cells[i].Background);
                    cell.ToolTip = cells[i].ToolTip;
                    TextBlock textHead = (TextBlock)cell.Children[0];
                    textHead.Text = _parent?.Header is HeaderCellSelector th && i < th.Count ? th[i].Text : null;
                    TextBlock textCell = (TextBlock)((Grid)cell.Children[2]).Children[0];
                    textCell.Text = cells[i].Value;
                    textCell.TextWrapping = cells[i].TextWrapping;
                    textCell.TextAlignment = cells[i].TextAlignment;
                    SetRowSpan(cell, (cells[i].ColumnSpan > 0 ? cells[i].ColumnSpan : 1));
                    if (i >= sh && i <= eh)
                    {
                        cell.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        cell.Visibility = Visibility.Visible;
                        sh = i;
                        eh = i + cells[i].ColumnSpan - 1;
                    }
                }
                RefreshFocus();
                _isDragCapture = false;
                RefreshDragOverMarker();
            }
            else
            {
                _rowGrid.Children.Clear();
                _rowGrid.RowDefinitions.Clear();
            }
        }

        protected virtual void CellCreated()
        {

        }

        public class CellSelector : ICellsContainer
        {
            private readonly PropMngControl _source;

            public int Count => _source._rowGrid.Children.Count;

            internal CellSelector(PropMngControl source)
            {
                _source = source;
            }

            public Grid GetCell(int index)
            {
                return _source != null && index >= 0 && index < _source._rowGrid.Children.Count ? (Grid)((Grid)_source._rowGrid.Children[index]).Children[2] : null;
            }
        }

        private class BooleanToVisibilityConverter : IValueConverter
        {
            public bool Inversion { get; set; }

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
                value is bool b && b == true ? (Inversion ? Visibility.Collapsed : Visibility.Visible) : (Inversion ? Visibility.Visible : Visibility.Collapsed);

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
        }
    }
}