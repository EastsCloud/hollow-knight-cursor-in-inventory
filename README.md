# CursorInInventory

空洞骑士物品栏光标 · 1.0.0

在物品栏、护符、日志和地图页使用键鼠时显示系统光标。使用手柄时隐藏，移动鼠标或使用键盘即可切回。关闭物品栏后交回游戏管理。

通过 Modding API 的 CursorHook 控制光标，避免与游戏逐帧争夺可见性。为 [BenchAtlasPad](https://github.com/EastsCloud/hollow-knight-benchwarp-in-atlas) 提供统一的鼠标位置与左键事件。原版没有鼠标交互的格子仍沿用原有操作。

## 接入其他模组

引用 CursorInInventory.dll，在 InventoryPointer.Pointer 上读取 Visible、Position 和 LeftPressed。Position 使用屏幕左上角为原点，单位为像素。LeftPressed 只在按下当帧生效。调用 SetExtraPanel(true) 可在独立面板中启用同一光标，面板关闭时调用 SetExtraPanel(false)。

## 安装

目标环境为 Windows 版 Hollow Knight 1.5.78.11833，Modding API 77。请先安装兼容的 Modding API。退出游戏后，将 [CursorInInventory.dll](https://github.com/EastsCloud/hollow-knight-cursor-in-inventory/raw/refs/heads/main/CursorInInventory.dll) 放到以下位置，重新启动游戏。

`hollow_knight_Data/Managed/Mods/CursorInInventory/CursorInInventory.dll`

## 编译

在 Windows PowerShell 中进入源码目录，运行下方命令。替换成本机的 Managed 目录。

```powershell
.\build.ps1 -Managed 'D:\Games\Hollow Knight\hollow_knight_Data\Managed'
```

项目只包含模组本身，游戏及依赖程序集请从本机安装目录引用。
