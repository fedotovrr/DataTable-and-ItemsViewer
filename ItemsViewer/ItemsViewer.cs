using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ItemsViewer.Collection;

namespace ItemsViewer
{
    //Отрисовка и скруллы
    public partial class ItemsViewer : UserControl
    {
        private object RefreshLock = new object();

        private int TopItemIndex;
        private int ViewCount;
        private double ScrollViewCount;
        private double ScrollOffset;
        private double PanelOffset;
        private System.Timers.Timer RefreshDelay = new System.Timers.Timer(3);

        internal Grid HeaderContainer = new Grid();
        internal Grid ControlGrid;
        private StackPanel ContentContainer;
        internal StackPanel ItemsPanel;
        internal Border ItemsBorder;
        private ScrollBar ItemsVSB;
        internal ScrollBar ItemsHSB;

        private Orientation _orientation = Orientation.Vertical;
        private bool _scrollable = true;
        private bool _reverse = false;

        private DataTemplate _itemTemplate;

        internal virtual ViewCollection ItemsCollection { get; set; }

        public event EventHandler ViewRefreshed;

        public event EventHandler ItemsSourceChanged;

        public double VerticalScrollValue
        {
            get => ItemsVSB.Value;
            set
            {
                if (ItemsVSB.Value != value)
                {
                    ItemsVSB.Value = value; Refresh();
                }
            }
        }

        public double HorizontalScrollValue
        {
            get => ItemsHSB.Value;
            set
            {
                if (ItemsHSB.Value != value)
                {
                    ItemsHSB.Value = value; RefreshHScroll();
                }
            }
        }

        public Orientation Orientation
        {
            get => _orientation;
            set
            {
                if (value != _orientation)
                {
                    _orientation = value; RefreshOrientation();
                }
            }
        }

        public bool Scrollable
        {
            get => _scrollable;
            set
            {
                if (value != _scrollable)
                {
                    _scrollable = value; RefreshOrientation();
                }
            }
        }

        public bool Reverse
        {
            get => _reverse;
            set
            {
                if (value != _reverse)
                {
                    _reverse = value; RefreshOrientation();
                }
            }
        }

        public event ScrollEventHandler VerticalScroll;

        public event ScrollEventHandler HorizontalScroll;

        private void RefreshOrientation()
        {
            if (_orientation == Orientation.Vertical)
            {
                ItemsHSB.Value = 0;
                ItemsHSB.Visibility = _scrollable ? Visibility.Visible : Visibility.Collapsed;
                ItemsVSB.Visibility = Visibility.Visible;
            }
            else
            {
                ItemsHSB.Visibility = Visibility.Visible;
                ItemsVSB.Visibility = _scrollable ? Visibility.Visible : Visibility.Collapsed;
                ItemsVSB.Value = 0;
            }
            ItemsPanel.Orientation = _orientation;
            ContentContainer.Orientation = _orientation == Orientation.Vertical ? (_scrollable ? Orientation.Horizontal : Orientation.Vertical) : (_scrollable ? Orientation.Vertical : Orientation.Horizontal);

            ItemsHSB.RenderTransform = ItemsVSB.RenderTransform = null;
            (_orientation == Orientation.Vertical ? ItemsVSB : ItemsHSB).RenderTransform = new RotateTransform() { Angle = _reverse ? 180 : 0 };
            Refresh();
        }

        public DataTemplate ItemTemplate { get => _itemTemplate; set => SetValue(ItemTemplateProperty, value); }

