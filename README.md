# JET · 群岛空战

一款方块风格的第三人称空战原型。两支三人小队在十座岛屿之间争夺制空权，20 分钟后按阵营得分决胜。支持单人对战人机和局域网联机。

![群岛上空的紫色升级球和金色积分球光柱](Docs/Archipelago.png)

## 运行与构建

1. 用 Unity Hub 添加仓库根目录，选择 Unity 2022.3.62f3c1，安装 Windows 构建支持。
2. 打开 `Assets/Scenes/Sortie.unity`，点击 Play。可以游客身份开始，或在设置里创建本机账号。
3. 在 Build Settings 中选择 Windows x86_64，确认只勾选 Sortie 场景，构建至 Builds/Sortie/jet.exe。
4. 局域网玩家使用同一版本，房主在大厅生成一次性邀请码。详见[玩法与操作说明](Docs/Controls.txt)。

## 项目结构

- Assets/Flight 为飞行、空战、地勤、联机和界面逻辑，Resources 包含着色器和教程插图。
- Assets/Editor 为工程生成与测试工具。BuildMatch.Build 会从 Fleet 场景重新生成 Sortie，如有手工场景修改请先提交。
- ArtSource 为 Blender 源文件和生成脚本。已导出的模型在 Assets 中，运行游戏无需重新导出。部分美术和测试脚本使用原开发机的 D 盘路径，运行这些工具前请按本机环境调整。

账号和偏好仅保存在本机。仓库不包含个人存档、Unity 缓存或已打包的程序。
