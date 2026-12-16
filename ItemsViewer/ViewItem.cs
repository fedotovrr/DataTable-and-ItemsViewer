using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;

namespace ItemsViewer
{
    /// <summary>
    /// Не наследуйте этот класс, если хотите использовать дубликаты объектов в коллекции ItemsSource
    /// </summary>
    [Serializable]
    public class ViewItem : INotifyPropertyChanged
    {
        [field: NonSerializedAttribute()]
        public event PropertyChangedEventHandler PropertyChanged;

        [NonSerialized]
        [XmlIgnore]
        private int index = -1;

        [NonSerialized]
        [XmlIgnore]
        private bool focused;

        [NonSerialized]
        [XmlIgnore]
        private bool selected;

        [NonSerialized]
        [XmlIgnore]
        private object source;

        [XmlIgnore]
        public int Index
        {
            get => index;
            internal set => index = value;
        }

        [XmlIgnore]
        public bool Focused
        {
            get => focused;
            internal set
            {
                if (focused != value)
                {
                    focused = value; NotifyPropertyChanged();
                }
            }
        }

        [XmlIgnore]
        public bool Selected
        {
            get => selected;
            internal set
            {
                if (selected != value)
                {
                    selected = value; NotifyPropertyChanged();
                }
            }
        }

        [XmlIgnore]
        public object Source
        {
            get => source == null ? this : source;
            internal set => source = value;
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void NotifyPropertyChanged(params string[] properties)
        {
            for (int i = 0; i < properties.Length; i++)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(properties[i]));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected virtual void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool ValueFloatingSetter(ref double obj, double value, [CallerMemberName] string property = "", double tolerance = double.Epsilon)
        {
            if (Math.Abs(obj - value) > tolerance)
            {
                obj = value;
                NotifyPropertyChanged(property);
                return true;
            }
            return false;
        }

        protected bool ValueFloatingSetter(ref float obj, float value, [CallerMemberName] string property = "", float tolerance = float.Epsilon)
        {
            if (Math.Abs(obj - value) > tolerance)
            {
                obj = value;
                NotifyPropertyChanged(property);
                return true;
            }
            return false;
        }

        protected bool ValueSetter<T>(ref T obj, T value, [CallerMemberName] string property = "")
        {
            if (!EqualityComparer<T>.Default.Equals(obj, value))
            {
                obj = value;
                NotifyPropertyChanged(property);
                return true;
            }
            return false;
        }

        protected bool ValueSetter<T>(ref T obj, T value, [CallerMemberName] string property = "", params string[] dependencies)
        {
            if (!EqualityComparer<T>.Default.Equals(obj, value))
            {
                obj = value;
                NotifyPropertyChanged(property);
                if (dependencies != null)
                {
                    for (int i = 0; i < dependencies.Length; i++)
                    {
                        NotifyPropertyChanged(dependencies[i]);
                    }
                }

                return true;
            }
            return false;
        }
    }
}
