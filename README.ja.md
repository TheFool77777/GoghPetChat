# GoghPetChat

> gogh のデスクトップマスコットでも、みんなが何をしているか見えるように。
> 頭の上にマイミッションを表示、クリックするだけで編集できます。

[![Latest Release](https://img.shields.io/github/v/release/TheFool77777/GoghPetChat?display_name=tag&style=flat-square)](https://github.com/TheFool77777/GoghPetChat/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/TheFool77777/GoghPetChat/total?style=flat-square)](https://github.com/TheFool77777/GoghPetChat/releases)
[![License](https://img.shields.io/badge/license-MIT-6f42c1?style=flat-square)](LICENSE)

**[ZIP をダウンロード](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.zip)　·　[ダウンロードページ](https://github.com/TheFool77777/GoghPetChat/releases/latest)**

![GoghPetChat の画面](docs/cover.png)

これがこの Mod の効果です。デスクトップマスコットモードで、自分とルームメイトの頭の上に今のマイミッションが表示されます。

[繁體中文](README.md) · [简体中文](README.zh-CN.md) · [English](README.en.md) · [日本語](README.ja.md)

## これは何？

GoghPetChat は gogh の **デスクトップマスコットモード** 向けの小さな Mod です。これまでルームの中でしか見られなかったマイミッションを、デスクトップマスコットでも表示・編集できるようにします。

導入は簡単です。MelonLoader を入れて、`GoghPetChat.dll` を `Mods` に入れ、ゲームを起動するだけです。

## 機能

### 頭の上のミッション吹き出し

- 自分の頭の上に今のマイミッションを表示します。
- ルームメイトはミッションとニックネームを表示し、集中モード中の人には炎のアイコンが付きます。
- ルームメイトが多いときは自動で段に並べ、重なりません。単独で引き出したルームメイトには、その人の上に吹き出しが付きます。
- ルームメイトにマウスを乗せると、その人の吹き出しが金色の枠で光ります。

![ルームメイトのミッション吹き出し](docs/roommates.png)

### 自分のミッションをその場で編集

- 自分の吹き出しにマウスを乗せると金色の枠が付き、**クリック**するとその場で入力欄に変わります。
- ツールバーの右端に追加された **雲ボタン** からも編集できます。
- Enter、ツールバーのチェック、またはほかの場所をクリックで保存、Esc でキャンセルです。
- 変更したミッションはルームに同期され、ルームメイトにも表示されます。

![自分の吹き出しをクリックして編集](docs/edit.png)

### 修正：画面下にいるとツールバーが隠れる問題

元のゲームでは、マスコットが画面のいちばん下（またはタスクバーの上）に立っていると、下に出るツールバーが画面外に出たり、タスクバーに隠れたりします。下に余裕がないときは、ツールバーを頭の上に移動するようにしました。

![頭の上に移動したツールバー](docs/toolbar-flip.png)

### 修正：ルームメイトが画面の下に沈む問題

元のゲームでは、デスクトップマスコットモードに切り替えたとき、ルームメイトの列が 6 点ハンドルごと画面の下に沈み、引き上げられなくなることがありました。今はタスクバーの上に立ち、ハンドルも必ず見える位置に残ります。

### 元の操作をじゃましない

- ルームメイトの列の 6 点ドラッグハンドルと、非表示にする ✕ ボタンは常に最前面に表示され、吹き出しに隠れません（上のルームメイトの画像を参照）。
- 吹き出しのクリック優先度はゲームより低くしてあります。その位置にゲームの要素（キャラクター、ツールバー、ボタン）があれば、ゲーム側が先に処理するので、キャラクターのドラッグはこれまでどおりです。

## 導入方法

### 手順 1：MelonLoader をインストール

1. [MelonLoader Installer 公式ダウンロードページ](https://github.com/LavaGang/MelonLoader.Installer/releases) を開きます。
2. インストーラーをダウンロードして起動します。
3. インストーラーで gogh の `gogh.exe` を選びます。
4. バージョンは **MelonLoader 0.7.3** を選び、**Install** を押します。

### 手順 2：ゲームを一度起動

Steam から gogh を起動し、メイン画面が出たらゲームを閉じます。

これで `Mods` フォルダが作られます。

### 手順 3：DLL を入れる

1. [GoghPetChat Releases](https://github.com/TheFool77777/GoghPetChat/releases/latest) から `GoghPetChat.zip` をダウンロードします。
2. ZIP を展開します。
3. 中の `GoghPetChat.dll` を gogh フォルダの `Mods` に入れます。
4. もう一度ゲームを起動すれば完了です。

ゲームフォルダは Steam から開けます：

**ライブラリ → gogh を右クリック → 管理 → ローカルファイルを閲覧**

配置後のファイルの場所：

```text
gogh フォルダ\Mods\GoghPetChat.dll
```

## 使い方

1. ルームからデスクトップマスコットモードに切り替えます。
2. マイミッションを設定していれば、自分の頭の上に吹き出しが出ます。
3. 吹き出しをクリックするか、マスコットにマウスを乗せてツールバーの雲ボタンを押すと編集できます。

## ダウンロード

- [最新の ZIP](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.zip)
- [DLL のみ](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.dll)
- [MelonLoader Installer 公式](https://github.com/LavaGang/MelonLoader.Installer/releases)

## 動作確認

デスクトップマスコットモードで、ツールバーの右端に雲ボタンが増えていれば成功です。

`MelonLoader\Logs` で次の文字列を検索しても確認できます：

```text
GoghPetChat v1.0.1 by yakou loaded
```

## よくある質問

### Mods フォルダが見つからない

MelonLoader を入れた状態でゲームを一度起動し、メイン画面が出たら閉じてください。`Mods` が作られます。

### 自分の頭の上に吹き出しが出ない

自分の吹き出しはマイミッションを設定しているときだけ表示されます。ツールバーの雲ボタンからミッションを入力すると表示されます。

### 吹き出しをクリックしても反応しない

吹き出しのクリック優先度はゲームより低いため、その位置がキャラクターやゲームのボタンと重なっているとゲーム側が優先されます。その場合はツールバーの雲ボタンを使ってください。

### マスコットが画面の左右の端にいるとツールバーが出ない

これはゲーム本来の動作で、この Mod では変更していません。

### ほかの Mod と一緒に使える？

使えます。GoghUnlimitedText などと一緒に動作確認しています。

## 削除

ゲームを閉じて、次のファイルを削除するだけです：

```text
Mods\GoghPetChat.dll
```

## ほかの Mod

ほかの gogh 向け Mod です。導入方法はどれも同じで、同じ `Mods` フォルダに DLL を入れれば一緒に使えます：

| Mod | 内容 | ダウンロード |
|---|---|---|
| [GoghShaders](https://github.com/TheFool77777/GoghShaders) | 空・海・ライティングをきれいにし、雪と花火の 2 つの天気を追加します | [ZIP](https://github.com/TheFool77777/GoghShaders/releases/latest/download/GoghShaders.zip) |
| [GoghOptimizer](https://github.com/TheFool77777/GoghOptimizer) | ゲームを軽く、なめらかに。フレームレートアップ、読み込み高速化、公式の小さな不具合も修正します | [ZIP](https://github.com/TheFool77777/GoghOptimizer/releases/latest/download/GoghOptimizer.zip) |
| [GoghUnlimitedText](https://github.com/TheFool77777/GoghUnlimitedText) | チャット・プロフィール・ミッションの文字数制限をなくします | [ZIP](https://github.com/TheFool77777/GoghUnlimitedText/releases/latest/download/GoghUnlimitedText.zip) |
| [freecam](https://github.com/TheFool77777/freecam) | ルームのカメラ範囲の制限をなくし、ソロでもマルチでも自由に引いたり動かしたりできます | [ZIP](https://github.com/TheFool77777/freecam/releases/latest/download/freecam.zip) |

## 作者

**yakou**

## ライセンス

[MIT License](LICENSE)
