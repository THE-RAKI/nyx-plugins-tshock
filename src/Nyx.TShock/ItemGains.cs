namespace Nyx.TShock;

// What one player gained of the watched items, from how many they hold at each look. Moving a stack shows it twice or
// not at all for a moment, so a number counts once two looks in a row agree on it.
public sealed class ItemGains
{
    private readonly Dictionary<int, (int Settled, int Last)> _held = [];

    public ItemGains(IReadOnlyDictionary<int, int> held)
    {
        ArgumentNullException.ThrowIfNull(held);
        foreach ((int item, int count) in held)
        {
            _held[item] = (count, count);
        }
    }

    public IReadOnlyList<(int Item, int Count)> Look(IReadOnlyDictionary<int, int> held)
    {
        ArgumentNullException.ThrowIfNull(held);
        List<(int, int)> gained = [];
        foreach ((int item, int now) in held)
        {
            (int settled, int last) = _held.GetValueOrDefault(item);
            int sure = Math.Min(last, now);
            if (sure > settled)
            {
                gained.Add((item, sure - settled));
                settled = sure;
            }
            _held[item] = (Math.Min(settled, Math.Max(last, now)), now);
        }
        return gained;
    }
}
