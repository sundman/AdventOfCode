using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.IO;

class Program
{
    static async Task<int> Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Usage: dotnet run -- <year> <day> [outputFile]");
            return 2;
        }

        var year = args[0];
        var day = args[1];
        var outFile = args.Length >= 3 ? args[2] : $"input-{year}-day{day}.txt";
        var session = Environment.GetEnvironmentVariable("AOC_SESSION");
        if (string.IsNullOrEmpty(session))
        {
            Console.Error.WriteLine("Set environment variable AOC_SESSION with your Advent of Code session cookie.");
            return 3;
        }

        var handler = new HttpClientHandler { CookieContainer = new CookieContainer() };
        handler.CookieContainer.Add(new Cookie("session", session, "/", ".adventofcode.com"));

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://adventofcode.com/") };
        var url = $"{year}/day/{day}/input";
        var resp = await http.GetAsync(url);

        if (!resp.IsSuccessStatusCode)
        {
            Console.Error.WriteLine($"Failed: {resp.StatusCode} - {await resp.Content.ReadAsStringAsync()}");
            return 4;
        }

        var content = await resp.Content.ReadAsStringAsync();
        await File.WriteAllTextAsync(outFile, content);
        Console.WriteLine($"Saved to {outFile}");
        return 0;
    }
}