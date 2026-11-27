using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace DataTable.Header
{
    internal class FilterItem : INotifyPropertyChanged
    {
        private string _value;
        private bool _isChecked = true;
        private bool _isReg;
        public int Column;
        public byte Level;


        public string Value { get => _value; set { if (_value != value) { _value = value; NotifyPropertyChanged(); NotifyPropertyChanged(nameof(Text)); } } }

        public bool IsChecked { get => _isChecked; set { if (_isChecked != value) { _isChecked = value; NotifyPropertyChanged(); } } }

        public bool IsReg { get => _isReg; set { if (_isReg != value) { _isReg = value; NotifyPropertyChanged(); NotifyPropertyChanged(nameof(Text)); } } }

        public string Text => (_isReg ? "Reg: " : null) + _value;

        public event PropertyChangedEventHandler PropertyChanged;

        public FilterItem(string value, int column, bool isReg)
        {
            _value = value;
            Column = column;
            _isReg = isReg;
        }

        public FilterItem(byte level)
        {
            Column = -1;
            Level = level;
        }

        public bool Equals(FilterItem item)
        {
            return Column == item.Column && Value == item.Value && Level == item.Level;
        }

        public void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
