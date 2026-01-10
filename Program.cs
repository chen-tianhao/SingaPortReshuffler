// See https://aka.ms/new-console-template for more information
using MathNet.Numerics.LinearRegression;
using MathNet.Numerics.Random;
using SingaPortReshuffler;
using System.Xml.Linq;

Console.WriteLine("## SingaPort Reshuffler by C4NGP @ NUS\n");

foreach (var pswcSize in new double[] { 13, 11, 6.5 })
{
    foreach (var canopy in new bool[] { false, true })
    {
        foreach (var targetTP in new double[] { 22, 21.5, 21, 20.5, 20, 19.5, 19, 18.5, 18 })
        {
            var reshufflingRatios = new List<double>();
            var yardCraneRate = new List<double>();
            var stackingHeights = new List<double>();
            var operationalStackingHeights = new List<double>();

            for (int seed = 0; seed < 10; seed++)
            {
                var sim = new Model(targetAnnualThroughput: 21, seed);
                sim.AveragePswcGroupSize = pswcSize;

                // increase gate proportion due to shrinking capacity
                //sim.GateProportion += 0.1 * (1 - targetTP / 21); 

                #region Baseline - Full
                //for (int i = 0; i < 89; i++) sim.Blocks.Add(new Block { NumberOfBays = 20, NumberOfRows = 12 });
                //for (int i = 0; i < 118; i++) sim.Blocks.Add(new Block { NumberOfBays = 21, NumberOfRows = 12 });
                //for (int i = 0; i < 113; i++) sim.Blocks.Add(new Block { NumberOfBays = 22, NumberOfRows = 12 });
                //for (int i = 0; i < 2; i++) sim.Blocks.Add(new Block { NumberOfBays = 18, NumberOfRows = 12 });
                //for (int i = 0; i < 2; i++) sim.Blocks.Add(new Block { NumberOfBays = 19, NumberOfRows = 12 });
                //sim.TargetAnnualThroughput = targetTP;
                //sim.StackingAndUnstacking = false;
                #endregion

                #region Baseline - Single Block
                if (!canopy)
                {
                    sim.Blocks.Add(new Block { NumberOfBays = 22, NumberOfRows = 12 });
                    sim.TargetAnnualThroughput = targetTP * sim.NumberGroundSlots / 81816;
                }
                #endregion

                #region Baseline - Canopy
                //for (int i = 0; i < 79; i++) sim.Blocks.Add(new Block { NumberOfBays = 20, NumberOfRows = 12 });
                //for (int i = 0; i < 78; i++) sim.Blocks.Add(new Block { NumberOfBays = 21, NumberOfRows = 12 });
                //for (int i = 0; i < 73; i++) sim.Blocks.Add(new Block { NumberOfBays = 22, NumberOfRows = 12 });
                //for (int i = 0; i < 2; i++) sim.Blocks.Add(new Block { NumberOfBays = 18, NumberOfRows = 12 });
                //for (int i = 0; i < 2; i++) sim.Blocks.Add(new Block { NumberOfBays = 19, NumberOfRows = 12 });
                //for (int i = 0; i < 10; i++) sim.Blocks.Add(new Block { NumberOfBays = 20, NumberOfRows = 11 });
                //for (int i = 0; i < 40; i++) sim.Blocks.Add(new Block { NumberOfBays = 21, NumberOfRows = 11 });
                //for (int i = 0; i < 40; i++) sim.Blocks.Add(new Block { NumberOfBays = 22, NumberOfRows = 11 });
                //sim.TargetAnnualThroughput = targetTP;
                //sim.StackingAndUnstacking = false;
                #endregion

                #region Canopy - Single Block
                if (canopy)
                {
                    sim.Blocks.Add(new Block { NumberOfBays = 22, NumberOfRows = 12 });
                    sim.TargetAnnualThroughput = targetTP * sim.NumberGroundSlots / 79896;
                }
                #endregion


                while (true)
                {
                    var t = sim.ClockTime - DateTime.MinValue;
                    if (t > sim.AverageDwellingTime_Transshipment * 3) break;
                    sim.Run(TimeSpan.FromDays(0.1));
                    //Console.WriteLine($"Warming Up {t.TotalDays} Days...");
                    //Console.WriteLine($"Avg. Stack Height: {Math.Round(sim.AverageStackHeight, 2)}");
                    //Console.WriteLine($"Avg.Oprational Stack Height: {Math.Round(sim.AverageOperationalStackHeight, 2)}");
                    //Console.WriteLine($"Inventory in TEUs: {sim.InventoryInTEUs}");
                    //Console.WriteLine($"#Reshuffles: {sim.NumberOfReshuffles}");
                    //Console.SetCursorPosition(0, Console.CursorTop - 5);

                }
                sim.WarmUp(TimeSpan.FromDays(0));

                double step = 1;
                for (double i = 0; i < 365 / step; i++)
                {
                    sim.Run(TimeSpan.FromDays(step));
                    //Console.WriteLine($"Simulating {i * step} Days...");
                    //Console.WriteLine($"Avg. Stack Height: {Math.Round(sim.AverageStackHeight, 2)}   ");
                    //Console.WriteLine($"Avg.Oprational Stack Height: {Math.Round(sim.AverageOperationalStackHeight, 2)}   ");        
                    //Console.WriteLine($"Inventory in TEUs: {sim.InventoryInTEUs}  ");
                    //Console.WriteLine($"#Reshuffles: {sim.NumberOfReshuffles}  ");
                    //Console.SetCursorPosition(0, Console.CursorTop - 5);
                }

                //Console.SetCursorPosition(0, Console.CursorTop);
                //Console.WriteLine("TP #Groups: {0} #Boxes: {1}m, #TEUs: {2}m(T) + {3}m(G) = {4}m | Avg.H: {5} Rshf.Ratio: {6}%",
                //    sim.NumberOfGroupArrivals,
                //    Math.Round(sim.NumberOfContainerArrivals / 1e6, 3),
                //    Math.Round(sim.ThroughputInTEUs_Transshipment / 1e6, 3),
                //    Math.Round(sim.ThroughputInTEUs_Gate / 1e6, 3),
                //    Math.Round(sim.ThroughputInTEUs_Total / 1e6, 3),
                //    Math.Round(sim.AverageStackHeight, 3),
                //    Math.Round(sim.ReshufflingRatio * 100, 2)
                //    );

                reshufflingRatios.Add(sim.ReshufflingRatio);
                yardCraneRate.Add(1.0 * sim.NumberOfYardCraneMoves / 365 / 24);
                stackingHeights.Add(sim.AverageStackHeight);
                operationalStackingHeights.Add(sim.AverageOperationalStackHeight);
            }
            Console.WriteLine($"Canopy:{(canopy ? "Yes" : "No")} PswcSize:{pswcSize}, TP:{targetTP}, ReshuffleRatio:{Math.Round(reshufflingRatios.Average() * 100, 2)}%, YCRate:{Math.Round(yardCraneRate.Average(), 2)}, Avg.H:{Math.Round(stackingHeights.Average(), 2)}, Avg.Op.H:{Math.Round(operationalStackingHeights.Average(), 2)}");
        }
        Console.WriteLine();
    }
}