        public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(ItemsViewer),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, (o, e) => ((ItemsViewer)o).ItemTemplateChange(e.NewValue as DataTemplate)));

        private void ItemTemplateChange(DataTemplate value)
        {
            _itemTemplate = value;
            ClearChild();
        }


        public object ItemsSource
        {
            get => ItemsCollection?.Source; 
            set => SetValue(ItemsSourceProperty, value);
        }

        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(ItemsViewer),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, (o, e) => ((ItemsViewer)o).ItemsSourceChange(e.NewValue)));

        private void ItemsSourceChange(object value)
        {
            if (ItemsCollection != null)
            {
                ItemsCollection.CollectionChanged -= ItemCollection_CollectionChanged;
                ClearChild();
                ItemsCollection.Dispose();
            }
            if (value != null)
            {
                ItemsCollection = new ViewCollection(value);
                ItemsCollection.CollectionChanged += ItemCollection_CollectionChanged;
            }
            else
            {
                ItemsCollection = null;
            }

            ItemsSourceChanged?.Invoke(this, null);
            Refresh();
        }

        internal void ScrollIntoView(ViewItem item)
        {
            if (item == null)
            {
                return;
            }

            ScrollIntoView(item.Index);
        }

        public void ScrollIntoView(int index)
        {
            if (ItemsCollection == null)
            {
                return;
            }

            index = ItemsCollection.CheckIndex(index);
            int endIndex = TopItemIndex + ViewCount - 1;
            if (index <= TopItemIndex)
            {
                TopItemIndex = index;
                RefreshInvoke(1);
            }
            else if (index >= endIndex)
            {
                TopItemIndex = index;
                RefreshInvoke(2);
            }
        }


        public ItemsViewer()
        {
            InitControls();
            SizeChanged += BigList_SizeChanged;
            RefreshDelay.AutoReset = false;
            RefreshDelay.Elapsed += RefreshTimer_Elapsed;
        }

        private void InitControls()
        {
            SnapsToDevicePixels = true;
            ClipToBounds = true;
            Focusable = true;
            IsTabStop = true;
            //FocusVisualStyle = null;
            //BorderThickness = new Thickness(1);
            //BorderBrush = Brushes.Blue;

            //сетка элемента
            ControlGrid = new Grid();
            ControlGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            ControlGrid.RowDefinitions.Add(new RowDefinition());
            ControlGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            ControlGrid.ColumnDefinitions.Add(new ColumnDefinition());
            ControlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Content = ControlGrid;

            //панель элементов
            ItemsPanel = new StackPanel();
            ContentContainer = new StackPanel() { ClipToBounds = true };
            ContentContainer.Children.Add(ItemsPanel);

            ItemsBorder = new Border() { AllowDrop = true, Background = new SolidColorBrush(new Color { A = 0, B = 0, R = 0, G = 0 }) };
            //ItemsBorder.BorderThickness = new Thickness(1);
            //ItemsBorder.BorderBrush = Brushes.Blue;
            ItemsBorder.MouseWheel += ItemsBorder_MouseWheel;
            ItemsBorder.Child = ContentContainer;
            Grid.SetRow(ItemsBorder, 1);
            ControlGrid.Children.Add(ItemsBorder);

            //скруллы
            ItemsVSB = new ScrollBar { Orientation = Orientation.Vertical, LargeChange = 10, SmallChange = 3, RenderTransformOrigin = new Point(0.5, 0.5) };
            Grid.SetRow(ItemsVSB, 1);
            Grid.SetColumn(ItemsVSB, 1);
            ItemsVSB.Scroll += ItemsVSB_Scroll;
            ControlGrid.Children.Add(ItemsVSB);

            ItemsHSB = new ScrollBar { Orientation = Orientation.Horizontal, LargeChange = 10, SmallChange = 3, RenderTransformOrigin = new Point(0.5, 0.5) };
            Grid.SetRow(ItemsHSB, 2);
            ItemsHSB.Scroll += ItemsHSB_Scroll;
            ControlGrid.Children.Add(ItemsHSB);

            //голова
            ControlGrid.Children.Add(HeaderContainer);

            RefreshOrientation();
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            this.Focus();
            e.Handled = true;
        }

        internal void ItemsHSB_SetValue(double newValue)
        {
            ItemsHSB.Value = newValue;
            ItemsHSB_Scroll(null, null);
        }

        private void ItemsHSB_Scroll(object sender, ScrollEventArgs e)
        {
            if (Orientation == Orientation.Vertical)
            {
                RefreshHScroll();
            }
            else
            {
                Refresh();
            }
        }

        private void ItemsVSB_Scroll(object sender, ScrollEventArgs e)
        {
            if (Orientation == Orientation.Vertical)
            {
                Refresh();
            }
            else
            {
                RefreshHScroll();
            }
        }

        private void ItemsBorder_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;
            ScrollBar sb = Orientation == Orientation.Vertical ? ItemsVSB : ItemsHSB;
            double newVal = sb.Value + (_reverse ? e.Delta : 0 - e.Delta) / 120 * (ScrollViewCount * 0.3);
            if (newVal < 0)
            {
                newVal = 0;
            }

            if (newVal > sb.Maximum)
            {
                newVal = sb.Maximum;
            }

            sb.Value = newVal;
            Refresh();
        }

        private void BigList_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            Refresh();
        }

        internal virtual void Item_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Dropped" && sender is ViewItem)
            {
                ItemsCollection.RefreshInfoCollection();
            }

            Refresh();
        }

        internal virtual void ItemCollection_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            Refresh();
        }

        internal virtual void Child_MouseDown(object sender, MouseButtonEventArgs e)
        {

        }

        internal virtual void Child_MouseUp(object sender, MouseButtonEventArgs e)
        {

        }


        private void RefreshHScroll()
        {
            ScrollBar sb = Orientation == Orientation.Vertical ? ItemsHSB : ItemsVSB;
            ItemsPanel.Margin = Orientation == Orientation.Vertical ? new Thickness(0 - Math.Round(sb.Value), PanelOffset, 0, 0) : new Thickness(PanelOffset, 0 - Math.Round(sb.Value), 0, 0);
            HeaderContainer.Margin = new Thickness(ItemsPanel.Margin.Left, 0, 0, 0);

            if (ItemsPanel.Children.Count == 0)
            {
                return;
            }

            double width = Orientation == Orientation.Vertical ? ItemsPanel.ActualWidth : ItemsPanel.ActualHeight;
            double pwidth = Orientation == Orientation.Vertical ? ItemsBorder.ActualWidth : ItemsBorder.ActualHeight;
            double vwidth = Math.Abs(Orientation == Orientation.Vertical ? ItemsPanel.Margin.Left : ItemsPanel.Margin.Top) + pwidth;
            if (width > vwidth)
            {
                vwidth = width;
            }

            double unvwidth = vwidth - pwidth;
            if (unvwidth > 0 && sb.Track != null)
            {
                double ThumbH = pwidth / vwidth * sb.Track.ActualWidth;
                if (ThumbH < 0)
                {
                    ThumbH = 0;
                }

                sb.Maximum = unvwidth;
                sb.ViewportSize = ThumbH * (sb.Maximum - sb.Minimum) / (sb.Track.ActualWidth - ThumbH);
            }
            else
            {
                sb.ViewportSize = width;
                sb.Maximum = 0;
            }

            (Orientation == Orientation.Vertical ? HorizontalScroll : VerticalScroll)?.Invoke(this, new ScrollEventArgs(ScrollEventType.ThumbTrack, sb.Value));
        }

        internal void Refresh()
        {
            try
            {
                RefreshDelay.Enabled = false;
                RefreshDelay.Enabled = true;
            }
            catch
            {

            }
        }

        private void RefreshTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            RefreshInvoke(0);
        }

        private void RefreshInvoke(int typeLoad)
        {
            try
            {
                Dispatcher.InvokeAsync(() => RefreshMethod(typeLoad));
            }
            catch
            {

            }
        }

        private void RefreshMethod(int typeLoad)
        {
            //System.Diagnostics.Debug.WriteLine("RefreshMethod");
            //typeLoad == 0 по значению скрулла
            //typeLoad == 1 от верхнего элемента
            //typeLoad == 2 от нижнего элемента
            ScrollBar sb = Orientation == Orientation.Vertical ? ItemsVSB : ItemsHSB;
            lock (RefreshLock)
            {
                if (ItemsCollection == null)
                {
                    ItemsPanel.Children.Clear(); 
                    return;
                }
                if (typeLoad == 0)
                {
                    double rv = sb.Value - ItemsCollection.CheckIndex(TopItemIndex);
                    if (rv > 0)
                    {
                        int irv = (int)Math.Abs(rv);
                        TopItemIndex = ItemsCollection.CheckIndex(TopItemIndex + irv);
                        ScrollOffset = rv - irv;
                    }
                    else
                    {
                        int irv = (int)Math.Ceiling(Math.Abs(rv));
                        TopItemIndex = ItemsCollection.CheckIndex(TopItemIndex - irv);
                        ScrollOffset = rv + irv;
                    }
                }
                else if (typeLoad > 0)
                {
                    ScrollOffset = 0;
                }

                //Очистка панели
                for (int i = 0; i < ItemsPanel.Children.Count; i++)
                {
                    ((FrameworkElement)ItemsPanel.Children[i]).Visibility = Visibility.Collapsed;
                }

                UpdateLayoutItemsPanel();

                //Добавление элементов
                ViewCount = 0;
                double height = 0;
                double maxHeight = Orientation == Orientation.Vertical ? ItemsBorder.ActualHeight : ItemsBorder.ActualWidth;
                int CollectionCount = ItemsCollection.Count;
                int index = TopItemIndex = ItemsCollection.CheckIndex(TopItemIndex);
                int findex = TopItemIndex - 1;
                double sizeViewTopChild = 0;
                double sizeViewLastChild = 0;
                double sizeTopChild = 0;
                while (height < maxHeight && index < CollectionCount)
                {
                    FrameworkElement child = GetChild(ViewCount, index);
                    UpdateLayoutItemsPanel();
                    double CHeight = Orientation == Orientation.Vertical ? child.ActualHeight : child.ActualWidth;
                    height += CHeight;
                    ViewCount++;
                    index++;
                    if (ViewCount == 1)
                    {
                        sizeTopChild = CHeight;
                        sizeViewTopChild = (CHeight - CHeight * ScrollOffset) / CHeight;
                        PanelOffset = 0 - CHeight * ScrollOffset;
                        height += PanelOffset;
                        if (typeLoad == 2)
                        {
                            break;
                        }
                    }
                }

                //Заполнение оставшегося пространства
                if (height < maxHeight)
                {
                    if (findex >= 0)
                    {
                        height -= PanelOffset;
                        while (findex >= 0)
                        {
                            FrameworkElement child = GetChild(-1, findex);
                            UpdateLayoutItemsPanel();
                            double CHeight = Orientation == Orientation.Vertical ? child.ActualHeight : child.ActualWidth;
                            height += CHeight;
                            TopItemIndex = findex;
                            ViewCount++;
                            findex--;
                            if (height > maxHeight)
                            {
                                ScrollOffset = (height - maxHeight) / CHeight;
                                sizeViewTopChild = 1 - ScrollOffset;
                                PanelOffset = 0 - CHeight * ScrollOffset;
                                height += PanelOffset;
                                break;
                            }
                        }
                    }
                    else if (PanelOffset < 0)
                    {
                        if (sizeTopChild == 0 || (height - PanelOffset - maxHeight) / sizeTopChild < 0)
                        {
                            ScrollOffset = 0;
                            PanelOffset = 0;
                            sizeViewTopChild = 1;
                        }
                        else
                        {
                            height -= PanelOffset;
                            ScrollOffset = (height - maxHeight) / sizeTopChild;
                            sizeViewTopChild = 1 - ScrollOffset;
                            PanelOffset = 0 - sizeTopChild * ScrollOffset;
                            height += PanelOffset;
                        }
                    }
                }

                //Обновление вертикального скрулла
                sizeViewTopChild = Double.IsNaN(sizeViewTopChild) || Double.IsInfinity(sizeViewTopChild) ? 0 : sizeViewTopChild;
                ScrollViewCount = ViewCount;
                if (PanelOffset <= 0)
                {
                    ScrollViewCount--;
                }

                if (height > maxHeight)
                {
                    ScrollViewCount--;
                }

                if (GetLastChild() is FrameworkElement lastChild && (Orientation == Orientation.Vertical ? lastChild.ActualHeight : lastChild.ActualWidth) is double LHeight)
                {
                    sizeViewLastChild = height > maxHeight ? (LHeight - height + maxHeight) / LHeight : 0;
                }

                ScrollViewCount += sizeViewLastChild + sizeViewTopChild;
                if (ScrollViewCount < 0)
                {
                    ScrollViewCount = 0;
                }

                sb.Maximum = CollectionCount - ScrollViewCount;
                sb.Value = TopItemIndex + ScrollOffset;
                if (sb.Track != null && sb.Track.ActualHeight > 0)
                {
                    double ThumbH = ScrollViewCount / (double)CollectionCount * sb.Track.ActualHeight;
                    if (Double.IsNaN(ThumbH) || Double.IsInfinity(ThumbH))
                    {
                        ThumbH = 0;
                    }

                    if (sb.Track.ActualHeight - ThumbH == 0)
                    {
                        sb.ViewportSize = CollectionCount;
                    }
                    else
                    {
                        sb.ViewportSize = ThumbH * (sb.Maximum - sb.Minimum) / (sb.Track.ActualHeight - ThumbH);
                    }
                }

                //Смещение панели
                PanelOffset = _reverse ? -(height - maxHeight) : PanelOffset;
                ItemsPanel.Margin = Orientation == Orientation.Vertical ? new Thickness(0, PanelOffset, 0, 0) : new Thickness(PanelOffset, 0, 0, 0);

                //Обновление горизонтального скрулла
                RefreshHScroll();

                ViewRefreshed?.Invoke(this, new EventArgs());
                (Orientation == Orientation.Vertical ? VerticalScroll : HorizontalScroll)?.Invoke(this, new ScrollEventArgs(ScrollEventType.ThumbTrack, sb.Value));
            }
        }

        internal virtual FrameworkElement GetChild(int indexChild, int indexSource)
        {
            //Создание элемента
            FrameworkElement itemControl = null;
            if (indexChild < 0)
            {
                if (!_reverse)
                {
                    if (ItemsPanel.Children.Count > 0 && ItemsPanel.Children[ItemsPanel.Children.Count - 1].Visibility == Visibility.Collapsed)
                    {
                        itemControl = ItemsPanel.Children[ItemsPanel.Children.Count - 1] as FrameworkElement;
                        itemControl.Visibility = Visibility.Visible;
                        ItemsPanel.Children.RemoveAt(ItemsPanel.Children.Count - 1);
                        ItemsPanel.Children.Insert(0, itemControl);
                    }
                    else 
                    {
                        itemControl = CreateChild();
                        ItemsPanel.Children.Insert(0, itemControl);
                    }
                }
                else
                {
                    if (ItemsPanel.Children.Count > 0 && ItemsPanel.Children[0].Visibility == Visibility.Collapsed)
                    {
                        itemControl = ItemsPanel.Children[0] as FrameworkElement;
                        itemControl.Visibility = Visibility.Visible;
                        ItemsPanel.Children.RemoveAt(0);
                        ItemsPanel.Children.Add(itemControl);
                    }
                    else
                    {
                        itemControl = CreateChild();
                        ItemsPanel.Children.Add(itemControl);
                    }
                }
            }
            else if (indexChild >= 0 && indexChild < ItemsPanel.Children.Count)
            {
                indexChild = _reverse ? ItemsPanel.Children.Count - 1 - indexChild : indexChild;
                itemControl = ItemsPanel.Children[indexChild] as FrameworkElement;
                itemControl.Visibility = Visibility.Visible;
            }
            else
            {
                itemControl = CreateChild();
                if (_reverse)
                {
                    ItemsPanel.Children.Insert(0, itemControl);
                }
                else
                {
                    ItemsPanel.Children.Add(itemControl);
                }
            }
            itemControl.UpdateLayout();

            //Задание контекста данных для представления контента
            if (itemControl is FrameworkElement presenther && ItemsCollection.GetItem(indexSource) is object item && presenther.DataContext != item)
            {
                if (presenther.DataContext is INotifyPropertyChanged oldChanged)
                {
                    oldChanged.PropertyChanged -= Item_PropertyChanged;
                }

                if (item is INotifyPropertyChanged newChanged)
                {
                    newChanged.PropertyChanged += Item_PropertyChanged;
                }

                presenther.DataContext = item;
            }

            return itemControl;
        }

        private FrameworkElement CreateChild()
        {
            FrameworkElement child = null;
            if (_itemTemplate != null)
            {
                child = ItemTemplate.LoadContent() as FrameworkElement;
            }

            if (child == null)
            {
                child = new DefaultItem();
            }

            child.MouseDown += Child_MouseDown;
            child.MouseUp += Child_MouseUp;
            return child;
        }

        private UIElement GetLastChild() => _reverse ? First(ItemsPanel.Children, x => x.Visibility == Visibility.Visible) : Last(ItemsPanel.Children, x => x.Visibility == Visibility.Visible);

        private UIElement Last(UIElementCollection c, Func<UIElement, bool> action)
        {
            for (int i = c.Count - 1; i >= 0; i--)
            {
                if (action(c[i]))
                {
                    return c[i];
                }
            }

            return null;
        }

        private UIElement First(UIElementCollection c, Func<UIElement, bool> action)
        {
            for (int i = 0; i < c.Count; i++)
            {
                if (action(c[i]))
                {
                    return c[i];
                }
            }

            return null;
        }

        private void ClearChild()
        {
            for (int i = 0; i < ItemsPanel.Children.Count; i++)
            {
                if (ItemsPanel.Children[i] is FrameworkElement itemControl)
                {
                    itemControl.MouseDown -= Child_MouseDown;
                    itemControl.MouseUp -= Child_MouseUp;
                    if (itemControl.DataContext is INotifyPropertyChanged viewChanged)
                    {
                        viewChanged.PropertyChanged -= Item_PropertyChanged;
                    }

                    itemControl.DataContext = null;
                    if (itemControl is FrameworkElement presenther)
                    {
                        if (presenther.DataContext is INotifyPropertyChanged presentherChanged)
                        {
                            presentherChanged.PropertyChanged -= Item_PropertyChanged;
                        }

                        presenther.DataContext = null;
                    }
                    itemControl.ContextMenu = null;
                }
            }

            ItemsPanel.Children.Clear();
            Refresh();
        }

        private void UpdateLayoutItemsPanel()
        {
            Size size = new Size(ItemsBorder.ActualWidth, ItemsBorder.ActualHeight);
            ItemsBorder.Measure(size);
            //ItemsBorder.Arrange(new Rect(size));
            ItemsBorder.UpdateLayout();
        }
    }
}