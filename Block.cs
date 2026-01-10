using System;
using System.Collections.Generic;
using System.Text;

namespace SingaPortReshuffler
{
    internal class Block
    {
        public int NumberOfTiers { get; set; } = 6;
        public int NumberOfBays { get; set; }
        public int NumberOfRows { get; set; }
        public int NumberOfGroundSlots_Total { get { return NumberOfBays * NumberOfRows; } }
        /// <summary>
        /// Number of ground slots available in the block
        /// </summary>
        public int NumberOfGroundSlots_Available
        {
            get
            {
                return NumberOfGroundSlots_Total - Stacks.Sum(s => s.First().TEUs);
            }
        }
        /// <summary>
        /// Number of additional 1TEU containers can be stored in the block
        /// </summary>
        public int NumberOf1TEUSpace_Available
        {
            get
            {
                return NumberOfGroundSlots_Available * NumberOfTiers +
                    Stacks.Where(s => s.First().TEUs == 1).Sum(s => Math.Max(0, NumberOfTiers - s.Count()));
            }
        }
        /// <summary>
        /// Number of additional 2TEU containers can be stored in the block
        /// </summary>
        public int NumberOf2TEUSpace_Available
        {
            get
            {
                return NumberOfGroundSlots_Available / 2 * NumberOfTiers +
                    Stacks.Where(s => s.First().TEUs == 2).Sum(s => Math.Max(0, NumberOfTiers - s.Count()));
            }
        }
        public List<List<Container>> Stacks { get; set; } = [];
        public int InventoryInTEUs
        {
            get
            {
                Func<Container, int> getTEUs = c => c.TEUs;
                return Stacks.Sum(s => s.Sum(getTEUs));
            }
        }
    }
}
