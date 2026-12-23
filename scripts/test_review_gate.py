"""合成した差分と履歴だけを使い、承認・投稿を行わずに検証する。"""
import unittest
import json
from pathlib import Path

from review_gate import decide


SHA = "a" * 40
APP = "b" * 40
PAIR = dict(library=SHA, app=APP)
GAP = dict(key="library/book/date-absent", kind="test_gap", reproduced=True,
           location="BookTests.cs:12", evidence="- Assert.Null(page.Date)",
           impact="日付欠落の回帰を検出できない", check="固定応答で日付なしを再現")
BREAK = dict(key="app/restaurant/auth", kind="contract", reproduced=True,
             location="CreateRestaurantPageFunction.cs:43",
             evidence="- AuthorizationLevel.Function\n+ AuthorizationLevel.Anonymous",
             impact="認可なしで呼び出せる", check="HttpTriggerの引数を比較")


def history(*keys):
    commits = ["d" * 40, "c" * 40, SHA][2-len(keys):]
    rounds = [dict(before=commits[i], after=commits[i+1], keys=[key])
              for i, key in enumerate(keys)]
    return dict(confirmed=True, pr="library#123", run_id="run1",
                mode="resume" if keys else "initial", initial_head=commits[0],
                pending=False, used=len(keys), rounds=rounds)


def review(**changes):
    record = dict(head=SHA, ci_head=SHA, review_head=SHA, ci="success",
                  independent=True, authorized=True, contract_safe=True,
                  findings=[GAP], history=history(), unverified=[], out_of_scope="実ホスト",
                  heads=PAIR, review_heads=PAIR, target="library", run_id="run1",
                  pr="library#123", app_ci_library=SHA, app_ci_head=APP, app_ci="success",
                  library_ci_head=SHA, library_ci="success")
    return decide({**record, **changes})


class ReviewTest(unittest.TestCase):
    def test_only_reproduced_test_gap(self):
        self.assertEqual(review(), "テスト修正候補")
        self.assertEqual(review(findings=[GAP, BREAK]), "要相談")
        self.assertEqual(review(findings=[dict(GAP, reproduced=False)]), "要相談")
        for flag in ("authorized", "contract_safe"):
            self.assertEqual(review(**{flag: False}), "要相談")

    def test_no_self_approval(self):
        self.assertEqual(review(findings=[]), "人間の承認待ち")
        self.assertEqual(review(independent=False), "独立レビュー待ち")

    def test_fix_invalidates_old_checks(self):
        old = "c" * 40
        self.assertEqual(review(ci_head=old), "対象CIの成功待ち")
        self.assertEqual(review(review_head=old), "独立レビュー待ち")
        self.assertEqual(review(history=history(GAP["key"]), findings=[]), "人間の承認待ち")
        self.assertEqual(review(ci="pending"), "対象CIの成功待ち")
        for ci in ("failure", "cancelled", "skipped"):
            self.assertEqual(review(ci=ci), "CI失敗または不明")

    def test_repetition_and_limit(self):
        self.assertEqual(review(history=history(GAP["key"].upper()), findings=[dict(GAP, location="BookTests.cs:23")]),
                         "同一指摘・人間へ引き継ぎ")
        self.assertEqual(review(history=history("app/book/first")), "テスト修正候補")
        self.assertEqual(review(history=history("app/book/first", "app/book/second")), "上限・人間へ引き継ぎ")

    def test_untrusted_history(self):
        for bad in (dict(mode="resume"), dict(used=1), dict(pending=True), dict(pr="app#1"),
                    dict(initial_head=APP), dict(confirmed=False), dict(run_id="run2")):
            self.assertEqual(review(history={**history(), **bad}), "履歴不明")
        self.assertEqual(review(history=history("app/book/x", "APP/BOOK/X")), "履歴不明")
        broken = history("app/book/y")
        broken["rounds"][0]["before"] = APP
        self.assertEqual(review(history=broken), "履歴不明")

    def test_joint_verification(self):
        other = dict(app_ci_library="c" * 40)
        self.assertEqual(review(**other), "共同検証待ち")
        self.assertEqual(review(**other, joint_heads=PAIR, joint_result="success"), "テスト修正候補")
        self.assertEqual(review(**other, joint_heads=dict(PAIR, app=SHA), joint_result="success"), "共同検証待ち")
        for field in ("review_heads", "app_ci_library", "app_ci_head", "library_ci_head", "app_ci", "library_ci"):
            self.assertEqual(review(**{field: None}), "共同検証待ち")

    def test_documented_example(self):
        doc = Path(__file__).resolve().parents[1] / "docs" / "independent-review.md"
        example = json.loads(doc.read_text(encoding="utf-8").split("```json")[1].split("```")[0])
        self.assertEqual(decide(example), "テスト修正候補")

    def test_invalid_input_stops(self):
        self.assertEqual(review(history=None), "履歴不明")
        self.assertEqual(review(unverified=["共同検証未完了"]), "要相談")
        self.assertEqual(review(unverified="未検証"), "要相談")
        self.assertEqual(review(findings=[], contract_safe=False), "要相談")
        self.assertEqual(review(head=None), "対象不明")
        self.assertEqual(review(pr="app#123"), "対象不明")
        for key in ("key", "location", "evidence", "impact", "check"):
            self.assertEqual(review(findings=[dict(GAP, **{key: ""})]), "記録不備")


if __name__ == "__main__":
    unittest.main()
