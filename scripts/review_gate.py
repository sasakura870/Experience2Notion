"""独立レビューの記録を検査する。GitHub や作業ツリーには書き込まない。"""
import json
import re
import sys


def text(value):
    return isinstance(value, str) and bool(value.strip())


def sha(value):
    return text(value) and re.fullmatch("[0-9a-f]{40}", value)


def key_id(value):
    if not text(value):
        return None
    key = value.strip().lower()
    return key if re.fullmatch(r"(library|app)/[a-z0-9_-]+/[a-z0-9_-]+", key) else None


def history_keys(record):
    history = record.get("history")
    if not isinstance(history, dict) or history.get("confirmed") is not True:
        return None
    for field in ("run_id", "pr"):
        if not text(record.get(field)) or history.get(field) != record[field]:
            return None
    rounds = history.get("rounds")
    if (not isinstance(rounds, list) or type(history.get("used")) is not int
            or len(rounds) != history["used"] or history.get("pending") is not False):
        return None
    if history.get("mode") != ("resume" if rounds else "initial"):
        return None
    cursor = history.get("initial_head")
    seen = set()
    for entry in rounds:
        if not isinstance(entry, dict) or not sha(cursor) or entry.get("before") != cursor:
            return None
        if not sha(entry.get("after")) or entry["after"] == cursor:
            return None
        cursor = entry["after"]
        keys = entry.get("keys")
        if not isinstance(keys, list) or not keys:
            return None
        for raw in keys:
            key = key_id(raw)
            if not key or key in seen:
                return None
            seen.add(key)
    return seen if cursor == record["head"] else None


def pair_verified(record):
    pair = record.get("heads")
    if not isinstance(pair, dict) or set(pair) != {"library", "app"}:
        return False
    if not all(map(sha, pair.values())) or record.get("target") not in ("library", "app"):
        return False
    if pair[record["target"]] != record["head"] or record.get("review_heads") != pair:
        return False
    actual = record.get("app_ci_library")
    if not sha(actual) or record.get("app_ci_head") != pair["app"]:
        return False
    if record.get("app_ci") != "success" or record.get("library_ci_head") != pair["library"]:
        return False
    if record.get("library_ci") != "success":
        return False
    return actual == pair["library"] or (
        record.get("joint_heads") == pair and record.get("joint_result") == "success")


def decide(record):
    if not isinstance(record, dict):
        return "記録不備"
    head = record.get("head")
    if not sha(head):
        return "対象不明"
    if record.get("ci_head") != head or record.get("ci") in ("pending", "queued", "in_progress"):
        return "対象CIの成功待ち"
    if record.get("ci") != "success":
        return "CI失敗または不明"
    if record.get("review_head") != head or record.get("independent") is not True:
        return "独立レビュー待ち"
    if not pair_verified(record):
        return "共同検証待ち"
    if not text(record.get("pr")) or not re.fullmatch(record["target"] + r"#[1-9][0-9]*", record["pr"]):
        return "対象不明"
    seen = history_keys(record)
    if seen is None:
        return "履歴不明"
    findings = record.get("findings")
    if not isinstance(findings, list) or not text(record.get("out_of_scope")):
        return "記録不備"
    if record.get("unverified") != [] or record.get("contract_safe") is not True:
        return "要相談"
    current = set()
    for finding in findings:
        if not isinstance(finding, dict) or not all(text(finding.get(k)) for k in
                ("key", "location", "evidence", "impact", "check")):
            return "記録不備"
        key = key_id(finding["key"])
        if not key:
            return "記録不備"
        if key in seen or key in current:
            return "同一指摘・人間へ引き継ぎ"
        current.add(key)
        if finding.get("kind") != "test_gap" or finding.get("reproduced") is not True:
            return "要相談"
    if not findings:
        return "人間の承認待ち"
    if record["history"]["used"] >= 2:
        return "上限・人間へ引き継ぎ"
    if record.get("authorized") is not True:
        return "要相談"
    return "テスト修正候補"


if __name__ == "__main__":
    try:
        result = decide(json.load(sys.stdin))
    except ValueError:
        result = "記録不備"
    print(result)
    sys.exit(0 if result == "テスト修正候補" else 1)
