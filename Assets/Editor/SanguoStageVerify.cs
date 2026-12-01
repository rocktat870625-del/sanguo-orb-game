#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Collections.Generic;

// 验证 30 关 × 7 小关推进：用真实战斗逻辑打通第一关 7 局，检查敌将切换与存档。
public static class SanguoStageVerify
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";

    static bool StepCoroutine(IEnumerator it, ref int guard)
    {
        while (it.MoveNext())
        {
            var child = it.Current as IEnumerator;
            if (child != null) { if (!StepCoroutine(child, ref guard)) return false; }
            if (++guard > 20000) return false;
        }
        return true;
    }

    public static void Verify()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        if (game == null) { Debug.LogError("VERIFY: no game"); return; }
        PlayerPrefs.DeleteKey(SanguoStages.SAVE_KEY);
        PlayerPrefs.DeleteKey(SanguoProgress.LEVEL_KEY);
        PlayerPrefs.DeleteKey(SanguoProgress.XP_KEY);
        SanguoCards.ResetAll();

        int cleared = 0, guard = 0;
        for (int round = 0; round < 7 && guard < 500; round++)
        {
            game.DebugSetStage(0, round);
            int steps = 0;
            while (!game.IsComplete && steps < 120 && guard++ < 500)
            {
                var move = game.FindReplayMove();
                if (move == null)
                {
                    int[] all = new int[30];
                    for (int i = 0; i < 30; i++) all[i] = Random.Range(0, 6);
                    game.DebugSetBoard(all);
                    continue;
                }
                game.DebugPath(move.ToArray());
                var it = game.ReplayMove(move);
                int g2 = 0; StepCoroutine(it, ref g2);
                steps++;
            }
            bool win = game.IsComplete;
            int prog = PlayerPrefs.GetInt(SanguoStages.SAVE_KEY, 0);
            Debug.Log("VERIFY sub=" + (round + 1) + " win=" + win + " steps=" + steps +
                      " hero=" + SanguoStages.NAMES[SanguoStages.HeroOfSub(0, round)] +
                      " saved=" + prog + " hp=" + game.EnemyHP + "/" + game.EnemyMaxHP +
                      " Lv=" + game.PlayerLevel + " xp=" + game.PlayerXp + " teamMax=" + game.TeamMaxHP);
            if (win) cleared++;
        }

        // 验证 Continue 推进：从第 1 关第 7 局赢后应进入第 2 关第 1 局
        game.DebugSetStage(0, 6);
        game.DebugWin();
        game.Continue();
        Debug.Log("VERIFY CONTINUE stage=" + game.StageIndex + " sub=" + game.SubIndex + " (expect 1/0)");

        // 验证关卡表覆盖：30 关 × 7 局，主帅关第 30 关为曹操
        int bad = 0;
        for (int s = 0; s < 30; s++)
            for (int sub = 0; sub < 7; sub++)
            {
                int h = SanguoStages.HeroOfSub(s, sub);
                int hp, atk, cd;
                SanguoStages.Stats(s, sub, out hp, out atk, out cd);
                if (h < 0 || h >= SanguoStages.NAMES.Length || hp <= 0 || atk <= 0 || cd <= 0) bad++;
            }
        // 升级验证：7 局打完应升到 Lv.2 以上且血上限提高；再灌大经验验证无等级上限
        int lv = game.PlayerLevel;
        int savedLv = SanguoProgress.Level, savedXp = SanguoProgress.Xp;
        int ups = SanguoProgress.Grant(1000000);
        Debug.Log("VERIFY LV after7=" + lv + " teamMax=" + game.TeamMaxHP +
                  " noCapLevel=" + SanguoProgress.Level + " ups=" + ups +
                  " needL1=" + SanguoProgress.XpNeed(1) + " needL20=" + SanguoProgress.XpNeed(20) +
                  " hpL20=" + SanguoProgress.MaxHP(20));
        PlayerPrefs.SetInt(SanguoProgress.LEVEL_KEY, savedLv);
        PlayerPrefs.SetInt(SanguoProgress.XP_KEY, savedXp);
        PlayerPrefs.Save();

        // 难度递增验证：主线攻防随关数上升，第15关起跳升；副本五行相克覆盖
        int a1, d1, a14, d14, a15, d15, a30, d30, hpTmp, cdTmp;
        SanguoStages.Stats(0, 6, out hpTmp, out a1, out d1, out cdTmp);
        SanguoStages.Stats(13, 6, out hpTmp, out a14, out d14, out cdTmp);
        SanguoStages.Stats(14, 6, out hpTmp, out a15, out d15, out cdTmp);
        SanguoStages.Stats(29, 6, out hpTmp, out a30, out d30, out cdTmp);
        int canAttackCount = 0, totalPairs = 0;
        for (int e = 0; e < 5; e++)
            for (int h = 0; h < 5; h++)
            {
                totalPairs++;
                if (SanguoElements.CanAttack(SanguoElements.HERO_ELEMENT[h], e)) canAttackCount++;
            }
        int dhp, datk, ddef, dcd, dAtk1, dDef1, dAtk9, dDef9;
        SanguoElements.Stats(0, out dhp, out dAtk1, out dDef1, out dcd);
        SanguoElements.Stats(9, out dhp, out dAtk9, out dDef9, out dcd);
        // 副本新结构验证：10 局、第10局 Boss、水行只有水+土(克水)可攻、每日上限5次
        SanguoElements.Reset(); SanguoElements.ResetDaily();
        bool boss9 = SanguoElements.IsBoss(9), boss8 = SanguoElements.IsBoss(8);
        int waterSub = -1;
        for (int s = 0; s < SanguoElements.SUBS; s++) if (SanguoElements.EnemyElement(s) == 2 && waterSub < 0) waterSub = s;
        bool waterSelf = SanguoElements.CanAttack(2, 2), waterEarth = SanguoElements.CanAttack(4, 2);
        bool waterGold = SanguoElements.CanAttack(0, 2), waterWood = SanguoElements.CanAttack(1, 2), waterFire = SanguoElements.CanAttack(3, 2);
        bool c1 = SanguoElements.CanChallenge; SanguoElements.UseChallenge(); SanguoElements.UseChallenge();
        int used2 = SanguoElements.TodayUsed;
        SanguoElements.UseChallenge(); SanguoElements.UseChallenge(); SanguoElements.UseChallenge();
        bool c6 = SanguoElements.CanChallenge;
        SanguoElements.ResetDaily();
        Debug.Log("VERIFY DIFF atk " + a1 + "→" + a14 + "→" + a15 + "(跳升)→" + a30 +
                  " def " + d1 + "→" + d14 + "→" + d15 + "(跳升)→" + d30 +
                  " hpLv1=" + SanguoProgress.MaxHP(1) + " hpLv10=" + SanguoProgress.MaxHP(10) +
                  " 五行相克可攻组合=" + canAttackCount + "/" + totalPairs +
                  " 副本 subs=" + SanguoElements.SUBS + " boss9=" + boss9 + " boss8=" + boss8 +
                  " waterSub=" + (waterSub + 1) + " 水可攻[水=" + waterSelf + " 土=" + waterEarth +
                  " 金=" + waterGold + " 木=" + waterWood + " 火=" + waterFire + "]" +
                  " 副本攻防 第1局" + dAtk1 + "/" + dDef1 + "→第10局Boss" + dAtk9 + "/" + dDef9 +
                  " 每日 c1=" + c1 + " used2=" + used2 + " c6=" + c6);

        // 卡牌合成链验证：升 2/3/4 级分别要 1/2/3 张，同级攻击倍率递增
        SanguoCards.ResetAll();
        int gid = 1; // 关羽
        string chain = "Lv" + SanguoCards.Level(gid) + "×" + SanguoCards.Count(gid);
        for (int target = 2; target <= 4; target++)
        {
            int need = SanguoCards.Need(gid);
            SanguoCards.SetCard(gid, SanguoCards.Level(gid), SanguoCards.Count(gid) + need);
            bool ok = SanguoCards.Fuse(gid);
            chain += " → Lv" + SanguoCards.Level(gid) + "×" + SanguoCards.Count(gid) + (ok ? "+" : "!");
        }
        float mul4 = SanguoCards.HeroMul(SanguoCards.ELEMENT[gid]);
        SanguoCards.ResetAll();
        float mul1 = SanguoCards.HeroMul(SanguoCards.ELEMENT[gid]);

        // 抽卡扣费：单抽 100 / 十连 1000 且送 2（实发 12 张）
        SanguoCards.AddSouls(3000);
        int soul0 = SanguoCards.Souls;
        SanguoCards.Draw(1);
        int soul1 = SanguoCards.Souls;
        SanguoCards.ResetAll(); SanguoCards.AddSouls(3000);
        int before10 = -1;
        for (int i = 0; i < SanguoCards.CARD_COUNT; i++) before10 += SanguoCards.Count(i);
        int grant10 = SanguoCards.Draw(10);
        int soul2 = SanguoCards.Souls;
        int after10 = -1;
        for (int i = 0; i < SanguoCards.CARD_COUNT; i++) after10 += SanguoCards.Count(i);

        // 卖卡定价：知名度（稀有度）递增、等级越高卖价越高
        SanguoCards.ResetAll();
        SanguoCards.SetCard(0, 1, 1);   // 赵云 传说 Lv1
        SanguoCards.SetCard(1, 2, 2);   // 关羽 传说 Lv2
        int soldierId = -1, deputyId = -1, bossId = -1;
        for (int i = 0; i < SanguoCards.CARD_COUNT; i++)
        {
            if (SanguoCards.RARITY[i] == "普通" && soldierId < 0) soldierId = i;
            if (SanguoCards.RARITY[i] == "精良" && deputyId < 0) deputyId = i;
            if (SanguoCards.RARITY[i] == "史诗" && bossId < 0) bossId = i;
        }
        SanguoCards.SetCard(soldierId, 1, 1);
        SanguoCards.SetCard(deputyId, 1, 1);
        SanguoCards.SetCard(bossId, 1, 1);
        int pSoldier = SanguoCards.SellPrice(soldierId), pDeputy = SanguoCards.SellPrice(deputyId);
        int pBoss = SanguoCards.SellPrice(bossId), pLegend = SanguoCards.SellPrice(0);
        int pLegend2 = SanguoCards.SellPrice(1);
        int soulsBeforeSell = SanguoCards.Souls;
        int gotSell = SanguoCards.Sell(1);
        int soulsAfterSell = SanguoCards.Souls;
        int afterSellCt = SanguoCards.Count(1);

        // 纯随机掉落：1000 次判定，统计掉率与四类武将覆盖（我方/小兵/副将/主帅）
        SanguoCards.ResetAll();
        int drops = 0, cOur = 0, cSoldier = 0, cDeputy = 0, cBoss = 0;
        for (int k = 0; k < 1000; k++)
        {
            int d = SanguoCards.BossDrop(5);
            if (d < 0) continue;
            drops++;
            string rar = SanguoCards.RARITY[d];
            if (rar == "传说") cOur++;
            else if (rar == "普通") cSoldier++;
            else if (rar == "精良") cDeputy++;
            else cBoss++;
        }
        Debug.Log("VERIFY CARD chain=" + chain +
                  " mul1=" + mul1.ToString("F2") + " mul4=" + mul4.ToString("F2") +
                  " souls " + soul0 + "→" + soul1 + " (单抽100) " + soul2 + " (十连1000) " +
                  " grant10=" + grant10 + " cards " + before10 + "→" + after10 +
                  " sell价 普通" + pSoldier + "/精良" + pDeputy + "/史诗" + pBoss + "/传说Lv1:" + pLegend + "/传说Lv2:" + pLegend2 +
                  " sell关羽 +" + gotSell + " souls " + soulsBeforeSell + "→" + soulsAfterSell + " ct2→" + afterSellCt +
                  " pool=" + SanguoCards.CARD_COUNT + " drop1000=" + drops +
                  " 我方=" + cOur + " 小兵=" + cSoldier + " 副将=" + cDeputy + " 主帅=" + cBoss);
        SanguoCards.ResetAll();

        Debug.Log("VERIFY TABLE stages=30 subs=7 bad=" + bad +
                  " boss30=" + SanguoStages.NAMES[SanguoStages.BossOf(29)] +
                  " boss6=" + SanguoStages.NAMES[SanguoStages.BossOf(5)] +
                  " clearedSub=" + cleared + " == DONE == ");
    }
}
#endif
