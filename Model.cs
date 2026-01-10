using O2DESNet;
using O2DESNet.Distributions;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.Contracts;
using System.Reflection.Metadata;
using System.Text;

namespace SingaPortReshuffler
{
    internal class Model : O2DESNet.Sandbox
    {
        #region Configuration Parameters
        /// <summary>
        /// Annual quay-side ThroughPut in mTEUs
        /// </summary>
        public double TargetAnnualThroughput { get; set; } = 21;
        /// <summary>
        /// Ratio of number of 40 feet containers to 20 feet containers
        /// </summary>
        public double Ratio40to20 { get; private set; } = 1.38;
        /// <summary>
        /// Proportion of quay-side throughput that goes into or from gate exchange
        /// </summary>
        public double GateProportion { get; set; } = .29; //.15
        public TimeSpan AverageDwellingTime_Transshipment { get; set; } = TimeSpan.FromDays(8.44);
        public TimeSpan AverageDwellingTime_Gate { get; set; } = TimeSpan.FromDays(4.22);
        /// <summary>
        /// Average PSWC Group Size
        /// </summary>
        public double AveragePswcGroupSize { get; set; } = 6.5;//13.0;
        public List<Block> Blocks { get; private set; } = [];
        public int NumberGroundSlots { get { return Blocks.Sum(b => b.NumberOfGroundSlots_Total); } }
        public bool StackingAndUnstacking { get; set; } = true;
        #endregion

        #region State Variables
        public int NumberOfContainerArrivals { get; private set; } = 0;
        public int NumberOfGroupArrivals { get; private set; } = 0;
        public int NumberOfReshuffles { get;private set;  } = 0;
        public int ThroughputInTEUs_Gate { get; private set; } = 0;
        public int ThroughputInTEUs_Transshipment { get; private set; } = 0;
        public int ThroughputInTEUs_Total { get; private set; } = 0;
        public int InventoryInTEUs { get; private set;  } = 0;
        public int InventoryInTEUs_Check
        {
            get
            {
                return Blocks.Sum(b => b.Stacks.Sum(s => s.Sum(c => c.TEUs)));
            }
        }
        public HourCounter HC_InventoryInTEUs { get; private set; }
        public List<Group> GroupsUnstacked { get; private set; } = [];
        public List<double> OperationalStackHeights { get; private set; } = new List<double>();
        public double AverageOperationalStackHeight
        {
            get
            {
                return OperationalStackHeights.Count == 0 ? 0 : OperationalStackHeights.Average();
            }
        }
        public double AverageStackHeight
        {
            get
            {
                return HC_InventoryInTEUs.AverageCount / NumberGroundSlots;
            }
        }
        public double ReshufflingRatio
        {
            get
            {
                return 1.0 * NumberOfReshuffles / GroupsUnstacked.Sum(g => g.Containers.Count);
            }
        }
        public int NumberOfYardCraneMoves
        {
            get
            {
                return NumberOfReshuffles + GroupsUnstacked.Sum(g => g.Containers.Count) + NumberOfContainerArrivals;
            }
        }
        #endregion

        public Model(double targetAnnualThroughput, int seed = 0) : base(seed)
        {
            TargetAnnualThroughput = targetAnnualThroughput;
            Schedule(() => GroupArrive(false));
            HC_InventoryInTEUs = AddHourCounter();
        }

        protected override void WarmedUpHandler()
        {
            base.WarmedUpHandler();
            NumberOfContainerArrivals = 0;
            NumberOfGroupArrivals = 0;
            NumberOfReshuffles = 0;
            ThroughputInTEUs_Gate = 0;
            ThroughputInTEUs_Transshipment = 0;
            ThroughputInTEUs_Total = 0;
            GroupsUnstacked.Clear();
            OperationalStackHeights.Clear();
        }

        void GroupArrive(bool init)
        {
            if (!init)
            {
                NumberOfGroupArrivals++;
                var group = new Group
                {
                    Index = NumberOfGroupArrivals,
                    TEUs = DefaultRS.NextDouble() < (Ratio40to20 / (Ratio40to20 + 1)) ? 2 : 1,
                    Size = Poisson.Sample(DefaultRS, AveragePswcGroupSize),
                };

                /// schedule unstack event at Mean Dwelling x 3 
                /// (upperbound for Triangular Distribution) 
                var maxDwellingDays = Math.Max(
                    AverageDwellingTime_Transshipment.TotalDays,
                    AverageDwellingTime_Gate.TotalDays
                    );
                Schedule(() => Depart(group), TimeSpan.FromDays(maxDwellingDays * 3));

                for (int i = 0; i < group.Size; i++)
                {
                    NumberOfContainerArrivals++;
                    var container = new Container
                    {
                        Index = NumberOfContainerArrivals,
                        Group = group,
                        Transshipment = !(DefaultRS.NextDouble() < (GateProportion / (GateProportion + (1 - GateProportion) / 2)))
                    };
                    group.Containers.Add(container);

                    var averageDwellingDays = container.Transshipment?
                        AverageDwellingTime_Transshipment.TotalDays :
                        AverageDwellingTime_Gate.TotalDays;
                    var delay = TimeSpan.FromDays(
                        Triangular.Sample(DefaultRS, 0, averageDwellingDays * 3, averageDwellingDays * 3));
                    Schedule(() => Arrive(container),
                        delay + TimeSpan.FromDays((maxDwellingDays - averageDwellingDays) * 3));                
                }
            }

            double ratePerDayInBoxes = TargetAnnualThroughput * 1e6 / 365 / (
                1 / (Ratio40to20 + 1) * Ratio40to20 * 2 +
                1 / (Ratio40to20 + 1) * 1 * 1) // convert based on 40 to 20 ratio
                * (GateProportion + (1 - GateProportion) / 2); // adjust based on gate proportion
            double ratePerDayInGroups = ratePerDayInBoxes / AveragePswcGroupSize;

            Schedule(() => GroupArrive(false),
                Exponential.Sample(DefaultRS, TimeSpan.FromDays(1 / ratePerDayInGroups)));
        }

