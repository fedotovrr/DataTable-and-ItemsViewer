using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace ItemsViewer
{
    internal static class TypeManager
    {
        public static Type GetElementType(Type seqType) => FindIEnumerable(seqType)?.GetGenericArguments()[0]; 

        public static Type GetElementType(Type type0, int level)
        {
            level = level < 1 ? 1 : level;
            Type t = type0;
            for (int i = 1; t != null & i < level; i++)
            {
                t = FindBaseType(t, typeof(ViewItemCollection<>)) is Type tc && tc.GenericTypeArguments != null && tc.GenericTypeArguments.Length > 0 ? tc.GenericTypeArguments[0] : null;
            }

            return t;
        }

        private static Type FindBaseType(Type value, Type target) => value?.BaseType == null ? null : value.BaseType.Name == target.Name ? value.BaseType : FindBaseType(value.BaseType, target);

        private static Type FindIEnumerable(Type seqType)
        {
            if (seqType == null || seqType == typeof(string))
            {
                return null;
            }

            if (seqType.IsArray)
            {
                return typeof(IEnumerable<>).MakeGenericType(seqType.GetElementType());
            }

            if (seqType.IsGenericType)
            {
                foreach (Type arg in seqType.GetGenericArguments())
                {
                    Type ienum = typeof(IEnumerable<>).MakeGenericType(arg);
                    if (ienum.IsAssignableFrom(seqType))
                    {
                        return ienum;
                    }
                }
            }

            Type[] ifaces = seqType.GetInterfaces();
            if (ifaces != null && ifaces.Length > 0)
            {
                foreach (Type iface in ifaces)
                {
                    Type ienum = FindIEnumerable(iface);
                    if (ienum != null)
                    {
                        return ienum;
                    }
                }
            }

            if (seqType.BaseType != null && seqType.BaseType != typeof(object))
            {
                return FindIEnumerable(seqType.BaseType);
            }

            return null;
        }

        public static T GetChildOfType<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj == null)
            {
                return null;
            }

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(depObj); i++)
            {
                var child = VisualTreeHelper.GetChild(depObj, i);
                var result = (child as T) ?? GetChildOfType<T>(child);
                if (result != null)
                {
                    return result;
                }
            }
            return null;
        }
    }
}
