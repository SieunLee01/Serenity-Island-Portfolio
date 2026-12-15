using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>대사의 {PLAYER} 치환(조사 포함)과 대사 데이터에 "플레이어"가 남아 있지 않은지 검사.</summary>
public class PlayerNameTextTests
{
    private static Type T(string name) => Type.GetType(name + ", Assembly-CSharp");

    private static string Replace(string text, string name) =>
        (string)T("DialogueManager").GetMethod("ReplacePlayer", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { text, name });

    [Test]
    public void ReplacePlayer_FixesJosaByBatchim()
    {
        Assert.AreEqual("지민은 광장을 둘러본다.", Replace("{PLAYER}는 광장을 둘러본다.", "지민"));
        Assert.AreEqual("하나는 광장을 둘러본다.", Replace("{PLAYER}는 광장을 둘러본다.", "하나"));
        Assert.AreEqual("사라는 잠시 지민을 바라본다.", Replace("사라는 잠시 {PLAYER}를 바라본다.", "지민"));
        Assert.AreEqual("사라는 잠시 하나를 바라본다.", Replace("사라는 잠시 {PLAYER}를 바라본다.", "하나"));
        Assert.AreEqual("지민 선장님!", Replace("{PLAYER} 선장님!", "지민"));
        Assert.AreEqual("Alex는 웃는다.", Replace("{PLAYER}는 웃는다.", "Alex"));
    }

    [UnityTest]
    public IEnumerator DialogueScripts_HaveNoHardcodedPlayerWord()
    {
        // 대사 키는 switch 문에만 있으므로 소스에서 case "키" 를 읽어온다
        var src = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Scripts/Dialogue/DialogueDatabase.cs"));
        var get = T("DialogueDatabase").GetMethod("GetDialogueScript", BindingFlags.Public | BindingFlags.Static);
        int checkedLines = 0;
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(src, "case \"([^\"]+)\":"))
        {
            string key = m.Groups[1].Value;
            if (!(get.Invoke(null, new object[] { key }) is IList list)) continue;
            foreach (var line in list)
            {
                var sentence = (string)line.GetType().GetField("sentence").GetValue(line);
                StringAssert.DoesNotContain("플레이어", sentence, $"'{key}' 대사에 '플레이어'가 그대로 들어 있음");
                checkedLines++;
            }
        }
        Assert.Greater(checkedLines, 50, "대사 데이터를 찾지 못함");
        yield return null;
    }
}
