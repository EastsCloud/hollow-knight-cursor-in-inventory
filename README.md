# CursorInInventory

空洞骑士物品栏鼠标操作 · 2.0.0

键鼠操作时显示系统光标，使用手柄时自动隐藏。可单独安装，也可作为 [BenchwarpInAtlas](https://github.com/EastsCloud/hollow-knight-benchwarp-in-atlas) 的前置。建议同时更新传送模组，避免旧版在按下鼠标时直接传送。

| 操作 | 效果 |
| --- | --- |
| 左键点击物品栏左右箭头 | 在已解锁的物品、护符、地图和日志页间切换 |
| 点击总览中可见的地图区域 | 放大该区域 |
| 按住左键拖动已放大的地图 | 在原版移动范围内平移 |
| 地图滚轮上 / 下 | 放大指向的区域 / 缩小 |
| 右键 | 放大时缩小地图，其他时候请求关闭物品栏 |
| 点击护符格或上方已装备的护符 | 通过原版流程装备或卸下，仍受长椅、槽位和特殊护符条件限制 |
| 日志页滚轮 | 上下浏览 |

点击在松开时触发，移动超过阈值会取消点击。未列出的原版控件仍使用原有按键。

## 接入其他模组

引用 CursorInInventory.dll。InventoryPointer.Pointer 提供 Visible、Position、LeftPressed 和 InventoryClick。Position 为左上角原点的屏幕像素坐标。InventoryClick 在左键松开且未拖动时调用，返回 true 表示已处理。独立面板显示时可用 SetExtraPanel(true) 临时接管，结束后调用 SetExtraPanel(false)。卸载时取消事件订阅。

## 安装

目标环境为 Windows 版 Hollow Knight 1.5.78.11833，Modding API 77。请先安装兼容的 Modding API。退出游戏后，将 [CursorInInventory.dll](https://github.com/EastsCloud/hollow-knight-cursor-in-inventory/raw/refs/heads/main/CursorInInventory.dll) 放到以下位置，重新启动游戏。

`hollow_knight_Data/Managed/Mods/CursorInInventory/CursorInInventory.dll`

## 编译

在 Windows PowerShell 中进入源码目录，运行下方命令。替换成本机的 Managed 目录。

```powershell
.\build.ps1 -Managed 'D:\Games\Hollow Knight\hollow_knight_Data\Managed'
```

项目只包含模组本身，游戏及依赖程序集请从本机安装目录引用。
