using System.Text.Json;

namespace Nyx.TShock;

// JSON keeps a name whole when it has spaces, quotes, line breaks or letters the console can't print. Each line repeats
// the question's tag, which only Nyx knows, so a chat line printed as "name: message" can't pass for an answer.
public static class Answers
{
    public static bool IsTag(string text) =>
        text.Length is >= 8 and <= 64
        && text.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'z') or (>= 'A' and <= 'Z'));

    public static IEnumerable<string> Owners(string tag, IEnumerable<string> accounts)
    {
        int count = 0;
        foreach (string account in accounts.Order(StringComparer.OrdinalIgnoreCase))
        {
            count++;
            yield return $"nyx {tag} owner {JsonSerializer.Serialize(account)}";
        }
        yield return $"nyx {tag} owners {count}";
    }

    // "counts" hands over the tag of the counts printed between questions (NYX-1505).
    public static IEnumerable<string> Players(string tag, string countTag, IEnumerable<OnlinePlayer> players, int most)
    {
        int count = 0;
        foreach (OnlinePlayer player in players)
        {
            count++;
            yield return $"nyx {tag} player {JsonSerializer.Serialize(player.Name)} {JsonSerializer.Serialize(player.Account)}";
        }
        yield return $"nyx {tag} counts {countTag}";
        yield return $"nyx {tag} players {count} of {most}";
    }

    public static IEnumerable<string> Watching(string tag, string countTag, int items) =>
        [$"nyx {tag} counts {countTag}", $"nyx {tag} watching {items}"];

    public static string Online(string countTag, int count, int most) => $"nyx {countTag} online {count} of {most}";

    public static string Failed(string tag, string problem) => $"nyx {tag} failed {problem}";
}

public sealed record OnlinePlayer(string Name, string? Account);
