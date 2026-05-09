using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.Extensions.Configuration;
using ScottPlot;

namespace cli_life
{
    // ==================== Класс клетки ====================
    public class Cell
    {
        public bool IsAlive;
        public readonly List<Cell> neighbors = new List<Cell>();
        private bool IsAliveNext;

        public void DetermineNextLiveState()
        {
            int liveNeighbors = neighbors.Count(x => x.IsAlive);
            if (IsAlive)
                IsAliveNext = liveNeighbors == 2 || liveNeighbors == 3;
            else
                IsAliveNext = liveNeighbors == 3;
        }

        public void Advance()
        {
            IsAlive = IsAliveNext;
        }
    }

    // ==================== Класс доски ====================
    public class Board
    {
        public readonly Cell[,] Cells;
        public readonly int CellSize;
        public int Columns => Cells.GetLength(0);
        public int Rows => Cells.GetLength(1);
        public int Width => Columns * CellSize;
        public int Height => Rows * CellSize;

        public Board(int width, int height, int cellSize, double liveDensity = 0.1)
        {
            CellSize = cellSize;
            Cells = new Cell[width / cellSize, height / cellSize];
            for (int x = 0; x < Columns; x++)
                for (int y = 0; y < Rows; y++)
                    Cells[x, y] = new Cell();
            ConnectNeighbors();
            Randomize(liveDensity);
        }

        readonly Random rand = new Random();
        public void Randomize(double liveDensity)
        {
            foreach (var cell in Cells)
                cell.IsAlive = rand.NextDouble() < liveDensity;
        }

        public void Advance()
        {
            foreach (var cell in Cells)
                cell.DetermineNextLiveState();
            foreach (var cell in Cells)
                cell.Advance();
        }

