---
name: e2n-api-change
description: Experience2Notionが利用する外部APIの仕様変更・廃止告知やSDK更新の影響を分析するときに使う。
---

# 仕様変更調査

[作業ルール](../../../AGENTS.md)、[自律保守の判断基準](../../../docs/autonomous-maintenance.md)、[技術仕様](../../../docs/TECHNICAL_SPECIFICATION.md) を確認し、依頼の権限内で進める。

公式の告知URL、公開日、適用日、対象バージョンを分けて記録する。ServicesのURL・ヘッダー、Google SDKの参照、応答モデル、Appでのサービス登録をたどる。Notionは指定バージョンとDB取得・画像送信・ページ作成への影響を個別に見る。

利用中、未使用、判定不能を区別し、変更点と壊れる入力、検証案を示す。実APIに試し書きしない。新しい版の存在だけで更新を決めない。

候補は判断基準に戻して分類する。調査だけの依頼では編集・起票・PR作成に進まない。
