using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using DataTable;
using System.Threading;

namespace ItemsViewer.Collection
{
    internal partial class ViewCollection : INotifyCollectionChanged
    {
        private List<ViewItem> InfoCollection;
        internal CollectionContainer SourceContainer;
        private bool IsSelectable;
        private SemaphoreSlim LockChange = new SemaphoreSlim(1, 1);

        public event NotifyCollectionChangedEventHandler CollectionChanged;

        public object Source => SourceContainer?.Source;

        public int Count => InfoCollection == null ? SourceContainer.Count : InfoCollection.Count;

        public Type SourceItemType => TypeManager.GetElementType(Source.GetType());

        public Type GetLevelType(int level) => TypeManager.GetElementType(SourceItemType, level);

        public bool SourceItemsIsViewItem => SourceItemType is Type t && (t.BaseType == typeof(ViewItem) || t.IsSubclassOf(typeof(ViewItem)));

        public bool SourceItemsIsIChildCollection => SourceItemType?.GetInterface(typeof(IChildCollection).FullName) != null;

        public SortProperties Sort { get; private set; }

        public FilterManager Filter { get; private set; }

        public ViewCollection(object collection)
        {
            LockChange.Wait();
            SourceContainer = new CollectionContainer(collection);
            CleanStates();
            Sort = new SortProperties(this);
            Filter = new FilterManager(this);
            AddEventBySource();
            LockChange.Release();
            RefreshInfoCollection();
        }

        private void CleanStates()
        {
            int count = SourceContainer.Count;
            for (int i = 0; i < count; i++)
            {
                Cleaner(SourceContainer[i]);
            }

            void Cleaner(object item)
            {
                if (item is ViewItem viewItem)
                {
                    viewItem.Focused = false;
                    viewItem.Selected = false;
                }

                if (item is IChildCollection collection)
                {
                    for (int i = 0; i < collection.Count; i++)
                    {
                        Cleaner(collection[i]);
                    }
                }
            }
        }


        private void AddEventBySource()
        {
            if (Source is INotifyCollectionChanged sCollectionChanged)
            {
                sCollectionChanged.CollectionChanged += CollectionChanged_CollectionChanged;
            }
        }

        private void RemoveEventBySource()
        {
            if (Source is INotifyCollectionChanged sCollectionChanged)
            {
                sCollectionChanged.CollectionChanged -= CollectionChanged_CollectionChanged;
            }
        }

        private void RemoveEventByItems()
        {
            if (InfoCollection != null)
            {
                for (int i = 0; i < InfoCollection.Count; i++)
                {
                    if (InfoCollection[i] is INotifyCollectionChanged collectionChanged)
                    {
                        collectionChanged.CollectionChanged -= CollectionChanged_CollectionChanged;
                    }
                }
            }
        }

        public int CheckIndex(int index)
        {
            LockChange.Wait();
            int count = this.Count;
            int r = index < 0 ? 0 : index < count ? index : count - 1;
            LockChange.Release();
            return r;
        }

        public object GetItem(int index)
        {
            LockChange.Wait();
            object r = InfoCollection == null ? SourceContainer[index] : InfoCollection[index]?.Source;
            LockChange.Release();
            return r;
        }

        public ViewItem GetViewItem(int index)
        {
            LockChange.Wait();
            ViewItem r = InfoCollection == null ?
                    (index >= 0 && index < SourceContainer.Count ? SourceContainer[index] as ViewItem : null) :
                    (index >= 0 && index < InfoCollection.Count ? InfoCollection[index] : null);
            LockChange.Release();
            return r;
        }

        public ViewItem GetViewItemOrDefault(int index)
        {
            return GetViewItem(index);
        }

        public List<UndoRedoManager.RemoveCommand> Remove(List<object> items, bool isUndoRedo)
        {
            if (items == null || items.Count == 0)
            {
                return null;
            }

            List<UndoRedoManager.RemoveCommand> commands = null;
            LockChange.Wait();
            RemoveEventByItems();
            RemoveEventBySource();
            commands = SourceContainer.Remove(items, isUndoRedo);
            AddEventBySource();
            LockChange.Release();
            CollectionChanged_CollectionChanged(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, items));
            return commands;
        }

