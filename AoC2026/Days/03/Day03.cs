using ConsoleApp;
using System.Diagnostics;

internal class Day03 : IDay
{
    public decimal Part1()
    {
        int gridSize = grid.GetLength(0);
        int count = 0;
        for (int col = 0; col < gridSize; col++)
        {
            for (int topRow = 0; topRow < gridSize; topRow++)
            {
                if (!grid[topRow, col]) continue;
                for (int bottomRow = topRow + 1; bottomRow < gridSize; bottomRow++)
                {
                    if (!grid[bottomRow, col]) continue;

                    var sideLength = bottomRow - topRow;
                    var rightCol = col + sideLength;

                    if (rightCol < gridSize && grid[topRow, rightCol] && grid[bottomRow, rightCol])
                        count++;
                }
            }
        }
        return count;
    }

    public decimal Part2()
    {
        int count = 0;
        var trees = treeArray;
        var g = grid;
        int gridSize = size;
        for (int i = 0; i < trees.Length; i++)
        {
            int row1 = trees[i] >> 16, col1 = trees[i] & 0xFFFF;
            for (int j = i + 1; j < trees.Length; j++)
            {
                int row2 = trees[j] >> 16, col2 = trees[j] & 0xFFFF;
                int dRow = row2 - row1, dCol = col2 - col1;

                int cornerRow3 = row1 - dCol, cornerCol3 = col1 + dRow;
                int cornerRow4 = row2 - dCol, cornerCol4 = col2 + dRow;

                if ((uint)cornerRow3 < (uint)gridSize && (uint)cornerCol3 < (uint)gridSize &&
                    (uint)cornerRow4 < (uint)gridSize && (uint)cornerCol4 < (uint)gridSize &&
                    g[cornerRow3, cornerCol3] && g[cornerRow4, cornerCol4])
                    count++;
            }
        }
        return count / 2;
    }


    bool[,] grid;
    int size;
    int[] treeArray;

    public void ReadInput()
    {
        var filename = Debugger.IsAttached ? "Example.txt" : "Input.txt";
        var data = File.ReadAllLines($"days/{GetType().Name.Substring(3)}/{filename}");

        size = data.Length;
        grid = new bool[size, size];
        var trees = new List<int>();

        for (int row = 0; row < size; row++)
        {
            for (int col = 0; col < size; col++)
                if (data[row][col] == '#')
                {
                    grid[row, col] = true;
                    trees.Add(row << 16 | col);
                }
        }
        treeArray = trees.ToArray();
    }
}