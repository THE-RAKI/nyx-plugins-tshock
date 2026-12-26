using Terraria;
using Terraria.ID;

namespace Nyx.TShock;

// The items Nyx asked for, by their number in the game.
internal sealed class WatchedItems(IEnumerable<string> names)
{
    // A person typed them, so capitals don't matter; what is reported is the game's own spelling.
    private readonly Dictionary<int, string> _names = ItemID
        .Search.Names.Intersect(names, StringComparer.OrdinalIgnoreCase)
        .Select(name => (Id: ItemID.Search.GetId(name), Name: name))
        .Where(item => item.Id > 0)
        .DistinctBy(item => item.Id)
        .ToDictionary(item => item.Id, item => item.Name);

    public int Count => _names.Count;

    public string NameOf(int item) => _names[item];

    public bool Same(WatchedItems other) => _names.Keys.ToHashSet().SetEquals(other._names.Keys);

    public Dictionary<int, int> HeldBy(Player player)
    {
        Dictionary<int, int> held = _names.Keys.ToDictionary(item => item, _ => 0);
        foreach (Item? item in Everything(player))
        {
            if (item is { stack: > 0 } && held.TryGetValue(item.type, out int count))
            {
                held[item.type] = count + item.stack;
            }
        }
        return held;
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
