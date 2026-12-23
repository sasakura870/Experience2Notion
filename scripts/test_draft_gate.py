"""架空の記録を実際の標準入力から渡し、理由と終了コードを照合する。"""
import json
from pathlib import Path
import subprocess
import sys

base = dict(isolated_authorized=True, contract_safe=True, verified=True,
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
for name, changes, expected in cases:
    run = subprocess.run([sys.executable, Path(__file__).with_name("draft_gate.py")],
                         input=json.dumps(base | changes), text=True, capture_output=True)
    if (run.stdout.strip(), run.returncode) != (expected, int(expected != "Draft候補")):
        sys.exit(f"失敗 {name}")
    print(name, expected)
