using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataTable
{
    public class HeaderInfo
    {
        public string Header;
        public double Width;

        public HeaderInfo(string header, double width)
        {
            Header = header;
            Width = width;
        }
    }

    public class HeaderKeyCollection : List<HeaderInfo>, IEnumerable<HeaderInfo>, ICollection<HeaderInfo>
    {
        public void Add(string header, double value) => Add(new HeaderInfo(header, value));

        public void Add(string header, int value) => Add(new HeaderInfo(header, value));

        public void Add(double value, string header) => Add(new HeaderInfo(header, value));

        public void Add(int value, string header) => Add(new HeaderInfo(header, value));
    }
}
