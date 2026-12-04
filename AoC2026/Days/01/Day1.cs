using ConsoleApp;
using System.Diagnostics;

internal class Day1 : IDay
{
    public decimal Part1()
    {
       return 0;
    }

    public decimal Part2()
    {
        return 0;

    }

    public void ReadInput()
    {
        var filename = Debugger.IsAttached ? "Example.txt" : "Input.txt";
        var data = File.ReadAllLines($"days/{GetType().Name.Substring(3)}/{filename}");
    }
}