using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ItemsViewer;

namespace DataTable
{
    //Редакторивание
    public partial class Table : ItemsViewerSelectable, INotifyPropertyChanged, INotifyCollectionChanged
    {
        private EditBox EditBox;
        private int EditColumn;

        public event SelectionChangedEventHandler EditBoxSelectionChanged;

        public ITableRow EditItem { get; private set; }

        internal bool IsEditing => EditBox != null;


        private void EditorOnKeyDown(KeyEventArgs e)
        {
            if (e.Handled)
            {
                return;
            }

            bool handled = true;
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            switch (key)
            {
                case Key.F2:
                    Edit();
                    break;
                case Key.Escape:
                    EndEdit(false);
                    break;
                case Key.Enter:
                    if (EditBox == null)
                    {
                        Edit();
                    }
                    else
                    {
                        EndEdit(true);
                    }

                    break;
                case Key.Back:
                    Edit();
                    if (EditBox != null && EditBox.eTextBox != null)
                    {
                        EditBox.eTextBox.Text = "";
                    }

                    break;
                default:
                    handled = false;
                    break;
            }
            if ((Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
            {
                switch (key)
                {
                    case Key.Up:
                        EndEdit(true, 1);
                        break;
                    case Key.Down:
                        EndEdit(true, 2);
                        break;
                    case Key.Left:
                        EndEdit(true, 3);
                        break;
                    case Key.Right:
                        EndEdit(true, 4);
                        break;
                    default:
                        handled = false;
                        break;
                }
            }
            if (handled)
            {
                e.Handled = true;
            }
        }

        private void Table_TextInput(object sender, TextCompositionEventArgs e)
        {
            if (EditBox != null || Keyboard.Modifiers != ModifierKeys.None)
            {
                return;
            }

            Edit();
            if (EditBox != null && EditBox.eTextBox != null && !EditBox.eTextBox.IsReadOnly)
            {
                EditBox.eTextBox.Text += e.Text;
                EditBox.eTextBox.CaretIndex = EditBox.eTextBox.Text.Length;
            }
        }

        private void Table_FocusItemChanged(object sender, ViewItem e)
        {
            EndEdit(true);
        }

        private void Table_ViewRefreshed(object sender, EventArgs e)
        {
            RefreshEdit();
        }

        private void RefreshEdit()
        {
            if (EditBox == null)
            {
                return;
            }

            if (EditBox.Parent != null)
            {
                ((Grid)EditBox.Parent).Children.Remove(EditBox);
            }

            for (int i = 0; i < ItemsPanel.Children.Count; i++)
            {
                if (ItemsPanel.Children[i] is IRowControl ti && ti is FrameworkElement fe && fe.Visibility == Visibility.Visible && fe.DataContext == FocusItem)
                {
                    ti.Cells.GetCell(EditColumn)?.Children.Add(EditBox);
                    EditBox.eTextBox.Focus();
                    return;
                }
            }
        }

        internal void Edit()
        {
            if (EditBox != null)
            {
                EndEdit(true);
            }

            if (FocusItem == null)
            {
                return;
            }

            ScrollIntoView(FocusItem.Index);
            EditItem = FocusItem.Source as ITableRow;
            if (EditItem != null && EditItem.GetRowInfo() is CellInfo[] cells && CellInfo.GetFocusColumn(cells, FocusColumn) is int editColumn && editColumn >= 0 && editColumn < cells.Length)
            {
                EditColumn = editColumn;
                EditBox = new EditBox(cells[EditColumn], EditItem.GetEditValues(EditColumn));
                EditBox.SelectionChanged += EditBox_SelectionChanged;
                RefreshEdit();
            }
            else
            {
                EditItem = null;
            }
        }

        internal void EndEdit(bool confirm, int func = 0)
        {
            // 0 none 
            // 1 numbering up
            // 2 numbering down
            // 3 add left
            // 4 add right
            if (EditBox == null)
            {
                return;
            }

            if (EditBox.Parent != null)
            {
                ((Grid)EditBox.Parent).Children.Remove(EditBox);
            }

            string newText = EditBox.NewText;
            string oldText = EditBox.OldText;
            EditBox.SelectionChanged -= EditBox_SelectionChanged;
            if (confirm && EditItem != null)
            {
                List<UndoRedoManager.ReadCommand> comands = new List<UndoRedoManager.ReadCommand>();
                if (EditItem.GetRowInfo() is CellInfo[] cells && EditColumn >= 0 && EditColumn < cells.Length && cells[EditColumn].MultiEdit)
                {
                    switch (func)
                    {
                        case 0:
                            for (int i = 0; i < ItemsCollection.Count; i++)
                            {
                                ItemValueSetter(i, comands, (x) => newText);
                            }

                            break;
                        case 1:
                            {
                                GetNumValue(newText, out int num, out string numtext);
                                if (FocusItem?.Index is int fi && fi >= 0 && fi < ItemsCollection.Count)
                                {
                                    for (int i = fi - 1; i >= 0; i--)
                                    {
                                        ItemValueSetter(i, comands, (x) => numtext + (num = num - 1).ToString());
                                    }
                                }
                            }
                            break;
                        case 2:
                            {
                                GetNumValue(newText, out int num, out string numtext);
                                if (FocusItem?.Index is int fi && fi >= 0 && fi < ItemsCollection.Count)
                                {
                                    for (int i = fi + 1; i < ItemsCollection.Count; i++)
                                    {
                                        ItemValueSetter(i, comands, (x) => numtext + (num = num + 1).ToString());
                                    }
                                }
                            }
                            break;
                        case 3:
                            for (int i = 0; i < ItemsCollection.Count; i++)
                            {
                                ItemValueSetter(i, comands, (x) => newText + x);
                            }

                            break;
                        case 4:
                            for (int i = 0; i < ItemsCollection.Count; i++)
                            {
                                ItemValueSetter(i, comands, (x) => x + newText);
                            }

                            break;
                    }
                }
                newText = func == 3 ? newText + oldText : func == 4 ? oldText + newText : newText;
                EditItem.SetValue(EditColumn, newText);
                comands.Add(new UndoRedoManager.ReadCommand(EditItem, oldText, newText, EditColumn));
                if (IsUndoRedo)
                {
                    UndoRedoManager.RegistredNewCommand(comands);
                }
            }
            EditBox = null;
            this.Focus();
        }

        private void EditBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            EditBoxSelectionChanged?.Invoke(sender, e);
        }

        private void ItemValueSetter(int index, List<UndoRedoManager.ReadCommand> comands, Func<string, string> valueSetter)
        {
            if (ItemsCollection.GetViewItem(index) is ViewItem viewItem && viewItem.Selected && ItemsCollection.GetItem(index) is ITableRow item && item != EditItem)
            {
                string oldValue = item.GetRowInfo() is CellInfo[] ci && ci.Length > 0 && EditColumn < ci.Length ? ci[EditColumn].Value : null;
                string newText = valueSetter(oldValue);
                item.SetValue(EditColumn, newText);
                comands.Add(new UndoRedoManager.ReadCommand(item, oldValue, newText, EditColumn));
            }
        }

        private bool GetNumValue(string input, out int num, out string value)
        {
            num = 0;
            value = input;
            if (!string.IsNullOrEmpty(input))
            {
                for (int i = input.Length - 1; i >= 0; i--)
                {
                    if (!char.IsDigit(input[i]) || i == 0)
                    {
                        if (!char.IsDigit(input[i]))
                        {
                            i++;
                        }

                        value = input.Substring(0, i);
                        int.TryParse(input.Substring(i), out num);
                        return true;
                    }
                }
            }

            return false;
        }
    }
}