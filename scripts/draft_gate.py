"""外部通信や書き込みを行わず、直前に確認した記録を判定する。"""
import json
import sys


def decide(record):
    if not isinstance(record, dict):
        return "入力不備"
    for key, reason in [
        ("isolated_authorized", "隔離・権限未確認"),
        ("contract_safe", "契約要相談"),
        ("verified", "両方の検証未完了"),
        ("fresh_search", "再検索が必要"),
        ("unique", "重複または結果不明"),
    ]:
        if record.get(key) is not True:
            return reason

    used = record.get("used")
    needed = record.get("needed")
    if type(used) is not int or used < 0 or type(needed) is not int or needed not in (1, 2):
        return "枠不明"
    if used + needed > 3:
        return "上限超過"

    evidence = {"bug": ("failed_before", "passed_after"),
                "maintenance": ("benefit", "preserved")}
    for kind, keys in evidence.items():
        if record.get("kind") == kind and all(record.get(k) is True for k in keys):
            return "Draft候補"
    return "根拠不足"


if __name__ == "__main__":
    try:
        result = decide(json.load(sys.stdin))
    except ValueError:
        result = "入力不備"
    print(result)
    sys.exit(0 if result == "Draft候補" else 1)
