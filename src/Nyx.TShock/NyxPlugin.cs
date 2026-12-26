using System.Security.Cryptography;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using TShockServer = TShockAPI.TShock;

namespace Nyx.TShock;

[ApiVersion(2, 1)]
public sealed class NyxPlugin(Main game) : TerrariaPlugin(game)
{
    private const string OwnerGroup = "owner";

    private static readonly TimeSpan CountEvery = TimeSpan.FromSeconds(1);

    private readonly string _countTag = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    private Command? _command;

    private GameEvents? _events;

    private Timer? _counting;

    private (int Count, int Most)? _counted;

    public override string Name => "Nyx";

    public override string Author => "Nyx";

    public override string Description =>
        "Tells Nyx the server's owner accounts, who is online, who is logged in as whom and what happens in the game.";

    public override Version Version => typeof(NyxPlugin).Assembly.GetName().Version!;

    public override void Initialize()
    {
        _command = new Command("nyx.query", Answer, "nyx")
        {
            DoLog = false,
            HelpText =
                "Answers Nyx on the server's console: nyx <tag> owners, nyx <tag> players, nyx <tag> watch <items>.",
        };
        Commands.ChatCommands.Add(_command);
        ServerApi.Hooks.GamePostInitialize.Register(this, StartCounting);
        _events = new GameEvents(this, happened => Console.WriteLine(happened.Line(_countTag)));
        _events.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ServerApi.Hooks.GamePostInitialize.Deregister(this, StartCounting);
            _counting?.Dispose();
            _events?.Dispose();
            if (_command is not null)
            {
                Commands.ChatCommands.Remove(_command);
            }
        }
        base.Dispose(disposing);
    }

    // A timer, since Terraria stops updating the game when its last player leaves.
    private void StartCounting(EventArgs args)
    {
        PrintCount();
        _counting = new Timer(_ => PrintCount(), null, CountEvery, CountEvery);
    }

    private void PrintCount()
    {
        (int Count, int Most) now = (TShockServer.Players.Count(IsOnline), TShockServer.Config.Settings.MaxSlots);
        if (now != _counted)
        {
            _counted = now;
            Console.WriteLine(Answers.Online(_countTag, now.Count, now.Most));
        }
    }

    private static bool IsOnline(TSPlayer? player) => player is { Active: true };

    private void Answer(CommandArgs args)
    {
        // A superadmin in game passes every permission, but account names are for the console alone.
        if (args.Player is not TSServerPlayer)
        {
            args.Player.SendErrorMessage("Only the server's console can use this command.");
            return;
        }

        IEnumerable<string> lines = args.Parameters switch
        {
            [string tag, "owners"] when Answers.IsTag(tag) => Owners(tag),
            [string tag, "players"] when Answers.IsTag(tag) => Players(tag),
            [string tag, "watch", .. var items] when Answers.IsTag(tag) => Answers.Watching(
                tag,
                _countTag,
                _events!.Watch(items)
            ),
            _ => ["Usage: nyx <tag> owners, nyx <tag> players, nyx <tag> watch <items>"],
        };
        foreach (string line in lines)
        {
            // TShock's own console messages read [c/ff0000:text] in a name as a colour.
            Console.WriteLine(line);
        }
    }

    private static IEnumerable<string> Owners(string tag) =>
        // Null when TShock couldn't read its database, which it logs.
        TShockServer.UserAccounts.GetUserAccounts()
            is { } accounts
            ? Answers.Owners(tag, accounts.Where(a => a.Group == OwnerGroup).Select(a => a.Name))
            : [Answers.Failed(tag, "TShock couldn't read its accounts.")];

    private IEnumerable<string> Players(string tag) =>
        Answers.Players(
            tag,
            _countTag,
            TShockServer
                .Players.Where(IsOnline)
                .Select(p => new OnlinePlayer(p.Name, p.IsLoggedIn ? p.Account?.Name : null)),
            TShockServer.Config.Settings.MaxSlots
        );
}
