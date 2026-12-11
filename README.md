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

## Building on Windows XP

The following instructions describe a **local Visual Studio .NET 2003 build** on Windows XP. Use Windows XP SP3, preferably 32-bit, with an administrator account. The Visual Studio discs linked below are archival copies, not a current Microsoft download; use them only if you have a valid license. No product key is included in this repository.

### Downloads

1. **Visual Studio .NET 2003 Professional**, Disc 1 and Disc 2:
   - [Disc 1 ISO](https://archive.org/download/microsoft-visual-studio-.-net-2003-professional-disc-1/Microsoft%20Visual%20Studio%20.NET%202003%20Professional%20-%20Disc%201.iso)
   - [Disc 2 ISO](https://archive.org/download/microsoft-visual-studio-.-net-2003-professional-disc-2/Microsoft%20Visual%20Studio%20.NET%202003%20Professional%20-%20Disc%202.iso)
2. **Windows Mobile 2003 Smartphone SDK**:
   - [en_smartphone_2003_sdk.msi](https://archive.org/download/WindowsMobileSDK/en_smartphone_2003_sdk.msi)
3. **This project's source**:
   - [Download the current source as a ZIP](https://github.com/u19731/Discofi-WM2003SE/archive/refs/heads/main.zip)

The [archived .NET Compact Framework 1.0 SP3 Developer package](https://web.archive.org/web/20050405000000id_/https://download.microsoft.com/download/0/6/b/06bda444-5926-4bf6-8ed1-62a644f18bbe/Microsoft%20.NET%20Compact%20Framework%20Developer.exe) is **not a compiler or SDK**. It contains device runtime CABs only, so it is not required to compile this project. The phone already has .NET CF 1.0.4292.00; do not install a different runtime on it unless you intend to update the phone's runtime.

### Install the development tools

1. Download both Visual Studio ISO files above, or use your original Visual Studio .NET 2003 discs. If using ISO files, burn them to discs or open them with an ISO-mounting tool that you already trust. Keep both discs available during setup.
2. Start `setup.exe` from Disc 1. Install **Visual C# .NET** and the Visual Studio .NET 2003 Smart Device / Compact Framework development components if the installer offers them. Follow any prompts for Disc 2 and for the .NET Framework 1.1 components included with Visual Studio. Restart Windows if setup requests it.
3. Install the Smartphone SDK **after** Visual Studio. Run `en_smartphone_2003_sdk.msi`, accept the license, and keep the default installation options unless you have a reason to change them. The SDK adds the Windows Mobile 2003 Smartphone platform and its device tools to Visual Studio. This MSI is the native Smartphone platform SDK; by itself it does not provide the .NET Compact Framework compiler references.
4. Confirm the Compact Framework developer tools are present. On a default 32-bit installation, look under:

   ```text
   C:\Program Files\Microsoft Visual Studio .NET 2003\CompactFrameworkSDK
   C:\Program Files\Microsoft.NET\SDK\CompactFramework
   ```

   The installed reference-assembly directory should contain `mscorlib.dll`, `System.dll`, `System.Drawing.dll`, and `System.Windows.Forms.dll`. If those files are absent, Visual Studio's CF 1.0 / Smart Device development component was not installed; rerun Visual Studio setup and add it. The SP3 runtime redistributable above is not a substitute.

### Build `Discofi.exe`

1. Extract the source ZIP into a writable folder, for example:

   ```text
   C:\src\Discofi-WM2003SE
   ```

   Avoid building directly from inside the ZIP or from a read-only folder.
2. Open `DiscofiWM2003.sln` in Visual Studio .NET 2003.
3. In **Build > Configuration Manager**, select the `Release` configuration. The project is set up for a Smartphone/Compact Framework 1.0 WinExe.
4. Select **Build > Build Solution** (or press **Ctrl+Shift+B**). Check the Output window for a successful build and resolve any missing-reference errors before continuing.
5. Find the executable in the project output folder:

   ```text
   C:\src\Discofi-WM2003SE\bin\Release\Discofi.exe
   ```

   If you built `Debug`, look under `bin\Debug` instead. This project produces an EXE, not a CAB installer.
6. Copy `Discofi.exe` to the phone using ActiveSync or a storage card. Configure the `tlsp` proxy on the phone before attempting Discord requests.

The project targets Windows Mobile 2003SE Smartphone and .NET Compact Framework 1.0 (runtime `1.0.4292.00`). These instructions have not yet been verified on a Windows XP / Visual Studio .NET 2003 machine.

### GitHub Actions build

The repository's GitHub Actions workflow is **not intended to run on Windows XP**. It requires an online self-hosted x64 Windows runner labeled `self-hosted`, `windows`, and `x64`, with Visual Studio .NET 2003 and its CF 1.0 developer tools already installed. Once configured, run **Build Windows Mobile 2003SE** manually or push a `v*` tag. The workflow does not use or store a Visual Studio product key.

## Security

Discord tokens grant account access. The app stores the token as plaintext in `token.txt` beside the executable because isolated storage is not used. Protect the device and do not share or back up this file insecurely.

Do not commit tokens or proxy credentials.

## Limitations

- Password login with MFA is not supported in the MVP.
- Discord Gateway features are unavailable: typing indicators and live push updates require polling.
- Attachments, embeds, reactions, voice, and threads are not implemented.
- The native UI uses keyboard/d-pad-friendly forms and is not a pixel-perfect reconstruction of Discofi.
