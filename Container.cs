using System;
using System.Collections.Generic;
using System.Text;

namespace SingaPortReshuffler
{
    internal class Container
    {
        public int Index { get; set; }
        public required Group Group { get; set; }
        public bool Transshipment { get; set; }
        public int TEUs { get { return Group.TEUs; } }
        public DateTime Timestamp_Stack { get; set; }
        public Block? BlockAllocated { get; set; }
        public List<Container>? StackAllocated { get; set; }
        public override string ToString()
        {
            return $"Container#{Index}|G#{Group.Index}";
        }
    }
}
