# nyx-plugins-tshock

The plugin Nyx puts on the [TShock](https://github.com/Pryaxis/TShock) servers it runs.

`Nyx.TShock` adds one command to TShock's console, for Nyx to ask what TShock has no command for. It answers only the console, never
a player in game.

| Command | Answer |
| --- | --- |
| `nyx <tag> owners` | `nyx <tag> owner "<account>"` for each account in the `owner` group, then `nyx <tag> owners <count>` |
| `nyx <tag> players` | `nyx <tag> player "<character>" "<account>"` for each player online, with `null` for one not logged in, then `nyx <tag> counts <count tag>` and `nyx <tag> players <count> of <most>` |

Without being asked, it prints `nyx <count tag> online <count> of <most>` once the server is up and whenever either
number changes. It picks the count tag at random each time the server starts, and an answer to `players` hands it to a
Nyx that wasn't listening then.

The tag is 8 to 64 letters and digits that Nyx picks at random for each question, and every line of the answer repeats
it. The console also prints chat as `<name>: <message>`, so a player could name themselves to look like an answer, but
not like one with a tag they never saw. Names are JSON strings. When TShock can't read its accounts the answer is
`nyx <tag> failed <reason>`.

## Build

It needs the .NET 10 SDK, and the .NET 9 runtime for its tests. Every package comes from nuget.org.

```bash
dotnet build Nyx.Plugins.TShock.sln -c Release
dotnet test Nyx.Plugins.TShock.sln -c Release
```

The plugin is `src/Nyx.TShock/bin/Release/net9.0/Nyx.TShock.dll`. TShock loads it from its `ServerPlugins` folder.

## Releases

A merge that raises `Version` in `Directory.Build.props` is released as `v<version>`, with:

- `Nyx.TShock.dll` and its SHA-256 in `Nyx.TShock.dll.sha256`
- `LICENSE`
- `nyx-plugins-tshock-<version>-source.tar.gz`, the source it was built from

## Licence

GPL-3.0-or-later, as TShock is. See [LICENSE](LICENSE).