        public void Insert(int index, List<object> items)
        {
            if (items == null || items.Count == 0)
            {
                return;
            }

            LockChange.Wait();
            RemoveEventByItems();
            RemoveEventBySource();
            SourceContainer.Insert(index, items);
            AddEventBySource();
            LockChange.Release();
            CollectionChanged_CollectionChanged(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, items));
        }

        public void CollectionChanged_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            RefreshInfoCollection();
            CollectionChanged?.Invoke(sender, e);
        }

        public void RefreshInfoCollection()
        {
            LockChange.Wait();
            {
                RemoveEventByItems();
                InfoCollection = null;
                int count = SourceContainer.Count;
                if (SourceItemsIsIChildCollection || Sort.SortType != SortProperties.SortTypes.None || Filter.Any)
                {
                    ClearInfoCollection();
                    InfoCollection = new List<ViewItem>(count);
                    //сборка коллекции первого уровня
                    if (Sort.SortType == SortProperties.SortTypes.None && !Filter.Any)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            CreateInfoCollection(SourceContainer[i], 1, null, true);
                        }
                    }
                    else
                    {
                        Tuple<object, CellInfo[]>[] items = new Tuple<object, CellInfo[]>[count];
                        for (int i = 0; i < count; i++)
                        {
                            if (SourceContainer[i] is object obj && obj is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
                            {
                                items[i] = new Tuple<object, CellInfo[]>(obj, cells);
                            }
                        }
                        //фильтрация коллекции первого уровня
                        //if (Filter.Any)
                        //    items = items.Where(x => Filter.IsVisibleRow(x.Item2, 1)).ToArray();
                        //сортировка коллекции первого уровня
                        if (Sort.SortType != SortProperties.SortTypes.None && Sort.Column >= 0)
                        {
                            Array.Sort(items, 0, items.Length, Sort.GetComparer());
                        }

                        for (int i = 0; i < items.Length; i++)
                        {
                            CreateInfoCollection(items[i]?.Item1, 1, null, true);
                        }
                    }
                }
                if (IsSelectable)
                {
                    CreateSelectable();
                }

                GC.Collect();
            }
            LockChange.Release();
        }

        public void CreateSelectable()
        {
            IsSelectable = true;
            if (InfoCollection != null || Source == null)
            {
                return;
            }
            else if (SourceItemsIsViewItem)
            {
                int count = SourceContainer.Count;
                for (int i = 0; i < count; i++)
                {
                    ((ViewItem)SourceContainer[i]).Index = i;
                    ((ViewItem)SourceContainer[i]).Focused = false;
                    ((ViewItem)SourceContainer[i]).Selected = false;
                }
            }
            else
            {
                int count = SourceContainer.Count;
                ClearInfoCollection();
                InfoCollection = new List<ViewItem>(count);
                for (int i = 0; i < count; i++)
                {
                    InfoCollection.Add(new ViewItem { Index = i, Source = SourceContainer[i] });
                }
            }
        }

        private void CreateInfoCollection(object item, byte level, IChildCollection parent, bool isAdd)
        {
            if (item == null)
            {
                return;
            }

            if (isAdd)
            {
                if (!Filter.Any || (item is ITableRow row && row.GetRowInfo() is CellInfo[] cells && Filter.IsVisibleRow(cells, level)))
                {
                    ViewItem viewItem = item is ViewItem ? item as ViewItem : new ViewItem() { Source = item };
                    viewItem.Index = InfoCollection.Count;
                    InfoCollection.Add(viewItem);
                }
            }
            if (item is IChildCollection collection)
            {
                collection.Parent = parent;
                collection.DropLevel = level;
                //if (collection.Dropped)
                {
                    level++;
                    if (!Filter.Any && isAdd && collection is INotifyCollectionChanged collectionChanged)
                    {
                        collectionChanged.CollectionChanged += CollectionChanged_CollectionChanged;
                    }
                    //сборка коллекций последующих уровней
                    if (Sort.SortType == SortProperties.SortTypes.None && !Filter.Any)
                    {
                        for (int i = 0; i < collection.Count; i++)
                        {
                            CreateInfoCollection(collection[i], level, collection, isAdd && collection.Dropped);
                        }
                    }
                    else
                    {
                        Tuple<object, CellInfo[]>[] items = new Tuple<object, CellInfo[]>[collection.Count];
                        for (int i = 0; i < collection.Count; i++)
                        {
                            if (collection[i] is object obj && obj is ITableRow row && row.GetRowInfo() is CellInfo[] cells)
                            {
                                items[i] = new Tuple<object, CellInfo[]>(obj, cells);
                            }
                        }
                        //фильтрация коллекций последующих уровней
                        //if (Filter.Any)
                        //    items = items.Where(x => Filter.IsVisibleRow(x.Item2, level)).ToArray();
                        //сортировка коллекций последующих уровней
                        if (Sort.SortType != SortProperties.SortTypes.None && Sort.Column >= 0)
                        {
                            Array.Sort(items, 0, items.Length, Sort.GetComparer());
                        }

                        for (int i = 0; i < items.Length; i++)
                        {
                            CreateInfoCollection(items[i]?.Item1, level, collection, isAdd && collection.Dropped);
                        }
                    }
                }
            }
            return;
        }

        public void Dispose()
        {
            RemoveEventByItems();
            RemoveEventBySource();
            ClearInfoCollection();
            SourceContainer?.Dispose();
            Sort?.Dispose();
            SourceContainer = null;
            GC.Collect();
        }

        private void ClearInfoCollection()
        {
            if (InfoCollection != null && InfoCollection.Any())
            {
                foreach (ViewItem item in InfoCollection)
                {
                    item.Source = null;
                }

                InfoCollection.Clear();
            }
        }
    }
}
