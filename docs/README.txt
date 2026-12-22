PC 版「Beacon Pines」（Epic Games 版）の非公式日本語化パッチ
============================================================

画面の文字を日本語にする非公式のパッチです。会話、語り、本のページ、チャーム、
樹形図の題、やることリスト、メニュー、設定、博物館のビデオの字幕、
スタッフロールの見出しを訳しています。音声は英語のままです。


■ 入れ方

1. ゲームを終了します。
2. この zip の中の「version.dll」と「BeaconPinesJP」フォルダを、ゲームの
   いちばん上のフォルダにコピーします。

   ゲームのフォルダは、Epic Games Launcher のライブラリで Beacon Pines の
   「…」→「管理」→「インストール」の横のフォルダのマークを押すと開きます。

   ★ 置き場所に注意 ★
   この版は、フォルダの中に、もうひとつ「Beacon Pines」というフォルダが
   入っていて、どちらにも「Beacon Pines.exe」があります。
   ランチャーから起動するのは、いちばん上のほうです。

     （ゲームのフォルダ）
       ├ Beacon Pines            ← この中には置かない
       ├ Beacon Pines_Data
       ├ BeaconPinesJP           ← ここに置く
       ├ Beacon Pines.exe
       ├ UnityPlayer.dll
       └ version.dll             ← ここに置く

   間違えて中の「Beacon Pines」フォルダに置いても、ゲームは壊れません。
   英語のまま始まるだけなので、いちばん上へ移してください。

3. いつもどおりゲームを起動します。


■ 外し方

ゲームを終了してから、次の 2 つを消します。

・version.dll
・BeaconPinesJP フォルダ

ゲームのファイルは書き換えていないので、これで英語に戻ります。
セーブデータの中身は英語版と同じ形のままなので、パッチを入れる前のセーブの
続きも、外したあとの続きも遊べるように作っています。


■ 知っておいてほしいこと

・全部の場面を遊んで確かめたわけではありません。
・起動した直後に、日本語の文字を用意するため数秒ほど止まることがあります。
・題名のロゴ、町の看板や貼り紙など、絵の中に描かれた英語はそのままです。
・人の名前（スタッフロール）、キーの名前、SNS の名前は英語のままです。
・ゲームが更新されて英文が変わった箇所は、英語で表示されます。


■ 訳文を直したいとき

BeaconPinesJP\ja.txt を、UTF-8 で開けるエディタで編集します。各行は
「16 けたの記号、タブ、日本語」です。直したい日本語を検索して書き換えて
ください。16 けたの記号は、どの英文の訳かを見分けるものなので変えないで
ください。\n は改行、<i> や <font=ink_font> などの記号は残してください。
行の折り返しはパッチが自動で決めます。変更は次の起動から反映されます。
（kugiri.txt は折り返しに使うデータです。編集は要りません。）


■ 動かないとき

BeaconPinesJP\log.txt に、起動のたびに読み込みの結果が書かれます。
うまくいかなかったときは、その理由もここに出ます。訳の無い英文が画面に出たときは、
その文も「no translation:」として残ります。log.txt が無いときは
version.dll が読み込まれていません（置いた場所を確かめてください）。


■ 誤訳や不具合を見つけたら

次のページの Issues で教えてください。最新版もここにあります。

  https://github.com/I-love-rings/BeaconPines-JP


■ 含まれるもの

・version.dll                              パッチ本体（32bit）
・BeaconPinesJP\ja.txt                     日本語の訳文
・BeaconPinesJP\kugiri.txt                 改行してよい所のデータ
・BeaconPinesJP\ZenMaruGothic-Medium.ttf   日本語の文字（本文）
・BeaconPinesJP\ZenMaruGothic-Bold.ttf     日本語の文字（見出し、メニュー）
・BeaconPinesJP\OFL.txt                    フォントのライセンス
・README.txt                               この説明

配布物に原作のプログラム、データ、英文は入っていません。


■ クレジット

・フォント：Zen Maru Gothic
  Copyright 2021 The Zen Maru Gothic Project Authors
  (https://github.com/googlefonts/zen-marugothic)
  SIL Open Font License 1.1（BeaconPinesJP\OFL.txt）。書体のファイルは
  そのまま、何も変えずに入れています。
・訳文は Claude（Anthropic の AI）が英語の原文から新しく作りました。

Beacon Pines は Hiding Spot の作品です（発売：Fellow Traveller）。この
パッチは Hiding Spot、Fellow Traveller、Epic Games とは関係のない非公式の
ものです。
