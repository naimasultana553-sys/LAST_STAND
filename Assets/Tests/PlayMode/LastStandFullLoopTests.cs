using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class LastStandFullLoopTests
{
    const string ScenePath = "Assets/LastStand/Scenes/LastStand.unity";

    [UnitySetUp]
    public IEnumerator LoadScene()
    {
        yield return SceneManager.LoadSceneAsync(ScenePath);
        yield return null;
    }

    static Type ManagerType => Type.GetType("LastStand.GameManager, Assembly-CSharp");
    static Type PlayerType => Type.GetType("LastStand.PlayerController, Assembly-CSharp");

    static object Invoke(Component manager, string method)
    {
        MethodInfo info = manager.GetType().GetMethod(method);
        Assert.IsNotNull(info, "Missing method: " + method);
        return info.Invoke(manager, null);
    }

    static object Get(object target, string property)
    {
        Assert.IsNotNull(target, "Cannot read " + property + " from null");
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        PropertyInfo info = target.GetType().GetProperty(property, flags);
        if (info != null)
            return info.GetValue(target);

        FieldInfo field = target.GetType().GetField(property, flags);
        Assert.IsNotNull(field, "Missing property or field: " + property);
        return field.GetValue(target);
    }

    static int Field(object target, string name)
    {
        FieldInfo info = target.GetType().GetField(name);
        Assert.IsNotNull(info, "Missing field: " + name);
        return Convert.ToInt32(info.GetValue(target));
    }

    static string Snapshot(Component manager)
    {
        return Invoke(manager, "DebugSnapshot") as string ?? "no snapshot";
    }

    static GameObject FindObjectAnywhere(string name)
    {
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.name == name && go.scene.IsValid())
                return go;
        return null;
    }

    static bool HasParent(Transform transform, string parentName)
    {
        while (transform != null)
        {
            if (transform.name == parentName)
                return true;
            transform = transform.parent;
        }
        return false;
    }

    static Button FindButton(string panelName, string buttonName)
    {
        foreach (Button button in Resources.FindObjectsOfTypeAll<Button>())
            if (button.name == buttonName && button.gameObject.scene.IsValid() &&
                button.gameObject.activeInHierarchy && HasParent(button.transform, panelName))
                return button;
        return null;
    }

    [UnityTest]
    public IEnumerator MenuButtonsWork()
    {
        Type type = ManagerType;
        Assert.IsNotNull(type, "LastStand.GameManager type missing from Assembly-CSharp");

        Component gm = UnityEngine.Object.FindFirstObjectByType(type) as Component;
        Assert.IsNotNull(gm, "GameManager missing from built scene");

        Array waves = Get(gm, "waves") as Array;
        Assert.IsNotNull(waves, "Wave definitions missing from built scene");
        Assert.AreEqual(3, waves.Length, "Expected three waves");
        object finalWave = waves.GetValue(waves.Length - 1);
        int finalCount = Field(finalWave, "shamblers") + Field(finalWave, "runners") +
                         Field(finalWave, "brutes") + Field(finalWave, "females");
        Assert.AreEqual(10, finalCount, "Final wave should contain ten infected");

        GameObject settingsPanel = FindObjectAnywhere("SettingsPanel");
        Assert.IsNotNull(settingsPanel, "SettingsPanel missing from built scene");

        Button homeSettings = FindButton("HomePanel", "Button_SETTINGS");
        Assert.IsNotNull(homeSettings, "Home SETTINGS button missing or inactive");
        homeSettings.onClick.Invoke();
        yield return null;
        Assert.IsTrue(settingsPanel.activeSelf, "SETTINGS button did not open the panel");

        Button back = FindButton("SettingsPanel", "Button_BACK");
        Assert.IsNotNull(back, "Settings BACK button missing or inactive");
        back.onClick.Invoke();
        yield return null;
        Assert.IsFalse(settingsPanel.activeSelf, "BACK button did not close the panel");

        Button start = FindButton("HomePanel", "Button_START");
        Assert.IsNotNull(start, "START button missing or inactive");
        start.onClick.Invoke();
        yield return new WaitForSeconds(1f);
        Assert.AreEqual("Approach", Get(gm, "State").ToString(), "START did not begin the approach. " + Snapshot(gm));

        Invoke(gm, "DebugEnterMansion");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual("Playing", Get(gm, "State").ToString(), "Mansion entry did not begin the fight. " + Snapshot(gm));

        Invoke(gm, "PauseGame");
        yield return null;
        GameObject pausePanel = FindObjectAnywhere("PausePanel");
        Assert.IsNotNull(pausePanel, "PausePanel missing from built scene");
        Assert.IsTrue(pausePanel.activeSelf, "Pause did not show the pause panel");

        Button resume = FindButton("PausePanel", "Button_RESUME");
        Assert.IsNotNull(resume, "RESUME button missing or inactive");
        resume.onClick.Invoke();
        yield return null;
        Assert.AreEqual("Playing", Get(gm, "State").ToString(), "RESUME button did not resume the run. " + Snapshot(gm));
        Assert.IsFalse(pausePanel.activeSelf, "RESUME button did not hide the pause panel");
    }

    [UnityTest]
    public IEnumerator ApproachDoorWalkThrough()
    {
        Component gm = UnityEngine.Object.FindFirstObjectByType(ManagerType) as Component;
        Assert.IsNotNull(gm, "GameManager missing from built scene");

        Invoke(gm, "StartGame");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual("Approach", Get(gm, "State").ToString(), Snapshot(gm));

        object approach = Get(gm, "approach");
        Assert.IsNotNull(approach, "ApproachEnvironment missing from built scene");
        Assert.IsTrue(Convert.ToBoolean(Get(approach, "IsActive")), "Approach zone did not activate");

        Assert.IsFalse(Convert.ToBoolean(Get(gm, "transitioning")), "Start transition did not finish. " + Snapshot(gm));

        Invoke(gm, "DebugOpenDoor");
        yield return new WaitForSeconds(3.7f);
        object door = Get(approach, "door");
        Assert.IsNotNull(door, "MansionDoor missing from approach");
        Assert.IsTrue(Convert.ToBoolean(Get(door, "IsOpen")), "Door did not finish opening");

        Transform exit = Get(approach, "exitPoint") as Transform;
        Component player = UnityEngine.Object.FindFirstObjectByType(PlayerType) as Component;
        Assert.IsNotNull(exit, "Mansion exit point missing");
        Assert.IsNotNull(player, "PlayerController missing from built scene");
        CharacterController character = player.GetComponent<CharacterController>();
        if (character != null) character.enabled = false;
        player.transform.position = exit.position;
        if (character != null) character.enabled = true;
        yield return null;
        float distance = Vector3.Distance(player.transform.position, exit.position);
        Assert.Less(distance, 0.5f, "Player did not stay at the mansion exit. player=" + player.transform.position + " exit=" + exit.position);
        yield return new WaitForSeconds(1.2f);

        Assert.AreEqual("Playing", Get(gm, "State").ToString(), "Walking through the door did not start the fight. " + Snapshot(gm));
        Assert.Less(Convert.ToSingle(Get(gm, "Elapsed")), 2f, "Run timer should reset at mansion entry. " + Snapshot(gm));
    }

    [UnityTest]
    public IEnumerator FullLoop()
    {
        Type type = ManagerType;
        Assert.IsNotNull(type, "LastStand.GameManager type missing from Assembly-CSharp");

        Component gm = UnityEngine.Object.FindFirstObjectByType(type) as Component;
        Assert.IsNotNull(gm, "GameManager missing from built scene");
        Assert.AreEqual("Home", Get(gm, "State").ToString(), Snapshot(gm));

        Invoke(gm, "StartGame");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual("Approach", Get(gm, "State").ToString(), Snapshot(gm));

        Invoke(gm, "DebugEnterMansion");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual("Playing", Get(gm, "State").ToString(), Snapshot(gm));

        yield return new WaitForSeconds(4f);

        float deadline = Time.realtimeSinceStartup + 75f;
        while (Get(gm, "State").ToString() == "Playing" && Time.realtimeSinceStartup < deadline)
        {
            Invoke(gm, "DebugKillAllZombies");
            yield return new WaitForSeconds(0.4f);
        }

        Assert.AreEqual("Victory", Get(gm, "State").ToString(), "Expected SURVIVOR after all waves. " + Snapshot(gm));
        Assert.AreEqual(3, Convert.ToInt32(Get(gm, "WavesCleared")), Snapshot(gm));

        Invoke(gm, "RestartRun");
        yield return new WaitForSeconds(3f);
        gm = UnityEngine.Object.FindFirstObjectByType(type) as Component;
        Assert.IsNotNull(gm, "GameManager missing after restart");
        Assert.AreEqual("Approach", Get(gm, "State").ToString(), "Restart should replay the approach. " + Snapshot(gm));

        Invoke(gm, "DebugEnterMansion");
        yield return new WaitForSeconds(1f);
        Assert.AreEqual("Playing", Get(gm, "State").ToString(), Snapshot(gm));

        Invoke(gm, "DebugForceLose");
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual("Defeat", Get(gm, "State").ToString(), "Expected GAME OVER after player death. " + Snapshot(gm));
    }

    [UnityTest]
    public IEnumerator MansionChapterContinueAndEscape()
    {
        Component gm = UnityEngine.Object.FindFirstObjectByType(ManagerType) as Component;
        Assert.IsNotNull(gm, "GameManager missing from built scene");

        Invoke(gm, "StartGame");
        yield return new WaitForSeconds(1f);
        Invoke(gm, "DebugEnterMansion");
        yield return new WaitForSeconds(1f);
        Invoke(gm, "DebugForceWin");
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual("Victory", Get(gm, "State").ToString(), Snapshot(gm));

        Button cont = FindButton("VictoryPanel", "Button_CONTINUE");
        Assert.IsNotNull(cont, "CONTINUE button missing or inactive on SURVIVOR screen");
        cont.onClick.Invoke();
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual("Chapter", Get(gm, "State").ToString(), "CONTINUE did not start the chapter. " + Snapshot(gm));
        Assert.AreEqual("FoyerClear", Invoke(gm, "DebugChapterStage"), Snapshot(gm));

        object chapter = Get(gm, "chapter");
        Assert.IsNotNull(chapter, "MansionChapter missing from built scene");
        GameObject chapterRoot = Get(chapter, "root") as GameObject;
        Assert.IsNotNull(chapterRoot, "Chapter root missing");
        Assert.IsTrue(chapterRoot.activeSelf, "Chapter root should stay active for its NavMesh");

        for (int i = 0; i < 8; i++)
        {
            Invoke(gm, "DebugAdvanceChapter");
            yield return null;
        }

        Assert.AreEqual("Escaped", Get(gm, "State").ToString(), "Chapter did not reach ESCAPED. " + Snapshot(gm));
        GameObject victoryPanel = FindObjectAnywhere("VictoryPanel");
        Assert.IsNotNull(victoryPanel, "VictoryPanel missing after escape");
        Assert.IsTrue(victoryPanel.activeSelf, "ESCAPED panel was not shown");
    }
}
