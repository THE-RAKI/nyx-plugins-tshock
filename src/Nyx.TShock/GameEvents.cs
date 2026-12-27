using System.Diagnostics;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.Hooks;
using TShockServer = TShockAPI.TShock;

namespace Nyx.TShock;

// Everything here but Watch runs on the game's own thread.
internal sealed class GameEvents(TerrariaPlugin plugin, Action<PluginEvent> print) : IDisposable
{
    private const int AfterTShock = int.MinValue;

    private static readonly TimeSpan LookEvery = TimeSpan.FromSeconds(1);

    // The colour Player.KillMe announces a death in, and nothing else in the game uses.
    private static readonly Color DeathColour = new(225, 25, 25);

    private readonly Dictionary<int, Visitor> _visitors = [];

    private volatile WatchedItems _watched = new([]);

    private TSPlayer? _dying;

    private long _looked;

    public void Start()
    {
        ServerApi.Hooks.NetGreetPlayer.Register(plugin, Joined, AfterTShock);
        ServerApi.Hooks.ServerLeave.Register(plugin, Left, AfterTShock);
        ServerApi.Hooks.ServerBroadcast.Register(plugin, Announced, AfterTShock);
        ServerApi.Hooks.GameUpdate.Register(plugin, LookAtItems);
        PlayerHooks.PlayerChat += Chatted;
        PlayerHooks.PlayerPostLogin += LoggedIn;
        // First and even when handled, since TShock turns a death it doubts into a plain one, which it announces.
        GetDataHandlers.KillMe.Register(Dying, HandlerPriority.Highest, gethandled: true);
        HookEvents.Terraria.NPC.DoDeathEvents_CelebrateBossDeath += BossDefeated;
    }

    public void Dispose()
    {
        ServerApi.Hooks.NetGreetPlayer.Deregister(plugin, Joined);
        ServerApi.Hooks.ServerLeave.Deregister(plugin, Left);
        ServerApi.Hooks.ServerBroadcast.Deregister(plugin, Announced);
        ServerApi.Hooks.GameUpdate.Deregister(plugin, LookAtItems);
        PlayerHooks.PlayerChat -= Chatted;
        PlayerHooks.PlayerPostLogin -= LoggedIn;
        GetDataHandlers.KillMe.UnRegister(Dying);
        HookEvents.Terraria.NPC.DoDeathEvents_CelebrateBossDeath -= BossDefeated;
    }

    // An unchanged list keeps what each player was seen with, so sending it again loses no gain.
    public int Watch(IEnumerable<string> items)
    {
        WatchedItems watched = new(items);
        if (!watched.Same(_watched))
        {
            _watched = watched;
        }
        return watched.Count;
    }

    // TShock doesn't announce these players either.
    private void Joined(GreetPlayerEventArgs args)
    {
        if (TShockServer.Players[args.Who] is { SilentJoinInProgress: false, FinishedHandshake: true } player)
        {
            Visitor visitor = new(player);
            _visitors[args.Who] = visitor;
            print(new PluginEvent("player-joined") { Player = visitor.Name, Account = visitor.Account });
        }
    }

    private void Left(LeaveEventArgs args)
    {
        if (_visitors.Remove(args.Who, out Visitor? visitor))
        {
            print(new PluginEvent("player-left") { Player = visitor.Name, Account = visitor.Account });
        }
    }

    private void Chatted(PlayerChatEventArgs args)
    {
        if (!args.Handled)
        {
            print(
                new PluginEvent("chat")
                {
                    Player = args.Player.Name,
                    Account = AccountOf(args.Player),
                    Detail = args.RawText,
                }
            );
        }
    }

    private void Dying(object? sender, GetDataHandlers.KillMeEventArgs args) => _dying = args.Player;

    // The game words a death as it announces it, by chance, so only the announcement has the words players saw.
    private void Announced(ServerBroadcastEventArgs args)
    {
        if (_dying is { TPlayer.dead: true } player && args.Color == DeathColour)
        {
            _dying = null;
            print(
                new PluginEvent("player-death")
                {
                    Player = player.Name,
                    Account = AccountOf(player),
                    Detail = args.Message.ToString(),
                }
            );
        }
    }

    private void BossDefeated(NPC boss, HookEvents.Terraria.NPC.DoDeathEvents_CelebrateBossDeathEventArgs args)
    {
        // The two the game announces by a name that isn't the creature's.
        (string id, string name) = boss.type switch
        {
            NPCID.Retinazer or NPCID.Spazmatism => ("TheTwins", Language("Enemies.TheTwins")),
            NPCID.MoonLordCore => ("MoonLord", Language("Enemies.MoonLord")),
            NPCID.EaterofWorldsHead or NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail => (
                "EaterofWorldsHead",
                Lang.GetNPCNameValue(NPCID.EaterofWorldsHead)
            ),
            int type => (NPCID.Search.GetName(type), Lang.GetNPCNameValue(type)),
        };
        print(
            new PluginEvent("boss-defeated")
            {
                Detail = name,
                Item = id,
                Name = name,
            }
        );
    }

    private static string Language(string key) => Terraria.Localization.Language.GetTextValue(key);

    // On a server that keeps characters, logging in swaps in the account's own items, which aren't a gain.
    private void LoggedIn(PlayerPostLoginEventArgs args)
    {
        if (_visitors.TryGetValue(args.Player.Index, out Visitor? visitor))
        {
            visitor.Gains = null;
        }
    }

    private void LookAtItems(EventArgs args)
    {
        WatchedItems watched = _watched;
        if (watched.Count == 0 || Stopwatch.GetElapsedTime(_looked) < LookEvery)
        {
            return;
        }
        _looked = Stopwatch.GetTimestamp();
        foreach ((int who, Visitor visitor) in _visitors)
        {
            Dictionary<int, int> held = watched.HeldBy(Main.player[who]);
            if (visitor.Gains is null || visitor.Watched != watched)
            {
                visitor.Gains = new ItemGains(held);
                visitor.Watched = watched;
                continue;
            }
            foreach (
                (string id, int item, int count) in visitor
                    .Gains.Look(held)
                    .SelectMany(gain => watched.IdsOf(gain.Item).Select(id => (id, gain.Item, gain.Count)))
            )
            {
                print(
                    new PluginEvent("player-item")
                    {
                        Player = visitor.Name,
                        Account = visitor.Account,
                        Item = id,
                        Name = Lang.GetItemNameValue(item),
                        Count = count,
                    }
                );
            }
        }
    }

    private static string? AccountOf(TSPlayer player) => player.IsLoggedIn ? player.Account?.Name : null;

    // TShock forgets a player before anyone hears they left, but leaves them logged in.
    private sealed class Visitor(TSPlayer player)
    {
        public string Name { get; } = player.Name;

        public string? Account => AccountOf(player);

        public WatchedItems? Watched { get; set; }

        public ItemGains? Gains { get; set; }
    }
}
