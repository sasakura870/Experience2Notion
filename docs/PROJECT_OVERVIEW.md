# プロジェクト概要

このプロジェクトは .NET 10 のクラスライブラリで、HTTPの入口は [Experience2Notion_App](https://github.com/sasakura870/Experience2Notion_App) にある。Appが入力検証と呼び出し順を決め、各サービスが外部通信を行う。ログには Microsoft.Extensions.Logging を使う。

## 変更箇所の選び方

- [Services](../Experience2Notion/Services) に外部APIごとの検索・変換・通信を置く。Google Booksは GoogleBookSeacher、表紙は BookCoverClient が担当する。
- [Models](../Experience2Notion/Models) の Braves、Spotifies は外部応答、MusicAlbums は共通のアルバム表現。Notions の Properties、Blocks、Objects はNotionに渡すJSONを表す。
- [NotionClient](../Experience2Notion/Services/NotionClient.cs) は選択肢を読み、画像を送信し、ページ種別ごとの引数から共通のペイロードを組み立てる。[Consts](../Experience2Notion/Configs/Consts.cs) に選択肢のキーとアイコンURLがある。
- [Exceptions](../Experience2Notion/Exceptions) の独自例外を変更するときはAppの catch とメッセージ判定を確認する。

## ページ種別を追加する場合

1. 入力、検索元、画像の有無、保存項目を決め、Appとの受け渡しを整理する。
2. 外部応答をサービスで変換し、既存のNotionモデルと共通処理を再利用する。既存の3種のJSONも比較する。
3. App側のFunction・DI・設定と照合する。公開契約を追加する場合は先にライブラリを利用可能にし、Appのビルドで参照を確認する。
