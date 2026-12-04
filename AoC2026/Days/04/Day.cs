using ConsoleApp;
using System.Diagnostics;
using System.Numerics;

internal class Day04 : IDay
{
    private string[] data;

    public decimal Part1()
    {
        decimal sum = 0;
        foreach (var line in data)
        {
            var lenght = line.Length;

            var chars = line.ToCharArray().Distinct();

            var charcount = chars.Count(x => x != '?');

            if (charcount <= 1)
            {
                sum += 1;
                continue;
            }

            var combos = Combos(line);

            int shortest = line.Length;
            foreach (var combo in combos)
            {
                var hmm = ShortestRepeating(combo);
                if (hmm < shortest)
                    shortest = hmm;
            }
            sum += shortest;
        }

        return sum;
    }

    private List<string> Combos(string input)
    {
        List<string> toReturn = [];

        var chars = input.ToCharArray().Distinct();

        if (!chars.Contains('?'))
            return [input];


        foreach (var ch in chars.Where(x => x != '?'))
        {
            var index = input.IndexOf('?');
            var newString = input.Substring(0, index) + ch + input.Substring(index + 1, input.Length - index - 1);

            toReturn.AddRange(Combos(newString));

        }

        return toReturn;
    }

    private int ShortestRepeating(string input)
    {
        int toTry = input.ToCharArray().Distinct().Count();

        while (toTry < input.Length)
        {
            var segment = input.Substring(0, toTry);

            var toCmp = segment;
            for (int i = 0; i < input.Length / toTry; i++)
                toCmp += segment;

            toCmp = toCmp.Substring(0, input.Length);

            if (toCmp == input)
                return toTry;
            toTry++;
        }

        return input.Length;
    }


    public decimal Part2()
    {
        var joined = string.Join("", data);

        int questionMarks = joined.Count(c => c == '?');
        int uniqueChars = joined.Where(c => c != '?').Distinct().Count();

        BigInteger perLineCombinations = BigInteger.Zero;
        foreach (var line in data)
        {
            int lineQMarks = line.Count(c => c == '?');
            int lineUniqueChars = line.Where(c => c != '?').Distinct().Count();
            if (lineQMarks > 0 && lineUniqueChars > 0)
                perLineCombinations += BigInteger.Pow(lineUniqueChars, lineQMarks);
        }
        Console.WriteLine($"Part 1 - Possible combinations: {perLineCombinations}");

        Console.WriteLine();

        //Console.WriteLine($"Part 2 - Unique chars (non-?): {uniqueChars}");
        //Console.WriteLine($"Part 2 - Question marks: {questionMarks}");
        var combinations = BigInteger.Pow(uniqueChars, questionMarks);
        Console.WriteLine($"Part 2 - Possible combinations: {combinations}");
        Console.WriteLine($"Joined is {(combinations > perLineCombinations ? "larger" : combinations < perLineCombinations ? "smaller" : "equal")}");

        return (decimal)(combinations % (BigInteger)decimal.MaxValue);
    }



    public void ReadInput()
    {
        var filename = Debugger.IsAttached ? "Example.txt" : "Input.txt";
        data = File.ReadAllLines($"days/{GetType().Name.Substring(3)}/{filename}");


    }
}