"""独立レビューの記録を検査する。GitHub や作業ツリーには書き込まない。"""
import json
import re
import sys


def text(value):
    return isinstance(value, str) and bool(value.strip())


def valid_round(entry):
    return (isinstance(entry, list) and bool(entry)
            and all(text(key) and key == key.strip() for key in entry))


def decide(record):
    if not isinstance(record, dict):
        return "記録不備"
    head = record.get("head")
    if not text(head) or not re.fullmatch("[0-9a-f]{40}", head):
        return "対象不明"
    if record.get("ci_head") != head or record.get("ci") != "success":
        return "対象CIの成功待ち"
    if record.get("review_head") != head or record.get("independent") is not True:
        return "独立レビュー待ち"
    history = record.get("rounds")
    if not isinstance(history, list) or not all(map(valid_round, history)):
        return "履歴不明"
    findings = record.get("findings")
    if not isinstance(findings, list) or not text(record.get("unverified")):
        return "記録不備"
    seen = {key for group in history for key in group}
    current = set()
    for finding in findings:
        if not isinstance(finding, dict) or not all(text(finding.get(k)) for k in
                ("key", "location", "evidence", "impact", "check")):
            return "記録不備"
        key = finding["key"].strip()
        if key in seen or key in current:
            return "同一指摘・人間へ引き継ぎ"
        current.add(key)
        if finding.get("kind") != "test_gap" or finding.get("reproduced") is not True:
            return "要相談"
    if not findings:
        return "人間の承認待ち"
    if len(history) >= 2:
        return "上限・人間へ引き継ぎ"
    if record.get("authorized") is not True or record.get("contract_safe") is not True:
        return "要相談"
    return "テスト修正候補"


if __name__ == "__main__":
    try:
        result = decide(json.load(sys.stdin))
    except ValueError:
        result = "記録不備"
    print(result)
    sys.exit(0 if result == "テスト修正候補" else 1)
