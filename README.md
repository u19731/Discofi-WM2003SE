# Discofi for Windows Mobile 2003SE Smartphone

This is an independent native port of [Discofi](https://github.com/gtrxAC/Discofi) for:

- Windows Mobile 2003SE Smartphone
- .NET Compact Framework 1.0
- ARM Pocket PC/Smartphone devices

The original project is MIT licensed. See `LICENSE` and `UPSTREAM.md`.

## Status

This repository contains an initial native REST client MVP:

- Token login
- Password login endpoint
- Guild and direct-message channel lists
- Message loading and polling
- Sending messages
- Editing and deleting messages
- Proxy settings for `tlsp.goldfishdev.net`
- Token and proxy settings saved beside the executable

The implementation intentionally does not use Discord Gateway, WebSockets, modern C# features, or .NET CF 2.0+ APIs.

## Required tlsp setup

The app sends HTTP to the local proxy and adds the required remote `Host` header.

The default proxy endpoint is:

```text
http://127.0.0.1:80
```

Configure `tlsp` to terminate Discord HTTPS remotely and map HTTP traffic to the appropriate remote host. A typical API setup should cover:

- `discord.com`
- `cdn.discordapp.com`
- `media.discordapp.net`

The proxy must support HTTP methods and JSON bodies. The application is deliberately transport-neutral: it does not perform TLS itself.

Example expected client request:

```text
POST /api/v9/channels/CHANNEL_ID/messages HTTP/1.1
Host: discord.com
Authorization: <token>
Content-Type: application/json
```

## Building

Open `DiscofiWM2003.csproj` in Visual Studio 2003 with the .NET Compact Framework 1.0 developer tools. The GitHub Actions workflow downloads and installs the Smartphone 2003 SDK, but that SDK does not include the CF 1.0 compiler reference assemblies; a build runner also needs the .NET CF 1.0 developer SDK/Visual Studio .NET 2003 toolchain.

Once those developer tools are available to the runner, push a `v*` tag to build and publish a GitHub release containing the EXE. A manual workflow run can also publish a release when a `release_tag` is provided.

The project is configured as a WinExe targeting:

- `Microsoft Pocket PC 2003/Windows Mobile 2003SE`
- `.NET Compact Framework 1.0` (runtime version 1.0.4292.00)
- No JSR APIs

Recommended build name: `Discofi.exe`.

## Security

Discord tokens grant account access. The app stores the token as plaintext in `token.txt` beside the executable because isolated storage is not used. Protect the device and do not share or back up this file insecurely.

Do not commit tokens or proxy credentials.

## Limitations

- Password login with MFA is not supported in the MVP.
- Discord Gateway features are unavailable: typing indicators and live push updates require polling.
- Attachments, embeds, reactions, voice, and threads are not implemented.
- The native UI uses keyboard/d-pad-friendly forms and is not a pixel-perfect reconstruction of Discofi.
