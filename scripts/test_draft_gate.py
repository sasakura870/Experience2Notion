"""架空の記録を実際の標準入力から渡し、理由と終了コードを照合する。"""
import json
from pathlib import Path
import subprocess
import sys

repo = "sasakura870/Experience2Notion"
issue = dict(html_url=f"https://github.com/{repo}/issues/123",
             node_id="I_fixture", created_at="2027-01-01T00:03:10Z")
creation = dict(**issue, run_id="E2N-D-20270101-0900", operation_ref="parent/event/1",
                permission_ref="parent/authorization/1")
origin = dict(repository=repo, issue_number=123, run_id=creation["run_id"],
              creation=creation, github_issue=issue, origin_checked=True, isolated_authorized=True)
base = dict(**origin, contract_safe=True, verified=True,
            fresh_search=True, unique=True, used=0, needed=2,
            kind="maintenance", benefit=True, preserved=True)
cases = [
    ("初回", {}, "Draft候補"),
    ("同じ問題の再実行", dict(used=2, needed=1, unique=False), "重複または結果不明"),
    ("監視のみ", dict(isolated_authorized=False), "隔離・権限未確認"),
    ("契約疑義", dict(contract_safe=False), "契約要相談"),
    ("検証失敗", dict(verified=False), "両方の検証未完了"),
    ("再検証後の検索待ち", dict(fresh_search=False), "再検索が必要"),
    ("再検索で既存PR発見", dict(unique=False), "重複または結果不明"),
    ("再検索後に未完了分を再開", dict(used=1, needed=1), "Draft候補"),
    ("残り1枠で共同変更", dict(used=2), "上限超過"),
    ("3件使用済み", dict(used=3, needed=1), "上限超過"),
    ("集計不能", dict(used=None), "枠不明"),
    ("効果不明", dict(benefit=False), "根拠不足"),
    ("挙動未確認", dict(preserved=False), "根拠不足"),
    ("修正前未確認", dict(kind="bug", passed_after=True), "根拠不足"),
    ("修正後未確認", dict(kind="bug", failed_before=True), "根拠不足"),
    ("再現と修正確認", dict(kind="bug", failed_before=True, passed_after=True), "Draft候補"),
]


def check(name, record, expected, *args):
    run = subprocess.run([sys.executable, Path(__file__).with_name("draft_gate.py"), *args],
                         input=json.dumps(record), text=True, capture_output=True)
    success = "起票記録一致" if args else "Draft候補"
    if (run.stdout.strip(), run.returncode) != (expected, int(expected != success)):
        sys.exit(f"失敗 {name} {run.stdout} {run.stderr}")
    print(name, expected)


for name, changes, expected in cases:
    check(name, base | changes, expected)

app = dict(issue, html_url=f"https://github.com/{repo}_App/issues/123", node_id="I_app")
for name, changes, expected in [
    ("Library", {}, "起票記録一致"),
    ("App", dict(repository=repo + "_App", creation=creation | app, github_issue=app), "起票記録一致"),
    ("起票操作なし", dict(creation=None), "起票記録不足"),
    ("参照空白", dict(creation=dict(creation, operation_ref="  ")), "起票記録不足"),
    ("許可参照なし", dict(creation=dict(creation, permission_ref=None)), "起票記録不足"),
    ("読み戻しなし", dict(github_issue=None), "起票記録不足"),
    ("未照合", dict(origin_checked=False), "起票元未確認"),
    ("許可なし", dict(isolated_authorized=False), "隔離・権限未確認"),
    ("実行IDなし", dict(creation=dict(creation, run_id="")), "起票記録不足"),
    ("別実行", dict(run_id="E2N-D-20270102-0900"), "別実行"),
    ("別リポジトリ", dict(repository=repo + "_App"), "対象Issue不一致"),
    ("別番号", dict(issue_number=124), "対象Issue不一致"),
    ("PRの混入", dict(github_issue=dict(issue, pull_request={})), "対象Issue不一致"),
    ("別URL", dict(github_issue=app), "起票結果不一致"),
    ("別ID", dict(github_issue=dict(issue, node_id="I_other")), "起票結果不一致"),
    ("別日時", dict(github_issue=dict(issue, created_at="2027-01-01T00:03:11Z")), "起票結果不一致"),
    ("無効日時", dict(github_issue=dict(issue, created_at="2027-02-30T00:00:00Z"),
                   creation=dict(creation, created_at="2027-02-30T00:00:00Z")), "起票日時不正"),
]:
    check("着手前 " + name, origin | changes, expected, "--check-origin")
    check("投稿前 " + name, base | changes, "Draft候補" if expected == "起票記録一致" else expected)

legacy = {k: v for k, v in base.items() if k not in origin or k == "isolated_authorized"}
check("旧形式の権限フラグだけでは停止", legacy, "起票記録不足")
check("起票記録だけでは投稿不可", origin, "契約要相談")
