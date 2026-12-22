# Beacon Pines 日本語化パッチ（非公式）

PC 版「Beacon Pines」（Epic Games 版）を日本語で表示する非公式パッチと、そのソース・訳です。
会話、語り、本のページ、チャーム、樹形図の題、やることリスト、メニュー、設定、博物館のビデオの字幕、スタッフロールの見出しを日本語にします。音声は英語のままです。

- 配布物: [Releases](https://github.com/I-love-rings/BeaconPines-JP/releases/latest) の `BeaconPines_JP_v*.zip`
- 利用者向けの説明: [docs/README.txt](docs/README.txt)（配布 zip の README）

## 入れ方

1. ゲームを終了する
2. zip を展開し、`version.dll` と `BeaconPinesJP` フォルダを、ゲームのいちばん上のフォルダにコピーする
3. いつもどおりゲームを起動する

> **置き場所に注意。** Epic Games 版は、フォルダの中にもうひとつ「Beacon Pines」フォルダが入っていて、どちらにも `Beacon Pines.exe` があります。置くのは**いちばん上**のほうです。中のフォルダに置いてもゲームは壊れませんが、英語のまま始まります。

外すときは、ゲームを終了してから `version.dll` と `BeaconPinesJP` フォルダを消します。ゲームのファイルは書き換えていないので、これで英語に戻ります。

## 知っておいてほしいこと

- 起動した直後に、日本語の文字を用意するため数秒ほど止まることがあります。
- 題名のロゴ、町の看板や貼り紙など、絵の中に描かれた英語はそのままです。
- 人の名前（スタッフロール）、キーの名前、SNS の名前は英語のままです。
- 全部の場面を遊んで確かめたわけではありません。誤訳や表示の崩れは、[Issues](https://github.com/I-love-rings/BeaconPines-JP/issues) で教えてください。画面の写真があると助かります。

## しくみ

| 項目 | 内容 |
|---|---|
| ゲーム | Unity 2021.3（32 ビット、Mono）。文字の表示は TextMesh Pro |
| 読み込み | ゲームが読み込む `version.dll` の代理（[src/main.c](src/main.c)）。本物の関数はすべて転送する。Mono の起動後に、DLL に埋め込んだ C# の部品（[src/Patch.cs](src/Patch.cs)）を読み込む |
| 差し替え | 文字を表示する関数など 12 か所を、メモリ上で差し替える。ゲームの側には英文を返すので、セーブの中身は英語版と同じ |
| 訳文 | UTF-8 のテキスト（[text/ja.txt](text/ja.txt)）。見出しは英文の照合値（FNV-1a 64 ビット）で、英文は入れていない |
| 折り返し | 文節の切れ目（[text/kugiri.txt](text/kugiri.txt)）で行を分け、枠に入らないときは字を少し縮める（[src/Layout.cs](src/Layout.cs)） |
| フォント | Zen Maru Gothic（Medium と Bold）。書体のファイルは変更していない |

**ゲームのプログラムやデータ、英語の本文は、このリポジトリにも配布物にも入っていません。** 用語集と人物表には、訳語を決めるための短い英語だけが入っています。

## 訳文を直すには

`text/ja.txt` の各行は「16 けたの照合値、タブ、日本語」です。照合値は変えないでください。`\n`（改行）や `<i>`、`<font=ink_font>` などの記号は残します。
直したあとに `python tools/kugiri.py` を実行すると、折り返しのデータも作り直せます。しなくても動きますが、直した行の折り返しは簡易な決め方になります。

人物の口調、用語、表記の決まりは [text/人物表.md](text/人物表.md) と [text/用語集.md](text/用語集.md) にあります。**どちらも物語の結末に触れています。**

## ビルド手順

Windows の Git Bash で、.NET Framework 4 の `csc.exe`、Python 3 と `ziglang`、`pefile` パッケージを使います。ゲームの DLL を参照するので、ゲームが必要です。場所が違うときは環境変数 `GAME` で指定してください。

```
GAME="D:/Epic Games/BeaconPinesFlvcp" ./build.sh   # build/version.dll
python tools/package.py 1.0.0                      # dist/ に配布用のフォルダと zip
```

## 訳について

訳は Claude（Anthropic の AI）が英語の原文から新しく作り、原文と突き合わせて見直しました。

## ライセンス

- プログラムと訳文: MIT License（[LICENSE](LICENSE)）
- フォント Zen Maru Gothic: SIL Open Font License 1.1（[fonts/OFL.txt](fonts/OFL.txt)）。Copyright 2021 The Zen Maru Gothic Project Authors

Beacon Pines は Hiding Spot の作品（発売：Fellow Traveller）で、原作の権利は権利者にあります。このパッチは Hiding Spot、Fellow Traveller、Epic Games とは関係のない非公式のものです。不具合をこれらの会社に問い合わせないでください。
