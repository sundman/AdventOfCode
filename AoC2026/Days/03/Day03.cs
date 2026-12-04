using ConsoleApp;
using System.Diagnostics;
using static System.Runtime.InteropServices.JavaScript.JSType;

internal class Day03 : IDay
{
    public decimal Part1()
    {
        int size = input.GetLength(0);
        int count = 0;
        for (int y = 0; y < size; y++)
        {
            for (int t1 = 0; t1 < size; t1++)
            {
                if (!input[t1, y]) continue;
                for (int t2 = t1 + 1; t2 < size; t2++)
                {
                    if (!input[t2, y]) continue;

                    var sqSize = t2 - t1;
                    var ny = y + sqSize;

                    if (ny < size && input[t1, ny] && input[t2, ny])
                        count++;
                }
            }
        }
        return count;
    }

    public decimal Part2()
    {
        int count = 0;
        var pts = pointArr;
        for (int i = 0; i < pts.Length; i++)
        {
            int x1 = pts[i] >> 16, y1 = pts[i] & 0xFFFF;
            for (int j = i + 1; j < pts.Length; j++)
            {
                int x2 = pts[j] >> 16, y2 = pts[j] & 0xFFFF;
                int dx = x2 - x1, dy = y2 - y1;

                if (pointSet.Contains((x1 - dy) << 16 | (y1 + dx)) &&
                    pointSet.Contains((x2 - dy) << 16 | (y2 + dx)))
                    count++;
            }
        }
        return count / 2;
    }


    bool[,] input;
    int size;
    HashSet<int> pointSet;
    int[] pointArr;

    public void ReadInput()
    {
        var filename = Debugger.IsAttached ? "Example.txt" : "Input.txt";
        var data = File.ReadAllLines($"days/{GetType().Name.Substring(3)}/{filename}");

        size = data.Length;
        input = new bool[size, size];
        pointSet = new HashSet<int>();

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
                if (data[x][y] == '#')
                {
                    input[x, y] = true;
                    pointSet.Add(x << 16 | y);
                }
        }
        pointArr = pointSet.ToArray();
    }
}