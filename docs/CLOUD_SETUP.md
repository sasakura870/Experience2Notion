# Codex Cloud での .NET 10 検証

Linux x64、Bash、Python 3、curl、GNU tar・coreutils・findutils、flock、.NETのOS依存ライブラリが必要。書き込み可能な個人専用の /workspace/.e2n を使う。別の隔離先を使う場合は E2N_CACHE_DIR に自分が所有する絶対パスを指定する。通常シェルの HOME と PATH、呼び出し元の GitHub CLI の設定は変えない。

## 起動前

承認済みの両 main を /workspace/Experience2Notion と /workspace/Experience2Notion_App に配置する。未信頼の変更を含むタスクでセットアップやビルドを特権実行しない。読み取り調査だけなら導入しない。

タスクID、日本時間、公開版IDと起動元IDの一致、両HEAD・git status を確認する。通常シェルで command -v dotnet、dotnet --list-sdks と両ルートの dotnet --version を記録する。PATH は想定ディレクトリの有無、保存済み環境変数4件は設定との一致だけを記録する。値や秘密情報を出力しない。

## 構築と検証

ライブラリのルートで実行する。インストール手順は最初の行、通常タスクの検証は2行目を使う。検証だけでも必要なら自動導入される。

```bash
bash scripts/cloud/setup.sh
bash scripts/cloud/verify.sh
bash scripts/cloud/dotnet.sh --info
```

App からの個別実行は bash ../Experience2Notion/scripts/cloud/dotnet.sh build。ランチャーは呼び出し元の作業ディレクトリを維持し、CLI と NuGet の書き込み先を子プロセス内で設定する。読み取り専用のホームで NuGet-Migrations の初期化が失敗するため、dotnet とその子孫に限り HOME を DOTNET_CLI_HOME 配下の home にする。通常のユーザー別 NuGet 設定や認証情報は引き継がない。

- downloading は自動取得、cache verified は既存ファイルの照合成功。通常PATHの成功やタスク間の永続化とは別々に判定する。
- SDK 10.0.405、NuGet保存先、restore、Releaseビルド、テスト件数（移行時の基準はライブラリ17件、App18件）、失敗・スキップ各0、警告、終了時のgit statusを確認する。未検出・件数減少・想定外の変更があれば停止する。
- 通信、権限、ハッシュ、展開、キャッシュ照合、ビルドの失敗はその工程で停止し、未実施項目を報告する。手動復旧、権限拡張、キャッシュ削除で成功に置き換えない。
- [公式リリース情報](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json) の linux-x64 と sdk-version.json の版・URL・SHA-512 を同時にレビューする。初回は検証後に同じファイルシステム内で一括配置し、次回からファイル一覧と内容を照合する。キャッシュの所有者を信頼するため他者と共有しない。
