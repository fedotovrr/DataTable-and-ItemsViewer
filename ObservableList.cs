using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ItemsViewer.Collection
{
    [Serializable]
    public class ObservableList<T> : INotifyCollectionChanged, IList<T>, ICollection<T>, IList, ICollection, IReadOnlyList<T>, IReadOnlyCollection<T>, IEnumerable<T>, IEnumerable, INotifyPropertyChanged
    {
        private List<T> Source = new List<T>();

        [field: NonSerializedAttribute()]
        public event NotifyCollectionChangedEventHandler CollectionChanged;

        [field: NonSerializedAttribute()]
        public event PropertyChangedEventHandler PropertyChanged;
        

        public T this[int index]
        {
            get => Source[index];
            set
            {
                if (value is T obj)
                {
                    object old = Source[index]; Source[index] = obj; OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, obj, old));
                }
            }
        }

        object IList.this[int index]
        {
            get => Source[index];
            set
            {
                if (value is T obj)
                {
                    object old = Source[index];
                    Source[index] = obj;
                    OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, obj, old));
                }
            }
        }

        T IList<T>.this[int index]
        {
            get => Source[index];
            set
            {
                if (value is T obj)
                {
                    object old = Source[index];
                    Source[index] = obj;
                    OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, obj, old));
                }
            }
        }

        T IReadOnlyList<T>.this[int index] => Source[index];

        public bool IsReadOnly => ((IList)Source).IsReadOnly;

        public bool IsFixedSize => ((IList)Source).IsFixedSize;

        public int Count => Source.Count;

        public object SyncRoot => ((IList)Source).SyncRoot;

        public bool IsSynchronized => ((IList)Source).IsSynchronized;


        public ObservableList()
        {

        }

        public ObservableList(IEnumerable<T> collection)
        {
            Source.AddRange(collection);
        }

        protected virtual void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            CollectionChanged?.Invoke(this, e);

            if (e.Action == NotifyCollectionChangedAction.Add || 
                e.Action == NotifyCollectionChangedAction.Remove ||
                e.Action == NotifyCollectionChangedAction.Reset)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
            }
        }


        public void AddRange(IEnumerable<T> collection)
        {
            if (collection == null)
            {
                return;
            }

            List<T> c = collection.ToList();
            Source.AddRange(c);
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, c));
        }

        public void AddRange(IEnumerable collection)
        {
            List<object> c = new List<object>();
            foreach (object item in collection)
            {
                if (((IList)Source).Add(item) >= 0)
                {
                    c.Add(item);
                }
            }

            if (c.Count > 0)
            {
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, c));
            }
        }

        public void InsertRange(int index, IEnumerable<T> collection)
        {
            List<T> c = collection.ToList();
            Source.InsertRange(index, c);
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, c));
        }

        public void RemoveRange(IEnumerable<T> collection)
        {
            List<T> с = new List<T>();
            foreach (T item in collection)
            {
                if (Source.Remove(item))
                {
                    с.Add(item);
                }
            }

            if (с.Count > 0)
            {
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, (IList)с));
            }
        }

        public int Add(object value)
        {
            int r = ((IList)Source).Add(value);
            if (r > -1)
            {
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, value));
            }

            return r;
        }

        protected virtual void ClearItems()
        {
            Source.Clear();
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        public void Clear()
        {
            ClearItems();
        }


        public bool Contains(object value) => ((IList)Source).Contains(value);

        public void CopyTo(Array array, int index) => ((IList)Source).CopyTo(array, index);

        public IEnumerator GetEnumerator()
        {
            for (int i = 0; i < Count; i++)
            {
                yield return this[i];
            }
        }

        public int IndexOf(object value) => ((IList)Source).IndexOf(value);

        public void Insert(int index, object value)
        {
            ((IList)Source).Insert(index, value);
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, value));
        }

        public void Remove(object value)
        {
            ((IList)Source).Remove(value);
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, value));
        }

        public void RemoveAt(int index)
        {
            object value = Source[index];
            Source.RemoveAt(index);
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, value));
        }

        public int IndexOf(T item) => Source.IndexOf(item);

        public void Insert(int index, T item)
        {
            Source.Insert(index, item);
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item));
        }

        public void Add(T item)
        {
            Source.Add(item);
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item));
        }

        public bool Contains(T item) => Source.Contains(item);

        public void CopyTo(T[] array, int arrayIndex) => Source.CopyTo(array, arrayIndex);

        public bool Remove(T item)
        {
            bool r = Source.Remove(item);
            if (r)
            {
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, item));
            }

            return r;
        }

        IEnumerator<T> IEnumerable<T>.GetEnumerator()
        {
            for (int i = 0; i < Count; i++)
            {
                yield return this[i];
            }
        }

        public void ForEach(Action<T> action) => Source.ForEach(action);
    }
}
