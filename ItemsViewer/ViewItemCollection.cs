using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Xml.Serialization;
using System.Linq;

namespace ItemsViewer
{
    /// <summary>
    /// Не наследуйте этот класс, если хотите использовать дубликаты объектов в коллекции ItemsSource
    /// </summary>
    [Serializable]
    public class ViewItemCollection<T> : ViewItem, IChildCollection, INotifyCollectionChanged
    {
        //Drop

        [NonSerialized]
        [XmlIgnore]
        private byte dropLevel;

        [NonSerialized]
        [XmlIgnore]
        private bool dropped;

        [XmlIgnore]
        public byte DropLevel
        {
            get => dropLevel;
            set => dropLevel = value;
        }

        [XmlIgnore]
        public bool Dropped
        {
            get => dropped;
            set => ValueSetter(ref dropped, value);
        }

        [XmlIgnore]
        public bool DropMarkVisible => Children.Count > 0;


        //Children

        [XmlIgnore]
        public IChildCollection Parent { get; set; }

        [XmlIgnore]
        private ObservableCollection<T> children;

        [XmlIgnore]
        public virtual ObservableCollection<T> Children
        {
            get => children ?? (children = new ObservableCollection<T>());
            set => children = value;
        }

        [XmlArray(nameof(Children))]
        [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DebuggerBrowsable(DebuggerBrowsableState.Never)]
        public virtual T[] SerializableChildren
        {
            get => Children.Count == 0 ? null : Children?.ToArray();
            set
            {
                Children.Clear();
                if (value != null)
                {
                    for (int i = 0; i < value.Length; i++)
                    {
                        Children.Add(value[i]);
                    }
                }
            }
        }

        [NonSerialized]
        [XmlIgnore]
        private EventHandlerList EventHandlerList;

        [NonSerialized]
        [XmlIgnore]
        private static readonly object CollectionChangedEventKey = new object();

        public event NotifyCollectionChangedEventHandler CollectionChanged
        {
            add
            {
                if (EventHandlerList == null)
                {
                    EventHandlerList = new EventHandlerList();
                    Children.CollectionChanged += Children_CollectionChanged;
                }
                EventHandlerList.AddHandler(CollectionChangedEventKey, value);
            }
            remove
            {
                EventHandlerList?.RemoveHandler(CollectionChangedEventKey, value);
            }
        }

        [XmlIgnore]
        public int Count => Children.Count;

        [XmlIgnore]
        public object this[int index] => Children[index];

        protected virtual void Children_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            ((NotifyCollectionChangedEventHandler)EventHandlerList?[CollectionChangedEventKey])?.Invoke(this, e);
        }

        public virtual void Add(object item)
        {
            if (item is T it)
            {
                bool oldmarck = DropMarkVisible;
                Children.Add(it);
                if (DropMarkVisible != oldmarck)
                {
                    NotifyPropertyChanged(nameof(DropMarkVisible));
                }
            }
        }

        public virtual void Insert(int index, object item)
        {
            if (item is T it)
            {
                bool oldmarck = DropMarkVisible;
                Children.Insert(index, it);
                if (DropMarkVisible != oldmarck)
                {
                    NotifyPropertyChanged(nameof(DropMarkVisible));
                }
            }
        }

        public virtual void InsertRange(int index, IEnumerable<object> collection)
        {
            if (collection == null)
            {
                return;
            }

            Children.CollectionChanged -= Children_CollectionChanged;
            bool oldmarck = DropMarkVisible;
            foreach (object item in collection)
            {
                if (item is T it)
                {
                    Children.Insert(index, it);
                    index++;
                }
            }

            Children.CollectionChanged += Children_CollectionChanged;
            if (DropMarkVisible != oldmarck)
            {
                NotifyPropertyChanged(nameof(DropMarkVisible));
            }

            Children_CollectionChanged(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, collection));
        }

        public virtual bool Remove(object item)
        {
            bool oldmarck = DropMarkVisible;
            bool ret = item is T it && Children.Remove(it);
            if (DropMarkVisible != oldmarck)
            {
                NotifyPropertyChanged(nameof(DropMarkVisible));
            }

            return ret;
        }

        public virtual void Clear()
        {
            if (Children.Count > 0)
            {
                Children.Clear();
                NotifyPropertyChanged(nameof(DropMarkVisible));
            }
        }
    }
}
