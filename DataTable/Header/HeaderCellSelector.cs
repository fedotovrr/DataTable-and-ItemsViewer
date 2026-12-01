using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Linq;

namespace DataTable.Header
{
    public class HeaderCellSelector
    {
        private Table Parent;
        private List<HeaderCell> cells = new List<HeaderCell>();

        public HeaderCell this[int index]
        {
            get
            {
                if (index >= cells.Count)
                {
                    for (int i = cells.Count; i <= index; i++)
                    {
                        cells.Add(new HeaderCell(Parent, i));
                    }
                }

                return index < 0 ? null : cells[index];
            }
        }

        public int Count => cells.Count;

        internal HeaderCellSelector(Table parent)
        {
            Parent = parent;
            StackPanel container = (StackPanel)Parent.HeaderContainer.Children[0];
            container.Children.Clear();
            Border b0 = new Border { Width = 1, BorderThickness = new Thickness(1) };
            b0.SetBinding(Border.BorderBrushProperty, new Binding(nameof(Table.BordersBrush)) { Source = Parent });
            container.Children.Add(b0);
            container.Height = 26;
        }

        internal void SetHeader(params HeaderInfo[] args) => args?.Aggregate(0, (i, x) => { this[i].Text = x.Header; this[i].Width = x.Width; return i + 1; });

        internal void SetHeader(Dictionary<string, double> args) => args?.Aggregate(0, (i, x) => { this[i].Text = x.Key; this[i].Width = x.Value; return i + 1; });

        internal void SetText(params string[] args) => args?.Aggregate(0, (i, x) => { this[i].Text = x; return i + 1; });

        internal void SetWidth(params double[] args) => args?.Aggregate(0, (i, x) => { this[i].Width = x; return i + 1; });

        internal void SetWidth(params int[] args) => args?.Aggregate(0, (i, x) => { this[i].Width = x; return i + 1; });

        public double[] GetDoubleWidth() => cells == null ? new double[0] : cells.Select(x => x.Width).ToArray();

        public int[] GetIntegerWidth() => cells == null ? new int[0] : cells.Select(x => (int)x.Width).ToArray();

        public string[] GetHeaderText() => cells == null ? new string[0] : cells.Select(x => x.Text).ToArray();
    }
}
