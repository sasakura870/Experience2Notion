"""合成した差分と履歴だけを使い、承認・投稿を行わずに検証する。"""
import unittest

from review_gate import decide


SHA = "a" * 40
GAP = dict(key="library/book/date-absent", kind="test_gap", reproduced=True,
           location="BookTests.cs:12", evidence="- Assert.Null(page.Date)",
           impact="日付欠落の回帰を検出できない", check="固定応答で日付なしを再現")
BREAK = dict(key="app/restaurant/auth", kind="contract", reproduced=True,
             location="CreateRestaurantPageFunction.cs:43",
             evidence="- AuthorizationLevel.Function\n+ AuthorizationLevel.Anonymous",
             impact="認可なしで呼び出せる", check="HttpTriggerの引数を比較")


def review(**changes):
    record = dict(head=SHA, ci_head=SHA, review_head=SHA, ci="success",
                  independent=True, authorized=True, contract_safe=True,
                  findings=[GAP], rounds=[], unverified="実ホストは未確認")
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
        new = "b" * 40
        self.assertEqual(review(head=new), "対象CIの成功待ち")
        self.assertEqual(review(head=new, ci_head=new), "独立レビュー待ち")
        self.assertEqual(review(head=new, ci_head=new, review_head=new,
                                rounds=[[GAP["key"]]], findings=[]), "人間の承認待ち")
        for ci in ("failure", "pending", "cancelled", "skipped"):
            self.assertEqual(review(ci=ci), "対象CIの成功待ち")

    def test_repetition_and_limit(self):
        self.assertEqual(review(rounds=[[GAP["key"]]], findings=[dict(GAP, location="BookTests.cs:23")]),
                         "同一指摘・人間へ引き継ぎ")
        self.assertEqual(review(rounds=[["first"]]), "テスト修正候補")
        self.assertEqual(review(rounds=[["first"], ["second"]]), "上限・人間へ引き継ぎ")

    def test_invalid_input_stops(self):
        self.assertEqual(review(rounds=None), "履歴不明")
        self.assertEqual(review(unverified=""), "記録不備")
        self.assertEqual(review(head=None), "対象不明")
        for key in ("key", "location", "evidence", "impact", "check"):
            self.assertEqual(review(findings=[dict(GAP, **{key: ""})]), "記録不備")


if __name__ == "__main__":
    unittest.main()
