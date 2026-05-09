using System.IO;
using Xunit;
using cli_life;


namespace LifeTest
{
    public class LifeTests
    {
        // ========== Базовые правила (5 тестов) ==========
        [Fact]
        public void LiveCell_WithZeroNeighbors_Dies()
        {
            var board = new Board(3, 3, 1, 0);
            board.Cells[1, 1].IsAlive = true;
            board.Advance();
            Assert.False(board.Cells[1, 1].IsAlive);
        }

        [Fact]
        public void LiveCell_WithOneNeighbor_Dies()
        {
            var board = new Board(3, 3, 1, 0);
            board.Cells[0, 0].IsAlive = true;
            board.Cells[0, 1].IsAlive = true;
            board.Advance();
            Assert.False(board.Cells[0, 0].IsAlive);
        }

        [Fact]
        public void LiveCell_WithFourNeighbors_Dies()
        {
            var board = new Board(3, 3, 1, 0);
            foreach (var cell in board.Cells) cell.IsAlive = true;
            board.Advance();
            Assert.False(board.Cells[1, 1].IsAlive);
        }

        [Fact]
        public void DeadCell_WithThreeNeighbors_BecomesAlive()
        {
            var board = new Board(3, 3, 1, 0);
            board.Cells[0, 0].IsAlive = board.Cells[0, 1].IsAlive = board.Cells[0, 2].IsAlive = true;
            board.Advance();
            Assert.True(board.Cells[1, 1].IsAlive);
        }

        [Fact]
        public void LiveCell_WithTwoNeighbors_StaysAlive()
        {
            var board = new Board(3, 3, 1, 0);
            board.Cells[0, 0].IsAlive = board.Cells[0, 1].IsAlive = board.Cells[1, 0].IsAlive = true;
            board.Advance();
            Assert.True(board.Cells[1, 0].IsAlive);
        }

        // ========== Стабильные фигуры (3 теста) ==========
        [Fact]
        public void Block_RemainsStable()
        {
            var board = new Board(4, 4, 1, 0);
            board.Cells[1, 1].IsAlive = true;
            board.Cells[1, 2].IsAlive = true;
            board.Cells[2, 1].IsAlive = true;
            board.Cells[2, 2].IsAlive = true;
            board.Advance();
            Assert.True(board.Cells[1, 1].IsAlive);
            Assert.True(board.Cells[1, 2].IsAlive);
            Assert.True(board.Cells[2, 1].IsAlive);
            Assert.True(board.Cells[2, 2].IsAlive);
        }

        [Fact]
        public void Beehive_RemainsStable()
        {
            var board = new Board(6, 5, 1, 0);
            // улей: (2,1), (3,1), (1,2), (4,2), (2,3), (3,3)
            board.Cells[2, 1].IsAlive = true;
            board.Cells[3, 1].IsAlive = true;
            board.Cells[1, 2].IsAlive = true;
            board.Cells[4, 2].IsAlive = true;
            board.Cells[2, 3].IsAlive = true;
            board.Cells[3, 3].IsAlive = true;
            board.Advance();
            Assert.True(board.Cells[2, 1].IsAlive);
            Assert.True(board.Cells[3, 1].IsAlive);
            Assert.True(board.Cells[1, 2].IsAlive);
            Assert.True(board.Cells[4, 2].IsAlive);
            Assert.True(board.Cells[2, 3].IsAlive);
            Assert.True(board.Cells[3, 3].IsAlive);
        }

        [Fact]
        public void Blinker_OscillatesWithPeriod2()
        {
            var board = new Board(5, 5, 1, 0);
            board.Cells[2, 1].IsAlive = true;
            board.Cells[2, 2].IsAlive = true;
            board.Cells[2, 3].IsAlive = true;
            board.Advance(); // горизонтальный
            Assert.True(board.Cells[1, 2].IsAlive);
            Assert.True(board.Cells[2, 2].IsAlive);
            Assert.True(board.Cells[3, 2].IsAlive);
            Assert.False(board.Cells[2, 1].IsAlive);
            Assert.False(board.Cells[2, 3].IsAlive);
            board.Advance(); // возврат к вертикальному
            Assert.True(board.Cells[2, 1].IsAlive);
            Assert.True(board.Cells[2, 2].IsAlive);
            Assert.True(board.Cells[2, 3].IsAlive);
            Assert.False(board.Cells[1, 2].IsAlive);
        }

        // ========== Движущаяся фигура (1 тест) ==========
        [Fact]
        public void Glider_MovesAfterFourGenerations()
        {
            var board = new Board(6, 6, 1, 0);
            // глайдер: (1,0), (2,1), (0,2), (1,2), (2,2)
            board.Cells[1, 0].IsAlive = true;
            board.Cells[2, 1].IsAlive = true;
            board.Cells[0, 2].IsAlive = true;
            board.Cells[1, 2].IsAlive = true;
            board.Cells[2, 2].IsAlive = true;

            board.Advance();
            board.Advance();
            board.Advance();
            board.Advance();

            // новое положение (смещение на 1 по диагонали)
            Assert.True(board.Cells[2, 1].IsAlive);
            Assert.True(board.Cells[3, 2].IsAlive);
            Assert.True(board.Cells[1, 3].IsAlive);
            Assert.True(board.Cells[2, 3].IsAlive);
            Assert.True(board.Cells[3, 3].IsAlive);
            // старая позиция пуста
            Assert.False(board.Cells[1, 0].IsAlive);
            Assert.False(board.Cells[0, 2].IsAlive);
        }

        // ========== Сохранение и загрузка (2 теста) ==========
        [Fact]
        public void SaveLoad_ProducesIdenticalBoard()
        {
            var board = new Board(4, 4, 1, 0.6);
            string path = "test_save.txt";
            board.Save(path);
            var loaded = Board.Load(path, 1);
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 4; y++)
                    Assert.Equal(board.Cells[x, y].IsAlive, loaded.Cells[x, y].IsAlive);
            File.Delete(path);
        }

        [Fact]
        public void Load_NonExistingFile_ThrowsFileNotFoundException()
        {
            Assert.Throws<FileNotFoundException>(() => Board.Load("nonexistent.txt"));
        }

        // ========== Подсчёт живых клеток (2 теста) ==========
        [Fact]
        public void LiveCellCount_AllCellsAlive_ReturnsTotalCells()
        {
            var board = new Board(10, 10, 1, 1.0);
            Assert.Equal(100, board.LiveCellCount());
        }

        [Fact]
        public void LiveCellCount_EmptyBoard_ReturnsZero()
        {
            var board = new Board(5, 5, 1, 0);
            Assert.Equal(0, board.LiveCellCount());
        }

        // ========== Кластеры (3 теста) ==========
        [Fact]
        public void FindClusters_AllDead_ReturnsEmptyList()
        {
            var board = new Board(5, 5, 1, 0);
            var clusters = board.FindClusters();
            Assert.Empty(clusters);
        }

        [Fact]
        public void FindClusters_SingleCell_ReturnsOneClusterOfSizeOne()
        {
            var board = new Board(3, 3, 1, 0);
            board.Cells[1, 1].IsAlive = true;
            var clusters = board.FindClusters();
            Assert.Single(clusters);
            Assert.Single(clusters[0]);
        }

        [Fact]
        public void FindClusters_TwoSeparateCells_ReturnsTwoClusters()
        {
            var board = new Board(4, 4, 1, 0);
            board.Cells[0, 0].IsAlive = true;
            board.Cells[3, 3].IsAlive = true;
            var clusters = board.FindClusters();
            Assert.Equal(2, clusters.Count);
        }
    }
}