# 外部サービスの監視先

[共通監視](monitoring.md) の日次点検で利用する。告知のないサービスでは、前回記録した仕様の該当箇所と比較する。公式ページの更新日だけでは影響を確定しない。APIキーを使った検索やDB・画像へのアクセスは行わない。

| 公式情報源 | ライブラリの利用箇所 | 見る項目とAppへの波及 |
| --- | --- | --- |
| [Notion変更履歴](https://developers.notion.com/page/changelog) | [NotionClient](../Experience2Notion/Services/NotionClient.cs)、[Models/Notions](../Experience2Notion/Models/Notions) | 指定版 `2022-06-28`、構築時のDB取得と選択肢、file_uploadsの作成・送信、ページ作成。全Functionの保存項目、画像順、戻り値urlを確認 |
| [Google Books volumes.list](https://developers.google.com/books/docs/v1/reference/volumes/list) | [GoogleBookSeacher](../Experience2Notion/Services/GoogleBookSeacher.cs) と Books SDK | ISBN検索、0件、先頭の書誌・画像URLから書籍登録まで |
| [Open Library Covers](https://openlibrary.org/dev/docs/api/covers) | [BookCoverClient](../Experience2Notion/Services/BookCoverClient.cs) | ISBNとdefault=false、404での代替取得、500、MIME型 |
| [Brave Web Search](https://api-dashboard.search.brave.com/app/documentation/web-search/get-started) | [BraveSearchClient](../Experience2Notion/Services/BraveSearchClient.cs)、Models/Braves | パラメーター、offset、検索結果と制限。飲食店の0件文言と429時の打ち切りを区別 |
| [MusicBrainz API](https://musicbrainz.org/doc/MusicBrainz_API) | [MusicAlbumSearchClient](../Experience2Notion/Services/MusicAlbumSearchClient.cs) | release検索、候補数、artist-credit、日付、利用制限からアルバム選択まで |
| [Cover Art Archive API](https://musicbrainz.org/doc/Cover_Art_Archive/API) | 同クライアントのジャケット取得 | 表面・サムネイルの優先順、404、画像なし。画像本体の取得はApp側 |
| [Spotify Web API](https://developer.spotify.com/documentation/web-api) | [SpotifyClient](../Experience2Notion/Services/SpotifyClient.cs) | 認証とアルバム検索。現行AppのDIに未登録。公開ライブラリへの影響とAppの稼働影響を分ける |

水曜は [Microsoftの.NETライフサイクル](https://learn.microsoft.com/en-us/lifecycle/products/microsoft-net-and-net-core) と [NuGet](https://www.nuget.org/packages) を調べる。両方のglobal.json、製品・テストのcsproj、CIのSDKを突き合わせる。パッケージ名と現在版を取り、対象フレームワーク、廃止・互換性の根拠、適用日、更新先の制約を記録する。未登録のGoogle Custom Searchも参照パッケージとして確認する。新しい版の公開だけでは起票しない。