        private void ConnectNeighbors()
        {
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    int xL = (x > 0) ? x - 1 : Columns - 1;
                    int xR = (x < Columns - 1) ? x + 1 : 0;
                    int yT = (y > 0) ? y - 1 : Rows - 1;
                    int yB = (y < Rows - 1) ? y + 1 : 0;

                    Cells[x, y].neighbors.Add(Cells[xL, yT]);
                    Cells[x, y].neighbors.Add(Cells[x, yT]);
                    Cells[x, y].neighbors.Add(Cells[xR, yT]);
                    Cells[x, y].neighbors.Add(Cells[xL, y]);
                    Cells[x, y].neighbors.Add(Cells[xR, y]);
                    Cells[x, y].neighbors.Add(Cells[xL, yB]);
                    Cells[x, y].neighbors.Add(Cells[x, yB]);
                    Cells[x, y].neighbors.Add(Cells[xR, yB]);
                }
            }
        }

        // Сохранение и загрузка
        public void Save(string filePath)
        {
            var sb = new StringBuilder();
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                    sb.Append(Cells[x, y].IsAlive ? '1' : '0');
                sb.AppendLine();
            }
            File.WriteAllText(filePath, sb.ToString());
        }

        public static Board Load(string filePath, int cellSize = 1)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File not found: {filePath}");
            string[] lines = File.ReadAllLines(filePath);
            int rows = lines.Length;
            int columns = lines[0].Length;
            Board board = new Board(columns, rows, cellSize, liveDensity: 0);
            for (int y = 0; y < rows; y++)
            {
                string line = lines[y];
                int length = Math.Min(line.Length, columns);
                for (int x = 0; x < length; x++)
                    board.Cells[x, y].IsAlive = (line[x] == '1');
            }
            return board;
        }

        // Методы для исследования (Задача №2)
        public int LiveCellCount() => Cells.Cast<Cell>().Count(c => c.IsAlive);

        public List<List<(int x, int y)>> FindClusters()
        {
            bool[,] visited = new bool[Columns, Rows];
            var clusters = new List<List<(int x, int y)>>();
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    if (!Cells[x, y].IsAlive || visited[x, y]) continue;
                    var cluster = new List<(int x, int y)>();
                    var queue = new Queue<(int x, int y)>();
                    queue.Enqueue((x, y));
                    visited[x, y] = true;
                    while (queue.Count > 0)
                    {
                        (int cx, int cy) = queue.Dequeue();
                        cluster.Add((cx, cy));
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                if (dx == 0 && dy == 0) continue;
                                int nx = cx + dx, ny = cy + dy;
                                if (nx >= 0 && nx < Columns && ny >= 0 && ny < Rows &&
                                    Cells[nx, ny].IsAlive && !visited[nx, ny])
                                {
                                    visited[nx, ny] = true;
                                    queue.Enqueue((nx, ny));
                                }
                            }
                        }
                    }
                    clusters.Add(cluster);
                }
            }
            return clusters;
        }
    }

    // ==================== Главный класс программы ====================
    class Program
    {
        static Board board;
        static IConfiguration config;

        static void LoadConfiguration()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)    // ← ищем config.json рядом с EXE
                .AddJsonFile("config.json", optional: false, reloadOnChange: false);
            config = builder.Build();
        }

        static void Reset()
        {
            int width = int.Parse(config["board:width"]);
            int height = int.Parse(config["board:height"]);
            int cellSize = int.Parse(config["board:cellSize"]);
            double density = double.Parse(config["board:liveDensity"], System.Globalization.CultureInfo.InvariantCulture);
            board = new Board(width, height, cellSize, density);
        }

        static void Render()
        {
            for (int row = 0; row < board.Rows; row++)
            {
                for (int col = 0; col < board.Columns; col++)
                    Console.Write(board.Cells[col, row].IsAlive ? '*' : ' ');
                Console.Write('\n');
            }
        }

        // Создание файлов с фигурами, если их нет
        static void EnsureDataFilesExist()
        {
            Directory.CreateDirectory("Data");
            if (!File.Exists("Data/glider.txt"))
                File.WriteAllText("Data/glider.txt", "00000\n00100\n00010\n01110\n00000");
            if (!File.Exists("Data/blinker.txt"))
                File.WriteAllText("Data/blinker.txt", "00000\n00100\n00100\n00100\n00000");
            if (!File.Exists("Data/block.txt"))
                File.WriteAllText("Data/block.txt", "0000\n0110\n0110\n0000");
            // ... добавьте другие фигуры
        }

        // ========== Исследовательская часть (можно запускать отдельно) ==========
        static void RunResearch()
            {
            var densities = new double[] { 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9 };
            int trials = 10, maxGen = 200;
            var sb = new StringBuilder("Density\tAvgStableGen\n");
            var avgs = new double[densities.Length];

            for (int i = 0; i < densities.Length; i++)
            {
                long total = 0;
                for (int t = 0; t < trials; t++)
                {
                    var b = new Board(50, 20, 1, densities[i]);
                    int prev = b.LiveCellCount(), stable = 0, gen;
                    for (gen = 1; gen <= maxGen; gen++)
                    {
                        b.Advance();
                        int cur = b.LiveCellCount();
                        if (cur == prev)
                        {
                            stable++;
                            if (stable >= 5) break;
                        }
                        else stable = 0;
                        prev = cur;
                    }
                    total += (gen > maxGen) ? maxGen : gen - 5;
                }
                double avg = (double)total / trials;
                avgs[i] = avg;
                sb.AppendLine($"{densities[i]}\t{avg:F1}");
            }

            // Сохраняем текстовые данные
            Directory.CreateDirectory("Data");
            File.WriteAllText("Data/data.txt", sb.ToString());

            // Строим график через ScottPlot 4
            var plt = new ScottPlot.Plot(800, 600);
            plt.AddScatter(densities, avgs);
            plt.Title("Stabilization Time vs Density");
            plt.XLabel("Density");
            plt.YLabel("Generations to stabilize");
            plt.SaveFig("Data/plot.png");

            Console.WriteLine("Исследование завершено. Данные в Data/data.txt, график в Data/plot.png");
        }

        static void Main(string[] args)
        {
            LoadConfiguration();
            EnsureDataFilesExist();   // создаёт файлы фигур в Data/

            
             RunResearch();
             return;

            Reset();
            
            board = Board.Load("Data/glider.txt");
            
            while (true)
            {
                Console.Clear();
                Render();
                board.Advance();
                Thread.Sleep(int.Parse(config["simulation:delayMs"]));

                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true).Key;
                    if (key == ConsoleKey.S) { board.Save("saved.txt"); Console.WriteLine("Сохранено."); }
                    else if (key == ConsoleKey.L && File.Exists("saved.txt")) { board = Board.Load("saved.txt"); Console.WriteLine("Загружено."); }
                    else if (key == ConsoleKey.Q) break;
                }
            }
        }
    }
}