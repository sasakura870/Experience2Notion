# Experience2Notion

iPhoneショートカットから [Experience2Notion_App](https://github.com/sasakura870/Experience2Notion_App) を経由して、個人のNotionに感想ページを作成する .NET 10 クラスライブラリです。

- 書籍はGoogle BooksでISBNを検索し、Open Library、Google Booksの順に表紙を探します。
- 音楽アルバムはMusicBrainzで検索し、Cover Art Archiveからジャケット候補を取得します。
- 飲食店はBrave Searchで候補を取得し、Appが選んだ店舗情報と写真を登録します。

.NET 10 SDKでルートから `dotnet build` を実行します。ビルドにAPIキーは不要です。実行時の[設定](docs/SETUP_GUIDE.md)と[保存内容](docs/TECHNICAL_SPECIFICATION.md)を確認してください。

[開発ドキュメント](docs/README.md) · [AI向け作業ルール](AGENTS.md)
