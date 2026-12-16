# セットアップ

.NET 10 SDKを用意し、Experience2Notion.sln のあるディレクトリで実行する。

```powershell
dotnet --list-sdks
dotnet restore
dotnet build --no-restore
```

単独の起動処理はない。APIとして使う場合は同じ親ディレクトリに Experience2Notion_App を配置し、App側で設定を渡す。

## 実行時の環境変数

| 利用箇所 | 変数名 |
| --- | --- |
| NotionClient | `NOTION_API_KEY`、`NOTION_DB_ID` |
| GoogleBookSeacher | `GOOGLE_BOOKS_API_KEY` |
| BraveSearchClient | `BRAVE_SEARCH_API_KEY` |
| SpotifyClientを直接使う場合 | `SPOTIFY_CLIENT_ID`、`SPOTIFY_CLIENT_SECRET` |
| GoogleEngineSearcherを直接使う場合 | `GOOGLE_CUSTOM_SEARCH_API_KEY`、`GOOGLE_CUSTOM_SEARCH_IMAGE_ENGINE_ID`、`GOOGLE_CUSTOM_SEARCH_BASIC_ENGINE_ID` |

現在のAppは下の2クライアントを登録しない。値はホストの設定で管理し、リポジトリに保存しない。

## 実行前の確認

Notion連携に対象DBの読み取り・ページ作成に必要なアクセスを付与し、[保存仕様](TECHNICAL_SPECIFICATION.md)の名前・型・選択肢を照合する。NotionClient の生成時に失敗する場合、キーと対象DBの組み合わせ、アクセス権、選択肢の順に確認する。ログを共有するときはIDや検索語を伏せる。

## CIの再現

PRとmainへのpushで、対象フレームワークに合わせて .NET 10 SDK を使用する。
global.json はインストール済みの10.0系から最新の機能バンドを選ぶ。

リポジトリのルートで次を実行する。本番用の環境変数やAPIキーは不要。

```powershell
dotnet --version
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test Experience2Notion.UnitTests --configuration Release --no-build -- RunConfiguration.TreatNoTestsAsError=true
```

テスト未検出も失敗とする。確認するには上記のテストコマンドの `--no-build` の直後に
`--filter FullyQualifiedName~NoSuchCase` を追加し、終了コードが0以外になることを確認する。
