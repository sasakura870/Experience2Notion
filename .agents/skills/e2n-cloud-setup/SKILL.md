---
name: e2n-cloud-setup
description: Experience2Notion と App の Codex Cloud で .NET 10 の構築・ビルド・テストを行うときに使う。
---

[手順](../../../docs/CLOUD_SETUP.md)に従い、読み取り調査なら導入しない。承認済みの両リポジトリと通常シェルの初期状態を記録後、ライブラリのルートで bash scripts/cloud/verify.sh を実行する。追加の dotnet コマンドには bash scripts/cloud/dotnet.sh を使う。通常PATH、自動取得、キャッシュ再利用を区別する。エラー、未検出、想定外の差分で停止し、独自復旧や本番接続は行わない。
