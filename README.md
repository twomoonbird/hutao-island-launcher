# Hutao Island Launcher

把 [Snap Hutao Remastered（胡桃工具箱）](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered)的「注入启动」功能拆出来的独立启动器。只有一个 exe，不需要安装 .NET，启动游戏时也不需要打开胡桃。

> [!WARNING]
> 本程序会向游戏进程注入模块，**可能导致账号被处罚**，风险与在胡桃中使用注入相同。请自行判断并承担后果。
>
> 这是非官方项目，与米哈游、DGP Studio、Snap Hutao Remastering Project 均无关联。

![主界面](docs/main-dark.png)

## 使用前提

- Windows 10 / 11 x64，需要管理员权限
- 本机有与游戏版本对应的注入模块。本项目**不附带**这些文件，请先安装胡桃，并在其中成功使用过一次注入启动

## 使用方法

1. 按[从源码构建](#从源码构建)生成本分支的 `artifacts/HutaoIslandLauncher.exe`。原版 v0.1.0 源码包含 UID 标识上传逻辑，请勿用原版发布的 exe 替代。
2. 退出原神，双击运行并同意管理员授权。exe 没有代码签名，SmartScreen 可能会提示「未知发布者」。
3. 程序会自动查找游戏，并从本机的胡桃导入模块。找不到时，用「选择游戏」和「导入模块」手动指定。
4. 调整选项，点击「启动游戏」。

游戏运行期间请保持启动器打开。修改选项会实时生效，「使用触摸输入」、启动参数和 BetterGI 联动除外，它们在下次启动游戏时生效。不要同时用胡桃和本程序启动游戏。

### 自动启动 BetterGI（可选）

在窗口底部的「BetterGI 联动」中打开「启动游戏时自动启动 BetterGI（BGI）」。此选项默认关闭，开关和路径会自动保存。

- 已在系统中注册 BetterGI 协议时，将路径留空，启动器会打开 `bettergi://start`。
- 也可以点击「浏览…」选择已安装的 BetterGI 程序，或填写完整的 `.exe` 路径，不加引号或参数。清空路径即可恢复协议方式。启动器具有管理员权限，请仅使用可信的程序和协议处理器。

点击「启动游戏」后，启动器会在模块就绪后等待游戏主窗口，最多等待两分钟，每次新启动只尝试一次。重新连接不会触发联动。超时或启动失败时请查看底部状态提示，游戏会继续运行。退出游戏不会自动关闭 BetterGI。

## 功能

| 分类 | 选项 |
|---|---|
| 帧率与视野 | 解锁帧率、后台限帧、调整视野 |
| 画面 | 移除迷雾、反角色虚化、移除水下马赛克、隐藏草地、移除元素爆发镜头特写、移除战斗伤害跳字 |
| 行为 | 关闭地图横幅、移除队伍配置进度条、移除调整时间动画、触摸输入、手柄热切换、凯瑟琳重定向、重定向合成、合成台快捷键、秘境中打开地图、旧版派蒙菜单、显示派蒙 |
| 秘境奖励 | 选择可用的树脂种类 |
| 启动参数 | 全屏、无边框、分辨率、附加参数 |
| BetterGI 联动 | 自动启动、程序路径 |

不包含切换服务器、切换账号、HDR 和插件，也不包含胡桃仅对开发者开放的「隐藏玩家信息」和「移除对话跳过冷却」。

<details>
<summary>更多截图</summary>

![行为选项](docs/behavior-dark.png)
![树脂与启动参数](docs/launch-dark.png)
![浅色主题](docs/main-light.png)

</details>

## 常见问题

**提示「缺少适配此版本的注入模块」**

每个游戏版本都需要对应的 `UnlockerIsland_{版本}.dll`。游戏更新后，先等胡桃更新模块，再重新打开本程序；也可以点击「导入模块」，选择包含模块文件的文件夹。截至 2026-12-24，上游存放模块的仓库需要登录才能访问，因此本程序不提供在线下载。

**启动器会上传 UID 吗？**

本分支已移除远程账户检查。启动游戏、重新连接或切换账号时，启动器都不会上传 UID 或由其转换得到的标识，也不会因远程账户检查结果关闭游戏。共享内存仍保留 UID 字段，以兼容注入模块。

此改动只涉及启动器。游戏、胡桃的 `FullTrust.exe` 和 `UnlockerIsland` 注入模块仍可能自行联网。

**文件保存在哪里？**

设置和导入的模块保存在 `%LocalAppData%\HutaoIslandLauncher`，单文件运行时的解压缓存位于 `%TEMP%\.net\HutaoIslandLauncher`。删除 exe 和这两个文件夹即可完全卸载。

## 工作原理

1. 创建共享内存，写入选项。
2. 启动胡桃的 `FullTrust.exe`，通过命名管道让它以挂起状态创建游戏进程、加载 `UnlockerIsland` 模块，再恢复运行。
3. 游戏运行期间持续同步选项，并检查模块状态；模块异常时关闭游戏。

导入和每次启动时都会验证两个文件的数字签名，证书链必须指向 Snap Hutao Remastering Project 的根证书，否则拒绝加载。

## 从源码构建

需要 .NET 11 SDK：

```powershell
dotnet publish src/HutaoIslandLauncher -c Release -o artifacts
```

`src/HutaoIslandLauncher/Upstream` 中的文件原样取自上游提交 [`115687143`](https://github.com/SnapHutaoRemasteringProject/Snap.Hutao.Remastered/commit/115687143)。其中的共享内存布局和管道协议必须与注入模块一致，请不要单独修改。

## 许可证

[MIT](LICENSE)。第三方组件见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
