

namespace MasonLab.DesignTokens.SharedKernel;

/// <summary>A small longest-common-subsequence line diff, so one inserted line reads as one line.</summary>
internal static class LineDiff
{
    public static IReadOnlyList<string> Lines(string current, string expected, int limit)
    {
        var have = current.Split('\n');
        var want = expected.Split('\n');
        var lcs = new int[have.Length + 1, want.Length + 1];
        for (var i = have.Length - 1; i >= 0; i--)
        {
            for (var j = want.Length - 1; j >= 0; j--)
            {
                lcs[i, j] = have[i] == want[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        var lines = new List<string>();
        int h = 0, w = 0;
        while ((h < have.Length || w < want.Length) && lines.Count < limit)
        {
            if (h < have.Length && w < want.Length && have[h] == want[w])
            {
                h++;
                w++;
            }
            else if (w < want.Length && (h == have.Length || lcs[h, w + 1] > lcs[h + 1, w]))
            {
                lines.Add($"+ line {w + 1}: {want[w]}");
                w++;
            }
            else
            {
                lines.Add($"- line {h + 1}: {have[h]}");
                h++;
            }
        }

        return lines;
    }
}
