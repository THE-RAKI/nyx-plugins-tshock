# nyx-plugins-tshock — conventions for Claude Code

- **Everything here is written to be public**, history included: no secrets, no private email and nothing about the rest
  of Nyx.
- **GPL-3.0-or-later, as TShock is.** Nothing here may reference a private package, so it builds from nuget.org alone.
- **Never push a tag, and never replace a released file:** Nyx pins each release by its SHA-256. A change to the plugin
  raises `Version` in `Directory.Build.props`, and the merge releases it.
- **Workflows run only on GitHub's own runners.** On a self-hosted one, anyone's pull request would run on it.
- **Format with CSharpier** (`dotnet csharpier format .`) and keep Release builds free of warnings.
- **Comments are the exception**: only a non-obvious why, in a line.
