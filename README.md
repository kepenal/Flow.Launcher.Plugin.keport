# keport

**English** | [Türkçe](README.tr.md)

A [Flow Launcher](https://www.flowlauncher.com/) plugin that checks whether ports are open, using [portchecker.io](https://portchecker.io) or your own [self-hosted copy](https://github.com/dsgnr/portchecker.io). Keyword: `kp`.

## Usage

| You type | You get |
|---|---|
| `kp example.com 443` | one port |
| `kp example.com 80 443` or `80,443` | several ports |
| `kp example.com 8000-8010` | a range |
| `kp example.com:22` | host:port form |
| `kp example.com` | common ports |

The query is sent about half a second after you stop typing. Enter copies a row; the first row copies everything. At most 100 ports per query.

## Settings

Language (English, Türkçe, Auto), server address (default `https://portchecker.io`) and the ports checked when none are typed.

## Good to know

- Checks are made from the server, not from your PC.
- portchecker.io rejects private network addresses such as `192.168.x.x`.
- "Closed" means the server could not connect; a firewall block looks the same.

## Build from source

Needs the .NET 9 SDK.

```powershell
dotnet test csharp/Keport.Tests
```

```powershell
dotnet publish csharp/Keport -c Release -o publish
```

Close Flow Launcher, copy the contents of `publish` to `%APPDATA%\FlowLauncher\Plugins\keport` and start it again.
