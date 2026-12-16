# AGENTS.md

この .NET 10 クラスライブラリは [Experience2Notion_App](https://github.com/sasakura870/Experience2Notion_App) から呼ばれ、外部検索、画像取得、Notionへの登録を担当します。

## 着手前

- 手動・定期の保守候補を扱うときは[自律保守の判断基準](docs/autonomous-maintenance.md)から該当するSkillを選び、実装前に権限、重複、互換性を確認する。

- [構成と配置方針](docs/PROJECT_OVERVIEW.md)で対象の処理と呼び出し元を特定し、[技術仕様](docs/TECHNICAL_SPECIFICATION.md)と実装を照合する。環境構築は[セットアップ](docs/SETUP_GUIDE.md)、テストの調査・追加・レビュー・リファクタリングは[テスト実装規約](docs/testing-guidelines.md)を参照する。
- Issueの対応内容、受け入れ条件、対象外、制約、影響範囲、実装の手掛かりを確認する。事実・仮説・未確認事項を分け、コードで確認できる点は調べる。互換性や保存結果に関わる判断が残る場合は着手前に確認する。
- 調査のみならGitHub DiscussionsのQ&Aで[調査テンプレート](.github/DISCUSSION_TEMPLATE/q-a.yml)を使う。利用できなければ依頼元に回答する。調査中はコード・設定・文書・Notionのデータを変更せず、不要な外部通信を避ける。結論に根拠を添え、変更に移る際は合意した内容をIssueに引き継ぎ、関連するDiscussionと相互リンクする。

## 実装と互換性

- 外部通信は Services、Notionのペイロード構造は Models/Notions に置く。Google APIはクライアントライブラリ、その他のHTTP連携は HttpClient を使う。
- 日本語プロパティ名、日付の割り当て、画像アップロード後に子ブロックを作る順序を維持する。NotionClient は構築時に実際のDBを読み込む。
- Appと同時に変更しない限り公開クラス・メソッドの形を維持する。Braveの0件時の例外文言もAppが利用する。APIエラーと区別できることを確認する。
- 依頼と無関係な変更を避ける。APIキー、DB ID、関数キー、ローカル設定をコミットしない。住所、画像、リクエスト本文や秘密情報をログやGitHubに追加しない。

## 検証とGitHub

- コード変更後はルートで `dotnet build` を実行する。公開契約を変更するときはAppの呼び出し元も確認し、両方をビルドする。 自動テストでは外部通信をモック化する。
- 文書、Issue、PR、レビュー、コードコメントは日本語、識別子は英語で書く。ただし、テストメソッド名は[テスト実装規約](docs/testing-guidelines.md)に従い日本語で書く。GitHub操作には原則 `gh` を使い、ブランチ名は `codex/iss123_short_description` を基本とする。
- 変更には[バグ](.github/ISSUE_TEMPLATE/0_bug.md)、[機能変更](.github/ISSUE_TEMPLATE/1_enhancement.md)、[保守](.github/ISSUE_TEMPLATE/2_maintenance.md)から選ぶ。[PRテンプレート](.github/PULL_REQUEST_TEMPLATE.md)に受け入れ条件を原文のまま転記し、項目ごとに対応と確認結果を示す。
- 手動確認には前提・手順・期待結果を記す。未実施の検証、理由、残るリスクを明記する。両リポジトリを変更する場合はPRを相互に参照し、適用順を示す。個別の作業記録はIssue・PRに残し、恒久的な仕様・方針を文書に反映する。

Codex Cloud での構築と検証は [共通手順](docs/CLOUD_SETUP.md) と [起動スキル](.agents/skills/e2n-cloud-setup/SKILL.md) に従う。通常シェルを先に確認し、失敗時は独自復旧せず停止する。
