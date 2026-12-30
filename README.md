# Side - the Supermasao Integrated Development Environment

Sideは高機能な正男エディタです。正男のステージ作成に必要な機能を統合的に提供します。

## ✨特徴

- 🖼️ グラフィカルなステージエディタ
- 🗂️ マルチレイヤー対応
- ⚡ 多彩なランタイムのサポート
- 🛠️ 豊富なプロパティ設定
- 🖌️ Canvas正男完全対応
- 📁 プロジェクトベースの管理機能
- 🕹️ テストプレイの統合サポート

## 💻動作環境

- 🪟 Windows環境
- 🟦 .NET 10.0以降
- 🌐 WebView2ランタイム

## 🛠️機能一覧

### 📝エディタ機能
- 🖼️ グラフィカルなステージ編集
- 📝 テキストベースのソース編集
- 🧩 マップチップのドラッグ＆ドロップ
- 📋 コピー＆ペースト
- ↩️ 元に戻す・やり直し
- 🚀 現在のレイヤー、または現在のステージの全レイヤーを空のチップで消去
- 🟫 グリッド表示
- 🗂️ レイヤー編集
- 🗺️ オーバービュー表示

### 🧰チップ配置ツール
- ✏️ ペンツール：1マスずつ配置
- 📏 ラインツール：直線状に配置
- ▫️ 四角形塗り潰し：矩形選択して塗り潰し
- 🪣 塗り潰しツール：領域を塗り潰し
- 🗂️ マルチレイヤー対応
- 🌄 背景レイヤー編集

### 🕹️テスト機能
- 🌐 内蔵ブラウザでのテストプレイ
- ⏩ 途中位置からのテスト実行
- 🌍 外部ブラウザでのテスト

### 🎮 仮想パッド
- 「仮想パッド」タブを開き、左の同名タブで「カスタムパッドを使用」を有効にします。
- ボタンをドラッグして移動し、選択枠の右下をドラッグしてサイズを変更できます。ボタンをクリックして選択すると、矢印キーでも1ピクセルずつ移動できます。左側でボタンの追加・削除、対応するキーの選択、座標、頂点、色と不透明度を編集できます。
- 「すべて初期化」で配置や色などを初期状態に戻せます。
- 設定はプロジェクトに保存され、HTML出力とテスト実行に反映されます。JSON形式には仮想パッドを含められません。

### 📁プロジェクト管理
- 📦 プロジェクトベースの管理（.spjファイル）
- 🗃️ 複数ステージの一括管理
- 🗺️ 地図画面対応
- ⚙️ プロジェクト設定の一元管理

## 📄対応ファイル形式

### 📥入力形式
- 📦 Side プロジェクトファイル (.spj)
- 🌐 HTMLファイル (.html)
- 📜 JavaScriptファイル (.js)
- 🗂️ masao-json-format (.json)
- 🖼️ 画像ファイル (PNG, GIF, JPEG)
- 🔊 音声ファイル (MP3, WAV, OGG*)

### 📤出力形式
- 🌐 HTMLファイル
- 📜 JavaScriptファイル
- 🗂️ masao-json-format
- 🖼️ ステージ画像 (PNG)

*OGGファイルの再生にはLAVFiltersのインストールが必要です。

## 🖱️基本操作方法

初回起動時の表示言語はWindowsの表示言語に合わせます（日本語以外の場合は英語）。起動画面の「表示言語」から日本語／Englishを選択できます。変更は再起動後に反映されます。ランタイム名、チップの名前・説明、設定項目と選択肢は、ランタイム定義に翻訳があれば選択した言語で表示されます。未翻訳の項目や作品内のテキストは元の言語で表示されます。

### 🖱️エディタの基本操作
- 🖱️ 左クリック：チップの配置
- 🖱️ 右クリック：カーソルモード時にメニュー表示
- 🖱️ ホイール：マップのスクロール
- Shift⇧+🖱️ホイール：横方向スクロール
- ⌨️ Ctrl+Z：元に戻す
- ⌨️ Ctrl+Y：やり直し
- ⌨️ Ctrl+C：コピー
- ⌨️ Ctrl+X：切り取り
- ⌨️ Ctrl+V：貼り付け
- ⌨️ Ctrl+Space：テストプレイ
- ⌨️ Ctrl+Shift⇧：グラフィカルデザイナとチップリストの切り替え
- 🔀 FX版ではグラフィカルデザイナ上部、グリッド表示ボタンの隣にある電球アイコンで仕掛けの表示を一括切り替えできます。点灯がON、消灯がOFFです。ONではスイッチ式の動く床を移動先に表示します。「ツール」メニューとカーソルモードの右クリックメニューからも切り替えられます。初期状態はOFFで、ステージデータやテストプレイに影響しません。

### 🕹️テストプレイ
- ⌨️ F5またはCtrl+Space：テストプレイ開始
- 🖱️ ホイールクリック：クリックした位置からテストプレイ
- 🖱️ 右クリック→「ここからテスト実行」：選択位置からテストプレイ

### 🗂️レイヤー編集
- 🗂️ ツールバーのレイヤーボタン：レイヤーの切り替え
- 👁️ レイヤーメニュー：表示/非表示の切り替え
- ⭐ アクティブレイヤーの設定
- 🌄 背景レイヤーの編集
- 🧹 「編集」メニューまたはグラフィカルデザイナの「すべて消す」から消去できます。確認後に実行され、元に戻すこともできます。地図編集中は地図を消去します。

### 💡便利な機能
- 🔗 プロジェクトの継承
- ⚙️ HTML出力時の自動ファイル設定
- 🎵 BGM・効果音のプレビュー
- 🔄 ステージの反転
- 🗺️ オーバービュー表示
- 🧩 カスタムパーツの管理

## 📜ライセンス

このプロジェクトはMITライセンスの下で提供されています：

```
MIT License

Copyright (c) 2020 urotaichi

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## 👨‍💻開発・メンテナンス

現在はurotaichiが開発・メンテナンスを行っています。

開発には .NET 10 SDK と Visual Studio の MSBuild が必要です。`global.json` により、インストール済みの .NET 10 SDK の最新機能バンドが選択されます。通常版のビルドには COM 参照があるため、Visual Studio の MSBuild を使用してください。

- 🌐 開発者サイト: [urotaichi corporation](https://urotaichi.com/)
- 📖 詳しい使い方: [Sideを使って正男を作成する - スーパー正男～GMS～](https://masao.kame33.com/setsumei/sakusei/side/)

## 謝辞

- オリジナル作者: Karno氏
- 過去の改造: タケヒロ氏
