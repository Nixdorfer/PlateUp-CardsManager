# PlateUp-CardsManager

A work-in-progress improved version of **Cards Manager** for PlateUp!: a modal card browser (search, sidebar categories, card grid) and localisation that follows the game language.

**Cards Manager** 的改进版（开发中）：带搜索、分类侧栏和卡片网格的浏览窗口，界面语言跟随游戏。

| | |
|---|---|
| Base of this repo / 本仓库基线 | **Cards Manager Fix** 1.5.5.1-unofficial by ONO ([Steam](https://steamcommunity.com/profiles/76561198180828555)), an unofficial update of the original / 原作的非官方更新版 |
| Base Workshop / 基线 Workshop | https://steamcommunity.com/sharedfiles/filedetails/?id=3795667996 |
| Original mod / 原作 | **Cards Manager** by IcedMilo ([Steam](https://steamcommunity.com/profiles/76561198050366630)) |
| Original Workshop / 原作 Workshop | https://steamcommunity.com/sharedfiles/filedetails/?id=2925956268 |
| Original source / 原作源码 | https://github.com/UrFriendKen/PlateUpCardsManager (no license file / 未附许可证) |

## Changes compared to the original / 相比原作的更新

| Area / 方面 | Status / 状态 |
|---|---|
| Baseline / 基线 | Decompile of Cards Manager Fix; the optional CodelessModInterop lookup now uses reflection so it builds without that library / Cards Manager Fix 的反编译；可选库 CodelessModInterop 改为反射调用，没有它也能编译 |
| Language / 语言 | Base already has a manual English / 简体中文 option. Planned: follow the game language automatically, incl. Traditional Chinese / 基线已有手动的英文/简体中文选项。计划：自动跟随游戏语言（含繁体） |
| Modal browser: Enabled, All, Favourites, Main, Side… / 弹窗浏览器：已启用、全部、收藏、主食、配菜… | Planned / 计划中 |

## Build / 编译

```sh
dotnet build src/CardsManager-Workshop.csproj -c Release
```

`lib/` holds reference-only assemblies (signatures, no code), so it builds anywhere, including CI.
Every push to `main` builds the DLL and publishes it as a GitHub Release (`build-N`); pushing a `v*` tag publishes a release with that name.

`lib/` 中是只含 API 签名、不含代码的引用程序集，所以任何环境（包括 CI）都能编译。每次推送到 `main` 都会自动编译，并以 `build-N` 发布到 Releases；推送 `v*` 标签则以该标签名发布。

## Install / 安装

Download `CardsManager-Workshop.dll` from [Releases](../../releases) and replace the DLL in the mod's Workshop folder
(`steamapps/workshop/content/1599600/3795667996/`), or put it in `PlateUp/Mods/CardsManager/`
and unsubscribe from the Workshop version. Steam may restore the Workshop DLL when that mod updates.

从 [Releases](../../releases) 下载 `CardsManager-Workshop.dll`，替换该 mod 在 Workshop 目录（`steamapps/workshop/content/1599600/3795667996/`）中的 DLL；
或放进 `PlateUp/Mods/CardsManager/`，并取消订阅 Workshop 版。Workshop 版更新时，Steam 可能会把 DLL 还原。

## Credits & disclaimer / 署名与声明

This is an unofficial modification. The original mod and all rights to its code belong to its author(s) listed above.
The baseline commit is a decompile of the Workshop DLL, because no source was published; it is kept so the changes are reviewable.
If you are the original author and want this taken down or merged upstream, please open an issue.

本仓库为非官方修改版。原 mod 及其代码的一切权利归上文所列原作者所有。基线提交是 Workshop DLL 的反编译结果（原作未公开源码），保留它是为了方便查看改动。
原作者如希望下架或合并到原版，请提交 issue。