        void Arrive(Container container)
        {
            container.Timestamp_Stack = ClockTime;
            if (container.Transshipment)
            {
                ThroughputInTEUs_Transshipment += container.TEUs;
                ThroughputInTEUs_Total += container.TEUs;
            }
            InventoryInTEUs += container.TEUs;
            HC_InventoryInTEUs.ObserveChange(container.TEUs);

            if (StackingAndUnstacking) Schedule(() => Stack(container));
        }

        void Stack(Container container)
        {
            List<Container>? stack = null;
            foreach (var c in container.Group.Containers)
            {
                if (c.StackAllocated != null && c.BlockAllocated != null
                    && c.StackAllocated.Last().Group == container.Group // the top container must be the same group
                    && c.BlockAllocated.NumberOfTiers > c.StackAllocated.Count // the stack has space
                    )
                {
                    stack = c.StackAllocated;
                    // stack container to the stacks of the same group
                    stack.Add(container);
                    container.StackAllocated = c.StackAllocated;
                    container.BlockAllocated = c.BlockAllocated;
                    break;
                }
            }

            if (stack == null)
            {
                var block = Blocks.MaxBy(b => b.NumberOfGroundSlots_Available);
                if (block != null && block.NumberOfGroundSlots_Available >= container.TEUs)
                {
                    // create a new stack in an empty block 
                    stack = new List<Container> { container };
                    block.Stacks.Add(stack);
                    container.StackAllocated = stack;
                    container.BlockAllocated = block;
                }
                else
                {
                    // stack container in a stack of other groups
                    if (container.TEUs == 1)
                    {
                        block = Blocks.MaxBy(b => b.NumberOf1TEUSpace_Available);
                        if (block != null && block.NumberOf1TEUSpace_Available < 1) block = null;
                    }
                    else
                    {
                        block = Blocks.MaxBy(b => b.NumberOf2TEUSpace_Available);
                        if (block != null && block.NumberOf2TEUSpace_Available < 1) block = null;
                    }

                    if (block != null)
                    {
                        stack = block.Stacks
                            .Where(s => s.First().TEUs == container.TEUs && s.Count < block.NumberOfTiers)
                            .MaxBy(s => s.Count);
                        if (stack == null) throw new Exception("Wrong in calculating space available.");
                        stack.Add(container);
                        container.StackAllocated = stack;
                        container.BlockAllocated = block;
                    }
                    else
                    {
                        throw new Exception("Cannot allocate empty stack");
                    }
                }
            }
        }

        void Depart(Group group)
        {
            group.Timestamp_Unstack = ClockTime;
            GroupsUnstacked.Add(group);

            foreach (var container in group.Containers)
            {
                if (container.Transshipment)
                {
                    ThroughputInTEUs_Transshipment += container.TEUs;
                }
                else
                {
                    ThroughputInTEUs_Gate += container.TEUs;
                }
                ThroughputInTEUs_Total += container.TEUs;
                InventoryInTEUs -= container.TEUs;
                HC_InventoryInTEUs.ObserveChange(-container.TEUs);
            }

            if (StackingAndUnstacking) Schedule(() => Unstack(group));

        }
        void Unstack(Group group)
        {

            var stacks = group.Containers.Select(c => c.StackAllocated!).Distinct().ToList();
            var toReshuffle = new List<Container>();
            foreach (var stack in stacks)
            {
                var block = stack.First().BlockAllocated!;
                OperationalStackHeights.Add(stack.Count);
                while (stack.Count(c => c.Group == group) > 0)
                {
                    if (stack.Last().Group != group) toReshuffle.Add(stack.Last());
                    stack.Last().BlockAllocated = null;
                    stack.Last().StackAllocated = null;
                    stack.RemoveAt(stack.Count - 1);
                }
                if (stack.Count == 0)
                {
                    block.Stacks.Remove(stack);
                }
            }

            NumberOfReshuffles += toReshuffle.Count;
            foreach (var container in toReshuffle) 
                Schedule(() => Stack(container));
        }
    }
}
