# 技術仕様

## 検索と画像取得

MusicBrainzの検索式では、作品名とアーティスト名に含まれるバックスラッシュと二重引用符をLuceneの引用句用にエスケープしてから、検索式全体をURLエンコードする。

MusicBrainzのUser-Agentには連絡先として公開IssuesのURLを含める。同一クライアントの検索開始間隔は再試行を含め1秒以上。プロセスをまたぐ場合や送信元IPを共有する場合、IP全体の頻度は保証できない。検索GETの503だけを最大2回再試行し、2秒、4秒の待機とRetry-Afterの遅い方を守る。累計再送待ちが10秒を超える場合は直近の503で終了する。初回の順番待ちと通信時間は上限に含めない。

- **書籍**　[GoogleBookSeacher](../Experience2Notion/Services/GoogleBookSeacher.cs) は Google Books の `isbn:` 検索の先頭を返し、0件なら Experience2NotionException を投げる。[BookCoverClient](../Experience2Notion/Services/BookCoverClient.cs) はISBNからハイフンと空白を除いてOpen Libraryを参照する。404ならGoogle Booksの ExtraLarge、Large、Medium、Small、Thumbnail、SmallThumbnail の順で最初の非null URLを選ぶ。URLなし・代替先404は独自例外、その他のHTTP失敗は EnsureSuccessStatusCode で伝播する。
- **音楽**　[MusicAlbumSearchClient](../Experience2Notion/Services/MusicAlbumSearchClient.cs) はMusicBrainzの最大10候補を、アーティスト完全一致、タイトル完全一致、発売日の古い順で優先する。照合は前後の空白と大文字小文字を無視し、解釈できない日付は末尾に置く。候補なしは null。Cover Art Archiveでは表面を優先し、使用できるURLがなければ Images は空になる。画像本体はAppが取得する。SpotifyClientは別の検索手段で、自動切り替えはない。
- **飲食店**　[BraveSearchClient](../Experience2Notion/Services/BraveSearchClient.cs) の SearchAsync はクエリとoffsetを受け取る。0件とHTTPエラーはともに Experience2NotionException。Appは「検索結果が見つかりませんでした」を含む場合のみ0件と判断し、店舗URL判定と再検索を行う。HTTP失敗のメッセージにはステータスコードが入る。

## Notionへの登録

[NotionClient](../Experience2Notion/Services/NotionClient.cs) は Notion-Version `2022-06-28` を指定し、構築時にDBから選択肢を読み込む。UploadImageAsync は file_uploads でIDを取得し、send にmultipartで送信する。Appが受け取ったIDをページ作成メソッドへ渡し、画像ごとに空の段落と file_upload 形式の画像ブロックを順に追加する。各子ブロックの直下には、通常のプロパティとして `type`（`paragraph` または `image`）を一度だけ出力する。

[PageProperties](../Experience2Notion/Models/Notions/Properties/PageProperties.cs) の共通項目は タイトル（title）、リンク（url）、ステータス（status、未着手）、ジャンル（select）。著者/アーティスト（multi_select）は同名の選択肢を再利用し、未登録なら名前を渡す。

| メソッド | ジャンル | 固有の保存内容 |
| --- | --- | --- |
| CreateBookPageAsync | 書籍 | 著者と発売日 |
| CreateMusicAlbumPageAsync | 音楽アルバム | アーティストと発売日 |
| CreateRestaurantPageAsync | 飲食店 | 訪問日を開始日と完了日に設定し、空白以外の住所を場所（rich_text）に保存 |

日付（date）は数字の `yyyy-MM-dd` 形式だけを設定する。年や年月だけなら省略し、正規表現では実在日まで検証しない。ページ作成結果は [CreatePageResponse](../Experience2Notion/Models/Notions/CreatePageResponse.cs) の url に絞られる。HTTP失敗は独自例外に統一されていない。
