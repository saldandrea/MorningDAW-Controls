# MorningDAW Controls

An independent macOS plugin for controlling MorningDAW with the Logitech MX Creative Console.

## Actions

| Control | Action |
| --- | --- |
| Keypad | Play / Stop, Loop, Song Start, Arrangement, Piano Roll, Clip Editor, Mixer, Fit Song |
| Dialpad dial | Move the playhead |
| Dialpad roller | Zoom the timeline |

The default profiles include action icons. The Loop button toggles looping with Shift+L. Its icon is static.

## Installation

Use macOS with MorningDAW, Logitech Options+ and Logi Plugin Service 6.4 or newer. Open the `.lplug4` package and select the MorningDAW profile in Options+. Enable application-based profile switching to activate it when MorningDAW comes to the foreground. The plugin uses macOS keyboard events through the Logi Plugin Service, which needs Accessibility permission.

## Build from source

Install the .NET 10 SDK and the Logitech packaging tool.

```sh
dotnet tool install --global LogiPluginTool --version 6.4.2.3599
dotnet build src/MorningDawControlsPlugin.csproj -c Release
mkdir -p dist/package/bin
cp -R package/. dist/package/
cp src/bin/Release/net10.0/MorningDawControlsPlugin.dll dist/package/bin/
logiplugintool pack dist/package dist/MorningDAW-Controls.lplug4
logiplugintool verify dist/MorningDAW-Controls.lplug4
```

[Logi Actions SDK](https://logitech.github.io/actions-sdk-docs/) · [MorningDAW manual](https://edu.morningdewmedia.com/pages/morningdaw/manual/)
