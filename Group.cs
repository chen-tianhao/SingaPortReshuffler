using System;
using System.Collections.Generic;
using System.Text;

namespace SingaPortReshuffler
{
    internal class Group
    {
        public int Index { get; set; }
        public int TEUs { get; set; }
        public int Size { get; set; }
        public List<Container> Containers { get; set; } = [];
        public DateTime Timestamp_Unstack { get; set; }
        public override string ToString()
        {
            return $"Group#{Index}";
        }
    }
}
