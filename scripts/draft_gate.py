"""外部通信や書き込みを行わず、直前に確認した記録を判定する。"""
import argparse
from datetime import datetime
import json
import sys


def check_origin(record):
    """起票操作の記録と、別に取得したGitHubの値を照合する。権限は付与しない。"""
    if not isinstance(record, dict):
        return "入力不備"
    if record.get("isolated_authorized") is not True:
        return "隔離・権限未確認"
    receipt = record.get("creation")
    issue = record.get("github_issue")
    if not isinstance(receipt, dict) or not isinstance(issue, dict):
        return "起票記録不足"
    for key in ("run_id", "operation_ref", "permission_ref", "node_id", "created_at", "html_url"):
        if not isinstance(receipt.get(key), str) or not receipt[key].strip():
            return "起票記録不足"
    if record.get("origin_checked") is not True:
        return "起票元未確認"
    if record.get("run_id") != receipt["run_id"]:
        return "別実行"
    repo = record.get("repository")
    number = record.get("issue_number")
    if (repo not in ("sasakura870/Experience2Notion", "sasakura870/Experience2Notion_App")
            or type(number) is not int or number <= 0
            or receipt["html_url"] != f"https://github.com/{repo}/issues/{number}"
            or "pull_request" in issue):
        return "対象Issue不一致"
    if any(receipt[k] != issue.get(k) for k in ("html_url", "node_id", "created_at")):
        return "起票結果不一致"
    try:
        created = datetime.strptime(receipt["created_at"], "%Y-%m-%dT%H:%M:%SZ")
    except ValueError:
        return "起票日時不正"
    if created.isoformat() + "Z" != receipt["created_at"]:
        return "起票日時不正"
    return "起票記録一致"


def decide(record):
    origin = check_origin(record)
    if origin != "起票記録一致":
        return origin
    for key, reason in [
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
    parser = argparse.ArgumentParser(allow_abbrev=False)
    parser.add_argument("--check-origin", action="store_true", help="実装前の起票記録だけを照合")
    args = parser.parse_args()
    try:
        record = json.load(sys.stdin)
        result = check_origin(record) if args.check_origin else decide(record)
    except ValueError:
        result = "入力不備"
    print(result)
    expected = "起票記録一致" if args.check_origin else "Draft候補"
    sys.exit(0 if result == expected else 1)
