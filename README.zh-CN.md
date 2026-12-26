# GoghPetChat

> 让 gogh 的桌宠也看得到大家在做什么。
> 头上显示任务、点一下就能改，室友的任务也一目了然。

[![Latest Release](https://img.shields.io/github/v/release/TheFool77777/GoghPetChat?display_name=tag&style=flat-square)](https://github.com/TheFool77777/GoghPetChat/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/TheFool77777/GoghPetChat/total?style=flat-square)](https://github.com/TheFool77777/GoghPetChat/releases)
[![License](https://img.shields.io/badge/license-MIT-6f42c1?style=flat-square)](LICENSE)

**[立即下载 ZIP](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.zip)　·　[查看完整下载页](https://github.com/TheFool77777/GoghPetChat/releases/latest)**

![GoghPetChat 使用画面](docs/cover.png)

上图就是这个模组的效果：桌宠模式下，自己和室友头上都会显示当前的任务。

[繁體中文](README.md) · [简体中文](README.zh-CN.md) · [English](README.en.md) · [日本語](README.ja.md)

## 这是什么？

GoghPetChat 是给 gogh **桌宠模式** 用的小模组。原本只有在房间里才看得到的任务（MyMission），现在桌宠模式也看得到、也改得了。

安装很简单：装好 MelonLoader，把 `GoghPetChat.dll` 放进 `Mods`，再打开游戏。

## 功能

### 头上任务对话框

- 自己头上显示当前的任务。
- 室友头上显示任务和昵称，专注中的人会带火焰图标。
- 室友很多时会自动分排排列，不会叠在一起；单独拖出来的室友，对话框会跟着他。
- 鼠标移到室友身上，他的对话框会亮金框，方便对照是谁。

![室友的任务对话框](docs/roommates.png)

### 直接修改自己的任务

- 鼠标移到自己头上的对话框会亮金框，**点一下**就会原地变成输入框。
- 也可以点工具栏最右边新增的 **云朵按钮**。
- 按 Enter、点工具栏的对勾，或点其他地方就会保存；按 Esc 取消。
- 改好的任务会同步到房间，室友也看得到。

![点自己的对话框直接修改](docs/edit.png)

### 修正：桌宠在屏幕底部时工具栏被挡住

原本桌宠站在屏幕最下面（或任务栏上）时，下方的工具栏会跑到屏幕外或被任务栏挡住。现在空间不够时，工具栏会自动移到头上。

![工具栏自动移到头上](docs/toolbar-flip.png)

### 修正：切换桌宠后，室友沉到屏幕最下面

原本切换到桌宠模式时，室友那一排有时会沉到屏幕下方，连六点把手都找不到，没办法拉回来。现在室友会站在任务栏上方，六点把手也会留在看得到的地方。

### 不影响原本的操作

- 室友那排的六点拖动把手、隐藏室友的 ✕ 按钮会保持在最上层，不会被对话框挡住（见上方室友截图）。
- 对话框的点击优先级比游戏本身低：只要那个位置有游戏的东西（角色、工具栏、按钮），一律由游戏先处理，拖动角色不受影响。

## 安装方式

### 第 1 步：安装 MelonLoader

1. 打开 [MelonLoader Installer 官方下载页](https://github.com/LavaGang/MelonLoader.Installer/releases)。
2. 下载安装器并打开。
3. 在安装器里选择 gogh 的 `gogh.exe`。
4. 版本选 **MelonLoader 0.7.3**，点击 **Install**。

### 第 2 步：启动一次游戏

从 Steam 打开 gogh，看到游戏主画面后关闭游戏。

这一步会自动创建 `Mods` 文件夹。

### 第 3 步：放入 DLL

1. 到 [GoghPetChat Releases](https://github.com/TheFool77777/GoghPetChat/releases/latest) 下载 `GoghPetChat.zip`。
2. 解压 ZIP。
3. 把里面的 `GoghPetChat.dll` 放进 gogh 文件夹的 `Mods`。
4. 再次打开游戏，完成。

游戏文件夹通常可以从 Steam 找到：

**库 → 右键 gogh → 管理 → 浏览本地文件**

放好之后，文件位置会是：

```text
gogh 文件夹\Mods\GoghPetChat.dll
```

## 使用方式

1. 在房间里切换到桌宠模式。
2. 设置了任务的话，自己头上就会出现对话框。
3. 点对话框，或把鼠标移到桌宠上、点工具栏的云朵按钮，就能修改任务。

## 下载

- [下载最新 ZIP](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.zip)
- [下载 DLL](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.dll)
- [MelonLoader Installer 官方下载](https://github.com/LavaGang/MelonLoader.Installer/releases)

## 确认成功

进入桌宠模式后，工具栏最右边多了一个云朵按钮，就代表成功。

也可以在 `MelonLoader\Logs` 里搜索：

```text
GoghPetChat v1.0.1 by yakou loaded
```

## 常见问题

### 找不到 Mods 文件夹

先用 MelonLoader 打开一次游戏，看到主画面后关闭，`Mods` 就会出现。

### 自己头上没有对话框

自己的对话框只会在设置了任务时出现。用工具栏的云朵按钮输入一个任务，对话框就会出现。

### 点对话框没有反应

对话框的点击优先级比游戏低，如果那个位置刚好叠到角色或游戏的按钮，会由游戏优先处理。这时请改用工具栏的云朵按钮。

### 桌宠在屏幕左右边缘时没有工具栏

这是游戏原本的行为，这个模组没有改动。

### 可以和其他模组一起用吗？

可以，已和 GoghUnlimitedText 等模组一起测试。

## 移除

关闭游戏，删除这个文件即可：

```text
Mods\GoghPetChat.dll
```

## 其他模组

其他 gogh 模组，安装方式都一样，把 DLL 放进同一个 `Mods` 文件夹就能一起使用：

| 模组 | 内容 | 下载 |
|---|---|---|
| [GoghShaders](https://github.com/TheFool77777/GoghShaders) | 更漂亮的天空、海和灯光，还多了下雪和烟火两种天气 | [ZIP](https://github.com/TheFool77777/GoghShaders/releases/latest/download/GoghShaders.zip) |
| [GoghOptimizer](https://github.com/TheFool77777/GoghOptimizer) | 让游戏更顺、更省资源，帧数更高、进房间更快，还修了几个官方小问题 | [ZIP](https://github.com/TheFool77777/GoghOptimizer/releases/latest/download/GoghOptimizer.zip) |
| [GoghUnlimitedText](https://github.com/TheFool77777/GoghUnlimitedText) | 解除聊天、个人资料、任务的字数限制，想打多少就打多少 | [ZIP](https://github.com/TheFool77777/GoghUnlimitedText/releases/latest/download/GoghUnlimitedText.zip) |
| [freecam](https://github.com/TheFool77777/freecam) | 突破房间的镜头边界，单人房与多人房都能自由拉远、移动视角 | [ZIP](https://github.com/TheFool77777/freecam/releases/latest/download/freecam.zip) |

## 作者

**yakou**

## 授权

[MIT License](LICENSE)
