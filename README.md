# GoghPetChat

> 讓 gogh 的桌寵也看得到大家在做什麼。
> 頭上顯示任務、點一下就能改，室友的任務也一目了然。

[![Latest Release](https://img.shields.io/github/v/release/TheFool77777/GoghPetChat?display_name=tag&style=flat-square)](https://github.com/TheFool77777/GoghPetChat/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/TheFool77777/GoghPetChat/total?style=flat-square)](https://github.com/TheFool77777/GoghPetChat/releases)
[![License](https://img.shields.io/badge/license-MIT-6f42c1?style=flat-square)](LICENSE)

**[立即下載 ZIP](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.zip)　·　[查看完整下載頁](https://github.com/TheFool77777/GoghPetChat/releases/latest)**

![GoghPetChat 使用畫面](docs/cover.png)

上圖就是這個模組的效果：桌寵模式下，自己和室友頭上都會顯示目前的任務。

[繁體中文](README.md) · [简体中文](README.zh-CN.md) · [English](README.en.md) · [日本語](README.ja.md)

## 這是什麼？

GoghPetChat 是給 gogh **桌寵模式** 用的小模組。原本只有在房間裡才看得到的任務（MyMission），現在桌寵模式也看得到、也改得了。

安裝很簡單：裝好 MelonLoader，把 `GoghPetChat.dll` 丟進 `Mods`，再開啟遊戲。

## 功能

### 頭上任務對話框

- 自己頭上顯示目前的任務。
- 室友頭上顯示任務和暱稱，專注中的人會帶火焰圖示。
- 室友很多時會自動分排排列，不會疊在一起；單獨拉出來的室友，對話框會跟著他。
- 滑鼠移到室友身上，他的對話框會亮金框，方便對照是誰。

![室友的任務對話框](docs/roommates.png)

### 直接修改自己的任務

- 滑鼠移到自己頭上的對話框會亮金框，**點一下**就會原地變成輸入框。
- 也可以按工具列最右邊新增的 **雲朵按鈕**。
- 按 Enter、點工具列的打勾，或點其他地方就會存檔；按 Esc 取消。
- 改好的任務會同步到房間，室友也看得到。

![點自己的對話框直接修改](docs/edit.png)

### 修正：桌寵在螢幕底部時工具列被蓋住

原本桌寵站在螢幕最下面（或工作列上）時，下方的工具列會跑到螢幕外或被工作列蓋住。現在空間不夠時，工具列會自動移到頭上。

![工具列自動移到頭上](docs/toolbar-flip.png)

### 修正：切換桌寵後，室友沉到螢幕最下面

原本切換到桌寵模式時，室友那一排有時會沉到螢幕下方，連六點把手都找不到，沒辦法拉回來。現在室友會站在工作列上方，六點把手也會留在看得到的地方。

### 不影響原本的操作

- 室友那排的六點拖曳把手、隱藏室友的 ✕ 按鈕會保持在最上層，不會被對話框擋住（見上方室友截圖）。
- 對話框的點擊優先級比遊戲本身低：只要那個位置有遊戲的東西（角色、工具列、按鈕），一律由遊戲先處理，拖動角色不受影響。

## 安裝方式

### 第 1 步：安裝 MelonLoader

1. 開啟 [MelonLoader Installer 官方下載頁](https://github.com/LavaGang/MelonLoader.Installer/releases)。
2. 下載安裝器並開啟。
3. 在安裝器裡選擇 gogh 的 `gogh.exe`。
4. 版本選 **MelonLoader 0.7.3**，按下 **Install**。

### 第 2 步：啟動一次遊戲

從 Steam 開啟 gogh，看到遊戲主畫面後關閉遊戲。

這一步會自動建立 `Mods` 資料夾。

### 第 3 步：放入 DLL

1. 到 [GoghPetChat Releases](https://github.com/TheFool77777/GoghPetChat/releases/latest) 下載 `GoghPetChat.zip`。
2. 解壓縮 ZIP。
3. 把裡面的 `GoghPetChat.dll` 放進 gogh 資料夾的 `Mods`。
4. 再次開啟遊戲，完成。

遊戲資料夾通常可以從 Steam 找到：

**收藏庫 → 右鍵 gogh → 管理 → 瀏覽本機檔案**

放好之後，檔案位置會是：

```text
gogh 資料夾\Mods\GoghPetChat.dll
```

## 使用方式

1. 在房間裡切換到桌寵模式。
2. 有設定任務的話，自己頭上就會出現對話框。
3. 點對話框，或把滑鼠移到桌寵上、按工具列的雲朵按鈕，就能修改任務。

## 下載

- [下載最新 ZIP](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.zip)
- [下載 DLL](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.dll)
- [MelonLoader Installer 官方下載](https://github.com/LavaGang/MelonLoader.Installer/releases)

## 確認成功

進入桌寵模式後，工具列最右邊多了一個雲朵按鈕，就代表成功。

也可以在 `MelonLoader\Logs` 裡搜尋：

```text
GoghPetChat v1.0.1 by yakou loaded
```

## 常見問題

### 找不到 Mods 資料夾

先用 MelonLoader 開啟一次遊戲，看到主畫面後關閉，`Mods` 就會出現。

### 自己頭上沒有對話框

自己的對話框只會在有設定任務時出現。用工具列的雲朵按鈕輸入一個任務，對話框就會出現。

### 點對話框沒有反應

對話框的點擊優先級比遊戲低，如果那個位置剛好疊到角色或遊戲的按鈕，會由遊戲優先處理。這時請改用工具列的雲朵按鈕。

### 桌寵在螢幕左右邊緣時沒有工具列

這是遊戲原本的行為，這個模組沒有更動。

### 可以和其他模組一起用嗎？

可以，已和 GoghUnlimitedText 等模組一起測試。

## 移除

關閉遊戲，刪除這個檔案即可：

```text
Mods\GoghPetChat.dll
```

## 其他模組

其他 gogh 模組，安裝方式都一樣，把 DLL 放進同一個 `Mods` 資料夾就能一起使用：

| 模組 | 內容 | 下載 |
|---|---|---|
| [GoghShaders](https://github.com/TheFool77777/GoghShaders) | 更漂亮的天空、海和燈光，還多了下雪和煙火兩種天氣 | [ZIP](https://github.com/TheFool77777/GoghShaders/releases/latest/download/GoghShaders.zip) |
| [GoghOptimizer](https://github.com/TheFool77777/GoghOptimizer) | 讓遊戲更順、更省資源，幀數更高、進房間更快，還修了幾個官方小問題 | [ZIP](https://github.com/TheFool77777/GoghOptimizer/releases/latest/download/GoghOptimizer.zip) |
| [GoghUnlimitedText](https://github.com/TheFool77777/GoghUnlimitedText) | 解除聊天、個人資料、任務的字數限制，想打多少就打多少 | [ZIP](https://github.com/TheFool77777/GoghUnlimitedText/releases/latest/download/GoghUnlimitedText.zip) |
| [freecam](https://github.com/TheFool77777/freecam) | 突破房間的鏡頭邊界，單人房與多人房都能自由拉遠、移動視角 | [ZIP](https://github.com/TheFool77777/freecam/releases/latest/download/freecam.zip) |

## 作者

**yakou**

## 授權

[MIT License](LICENSE)
