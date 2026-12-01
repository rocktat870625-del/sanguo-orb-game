#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// 五行相克实战验证：用 game 的真实伤害计算入口，确认每个副本敌人元素下，
// 只有「对应/相克」元素的武将能造成伤害，其余武将伤害为 0。
public static class SanguoElementCombatTest
{
    const string SCENE = "Assets/Scenes/SanguoOrb.unity";

    public static void Verify()
    {
        EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
        var game = Object.FindObjectOfType<SanguoOrbGame>();
        if (game == null) { Debug.LogError("ELEM TEST: no game"); return; }

        SanguoElements.Reset();
        // 队伍：0赵云金 1关羽木 2张飞火 3黄忠水 4马超土
        // 敌金：可攻 = 金(赵云) + 火克金(张飞)；木/水/土 不可攻
        game.DebugSetDungeon(0, 0);
        int gold = game.DebugHeroDamage(0), fire = game.DebugHeroDamage(2),
            wood = game.DebugHeroDamage(1), water = game.DebugHeroDamage(3), earth = game.DebugHeroDamage(4);
        Debug.Log("ELEM TEST 敌金(第1局): 赵云金=" + gold + " 张飞火=" + fire +
                  " | 关羽木=" + wood + " 黄忠水=" + water + " 马超土=" + earth);

        // 敌水(第3局)：可攻 = 水(黄忠) + 土克水(马超)；金/木/火 不可攻
        game.DebugSetDungeon(0, 2);
        int wGold = game.DebugHeroDamage(0), wWood = game.DebugHeroDamage(1),
            wFire = game.DebugHeroDamage(2), wWater = game.DebugHeroDamage(3), wEarth = game.DebugHeroDamage(4);
        Debug.Log("ELEM TEST 敌水(第3局): 黄忠水=" + wWater + " 马超土=" + wEarth +
                  " | 赵云金=" + wGold + " 关羽木=" + wWood + " 张飞火=" + wFire);

        // 敌木(第2局)：可攻 = 木(关羽) + 金克木(赵云)；火/水/土 不可攻
        game.DebugSetDungeon(0, 1);
        int mGold = game.DebugHeroDamage(0), mWood = game.DebugHeroDamage(1),
            mFire = game.DebugHeroDamage(2);
        Debug.Log("ELEM TEST 敌木(第2局): 赵云金=" + mGold + " 关羽木=" + mWood + " | 张飞火=" + mFire);

        int d1, d15, hpTmp, atkTmp, cdTmp;
        SanguoStages.Stats(0, 6, out hpTmp, out atkTmp, out d1, out cdTmp);
        SanguoStages.Stats(14, 6, out hpTmp, out atkTmp, out d15, out cdTmp);
        Debug.Log("ELEM TEST def 第1关=" + d1 + " 第15关=" + d15 + " == DONE ==");
        SanguoElements.Reset();
    }
}
#endif
