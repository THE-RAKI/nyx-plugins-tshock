using System.Globalization;
using Terraria;
using Terraria.ID;

namespace Nyx.TShock;

// The items Nyx asked for, by their number in the game.
public sealed class WatchedItems
{
    private readonly Dictionary<int, string[]> _ids;

    public WatchedItems(IEnumerable<string> asked)
    {
        ArgumentNullException.ThrowIfNull(asked);
        _ids = asked
            .Select(Find)
            .Where(item => item.Number > 0)
            .Distinct()
            .GroupBy(item => item.Number, item => item.Id)
            .ToDictionary(item => item.Key, item => item.ToArray());
    }

    public int Count => _ids.Count;

    // As it was asked for, which is what the event is matched with: by number, by name, or both.
    public IReadOnlyList<string> IdsOf(int item) => _ids[item];

    public bool Same(WatchedItems other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Asked().SetEquals(other.Asked());
    }

    internal Dictionary<int, int> HeldBy(Player player)
    {
        Dictionary<int, int> held = _ids.Keys.ToDictionary(item => item, _ => 0);
        foreach (Item? item in Everything(player))
        {
            if (item is { stack: > 0 } && held.TryGetValue(item.type, out int count))
            {
                held[item.type] = count + item.stack;
            }
        }
        return held;
    }

    private HashSet<(int, string)> Asked() => [.. _ids.SelectMany(item => item.Value.Select(id => (item.Key, id)))];

    // A person may have typed the name, so capitals don't matter; what is reported is the game's own spelling.
    private static (int Number, string Id) Find(string asked)
    {
        if (int.TryParse(asked, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
        {
            return ItemID.Search.ContainsId(number) ? (number, number.ToString(CultureInfo.InvariantCulture)) : default;
        }
        string? name = ItemID.Search.Names.FirstOrDefault(known =>
            string.Equals(known, asked, StringComparison.OrdinalIgnoreCase)
        );
        return name is null ? default : (ItemID.Search.GetId(name), name);
    }

    // Banks, the trash slot and the other loadouts too, so taking an item back out of one is no gain.
    private static IEnumerable<Item?> Everything(Player player) =>
        [
            .. player.inventory,
            .. player.armor,
            .. player.dye,
            .. player.miscEquips,
            .. player.miscDyes,
            .. player.bank.item,
            .. player.bank2.item,
            .. player.bank3.item,
            .. player.bank4.item,
            .. player.Loadouts.SelectMany(loadout => loadout.Armor.Concat(loadout.Dye)),
            player.trashItem,
        ];
}
