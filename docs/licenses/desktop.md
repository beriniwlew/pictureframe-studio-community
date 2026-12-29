# Desktop dependency notices

PictureFrame Studio's Apache 2.0 license covers original project materials.
Retain the following notices for the separately licensed components.

| Component | Attribution and source |
|---|---|
| Avalonia 11.3.24 | [MIT license](avalonia.txt) from the [package source revision](https://github.com/AvaloniaUI/Avalonia/blob/33b76110c35c1e5843fecb309f56f995bd4b0c14/licence.md). Package metadata credits The AvaloniaUI Project, 2013–2026. |
| Inter typeface embedded in Avalonia.Fonts.Inter | [SIL Open Font License](inter.txt) from [Inter 3.19](https://github.com/rsms/inter/blob/v3.19/LICENSE.txt). Copyright 2020 The Inter Project Authors. |
| MicroCom.Runtime 0.11.0 | [MIT license](microcom.txt) from [MicroCom](https://github.com/kekekeks/MicroCom/blob/master/LICENSE). |
| Tmds.DBus.Protocol 0.21.3 | [MIT license](dbus.txt) from the [package source revision](https://github.com/tmds/Tmds.DBus/blob/8cb04f66c330b64244e996ff68f685f27f7381a0/COPYING). |

The desktop packager collects additional notices from the installed
SkiaSharp, HarfBuzzSharp, SQLite, Windows ANGLE (on Windows) and Microsoft packages and the ReportLab
Vera font directory. The resulting package also includes .NET runtime
notices, [storage notices](job-storage.md) and [companion notices](guide.md).
Recheck versions, dependencies, fonts and runtime-specific notices before
shipping on another platform or updating the lock files.
