using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using ItemsViewer;
using DataTable.Header;

namespace DataTable
{
    //General
    public partial class Table : ItemsViewerSelectable, INotifyPropertyChanged, INotifyCollectionChanged
    {
        public SearchControl SearchControl;
        internal UndoRedoManager UndoRedoManager;

        private int focusColumn;
        private bool trySort;
        private bool tryFilter;
        private bool isNoneColumn;


        public event PropertyChangedEventHandler PropertyChanged;

        public event NotifyCollectionChangedEventHandler CollectionChanged;

        public HeaderCellSelector Header { get; private set; }

        public int FocusColumn
        {
            get => focusColumn;
            set
            {
                int newValue = value < 0 ? 0 : Header == null ? value : value < Header.Count ? value : Header.Count - 1;
                if (focusColumn != newValue)
                {
                    focusColumn = newValue;
                    FocusColumnIntoView();
                    NotifyPropertyChanged();
                }
            }
        }

        public bool IsUndoRedo { get; set; } = true;

        public bool TrySort { get => trySort; set { if (trySort != value) { trySort = value; NotifyPropertyChanged(); } } }

        public bool TryFilter { get => tryFilter; set { if (tryFilter != value) { tryFilter = value; NotifyPropertyChanged(); } } }

        public bool IsCreateNewItems = true;

        public bool IsNoneColumn
        {
            get => isNoneColumn;
            set
            {
                if (isNoneColumn != value)
                {
                    isNoneColumn = value;
                    HeaderContainer.Visibility = isNoneColumn ? Visibility.Collapsed : Visibility.Visible;
                    Refresh();
                    NotifyPropertyChanged();
                }
            }
        }

        public Table()
        {
            DataTemplate d = new DataTemplate() { DataType = typeof(RowControl), VisualTree = new FrameworkElementFactory(typeof(RowControl)) };
            d.Seal();
            ItemTemplate = d;

            ViewRefreshed += Table_ViewRefreshed;
            FocusItemChanged += Table_FocusItemChanged;
            TextInput += Table_TextInput;
            ItemsBorder.DragOver += ItemsBorder_DragOver;
            ItemsBorder.Drop += ItemsBorder_Drop;
            ItemsSourceChanged += Table_ItemsSourceChanged;
            UndoRedoManager = new UndoRedoManager(this);

            HeaderContainer.Children.Add(new StackPanel() { Orientation = Orientation.Horizontal });
            Header = new HeaderCellSelector(this);

            SearchControl = new SearchControl(this);
            ControlGrid.Children.Add(SearchControl);
            Grid.SetRow(SearchControl, 1);
            SearchControl.SetBinding(Border.BackgroundProperty, new Binding(nameof(Table.HeaderBackground)) { Source = this });
            SearchControl.SetBinding(Border.BorderBrushProperty, new Binding(nameof(Table.BordersBrush)) { Source = this });
        }

        private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void Table_ItemsSourceChanged(object sender, EventArgs e)
        {
            IEnumerable<HeaderInfo> h = new HeaderInfo[0];
            try { h = ItemsCollection?.SourceItemType is Type t && Activator.CreateInstance(t) is ITableRow row ? row.GetHeader() : null; }
            catch { }
            SetHeader(h?.ToArray());
            UndoRedoClearBuffer();
            EndEdit(false);
        }

        public void SetHeader(HeaderInfo[] header)
        {
            Header = new HeaderCellSelector(this);
            Header.SetHeader(header);
        }

        public void SetHeader(Dictionary<string, double> header)
        {
            Header = new HeaderCellSelector(this);
            Header.SetHeader(header);
        }

        public void UndoRedoClearBuffer()
        {
            UndoRedoManager.ClearBuffer();
        }

        private void FocusColumnIntoView()
        {
            if (FocusColumn < 0 || FocusColumn >= Header.Count)
            {
                return;
            }

            double sp = 0;
            for (int i = 0; i < FocusColumn; i++)
            {
                sp += Header[i].Width;
            }

            double ep = sp + Header[FocusColumn].Width;
            if (sp < ItemsHSB.Value)
            {
                ItemsHSB_SetValue(sp);
            }
            else if (ItemsHSB.Value + ItemsBorder.ActualWidth < ep)
            {
                ItemsHSB_SetValue(ep - ItemsBorder.ActualWidth);
            }
        }

        internal override void Item_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (dropBlock)
            {
                return;
            }
            //if (e.PropertyName != nameof(ViewItem.Focused) && e.PropertyName != nameof(ViewItem.Selected) && e.PropertyName != nameof(IChildCollection.Dropped) && e.PropertyName != nameof(IChildCollection.DropMarkVisible))
            //    IsActual = false;
            base.Item_PropertyChanged(sender, e);
        }

        internal override void ItemCollection_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (dropBlock)
            {
                return;
            }

