using System;
using System.Linq;
static class P
{
    static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        int j = a.Length > 0 ? int.Parse(a[0]) : 10;
        var levels = a.Length > 1 ? a[1].Split(',').Select(int.Parse).ToList() : null;
        return SteamPunkCard.Battle.EditorTools.DifficultyCheck.Run(j, levels, Console.WriteLine) > 0 ? 1 : 0;
    }
}