            if (!IsInserting && !IsRomoving && !UndoRedoManager.IsPerforming)
            {
                UndoRedoManager.ClearBuffer();
            }

            base.ItemCollection_CollectionChanged(sender, e);
            CollectionChanged?.Invoke(this, e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            EditorOnKeyDown(e);
            ItemManagerOnKeyDown(e);
            if (e.Handled)
            {
                return;
            }

            bool handled = true;
            Key key = e.Key;
            switch (key)
            {
                case Key.Left:
                {
                    if (ReferenceEquals(ItemTemplate.DataType, typeof(RowControl)))
                    {
                        if (FocusItem?.Source is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
                        {
                            FocusColumn = CellInfo.GetFocusColumn(cells, CellInfo.GetFocusColumn(cells, FocusColumn) - 1);
                        }
                        else
                        {
                            FocusColumn--;
                        }
                        ScrollIntoView(FocusItem);
                    }
                    else
                    {
                        handled = false;
                    }
                    break;
                }
                case Key.Right:
                {
                    if ((Type)ItemTemplate.DataType == typeof(RowControl))
                    {
                        if (FocusItem?.Source is ITableRow row && row.GetRowInfo() is CellInfo[] cells && FocusColumn > 0 && FocusColumn < cells.Length)
                        {
                            FocusColumn += cells[FocusColumn].ColumnSpan;
                        }
                        else
                        {
                            FocusColumn++;
                        }
                        ScrollIntoView(FocusItem);
                    }
                    else
                    {
                        handled = false;
                    }
                    break;
                }
                case Key.Up:
                {
                    if (ReferenceEquals(ItemTemplate.DataType, typeof(PropMngControl)))
                    {
                        int old = FocusColumn;
                        if (FocusItem?.Source is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
                        {
                            if (FocusColumn == 0)
                            {
                                if (ItemsCollection.Count > 0 && ItemsCollection.GetItem(0) != FocusItem)
                                {
                                    FocusColumn = Int32.MaxValue;
                                }
                                handled = false;
                            }
                            else
                            {
                                FocusColumn = CellInfo.GetFocusColumn(cells, CellInfo.GetFocusColumn(cells, FocusColumn) - 1);
                                ScrollIntoView(FocusItem);
                            }
                        }
                        else
                        {
                            FocusColumn--;
                            ScrollIntoView(FocusItem);
                        }
                    }
                    else
                    {
                        handled = false;
                    }
                    break;
                }
                case Key.Down:
                {
                    if ((Type)ItemTemplate.DataType == typeof(PropMngControl))
                    {
                        if (FocusItem?.Source is ITableRow row && row.GetRowInfo() is CellInfo[] cells && FocusColumn > 0 && FocusColumn < cells.Length)
                        {
                            int value = FocusColumn + cells[FocusColumn].ColumnSpan;
                            FocusColumn = value;
                            if (FocusColumn == value)
                            {
                                ScrollIntoView(FocusItem);
                            }
                            else
                            {
                                if (ItemsCollection.Count > 0 && ItemsCollection.GetItem(ItemsCollection.Count - 1) != FocusItem)
                                {
                                    FocusColumn = 0;
                                }
                                handled = false;
                            }
                        }
                        else
                        {
                            FocusColumn++;
                            ScrollIntoView(FocusItem);
                        }
                    }
                    else
                    {
                        handled = false;
                    }
                    break;
                }
                case Key.F:
                    if ((SearchControl.IsSearch || SearchControl.IsReplace) && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                    {
                        SearchControl.Open();
                    }
                    else
                    {
                        handled = false;
                    }
                    break;

                case Key.Z:
                    if (IsUndoRedo && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                    {
                        UndoRedoManager.Undo();
                    }
                    else
                    {
                        handled = false;
                    }
                    break;

                case Key.Y:
                    if (IsUndoRedo && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                    {
                        UndoRedoManager.Redo();
                    }
                    else
                    {
                        handled = false;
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


        //Костыль дроп уровней через шифт

        private bool dropBlock = false;
        public void SetDrop(IChildCollection vc)
        {
            dropBlock = true;
            bool value = vc.Dropped;
            int count = ItemsCollection.SourceContainer.Count;
            for (int i = count - 1; i >= 0; i--)
            {
                SetDrop(ItemsCollection.SourceContainer[i], vc.DropLevel, value);
            }

            vc.Dropped = !value;
            dropBlock = false;
            vc.Dropped = value;
        }

        private void SetDrop(object item, byte level, bool value)
        {
            if (item is IChildCollection collection)
            {
                if (collection.DropLevel == level)
                {
                    collection.Dropped = value;
                }
                else if (collection.DropLevel < level)
                {
                    for (int i = 0; i < collection.Count; i++)
                    {
                        SetDrop(collection[i], level, value);
                    }
                }
            }
        }
    }
}