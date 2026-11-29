using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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

    static object Invoke(Component manager, string method)
    {
        MethodInfo info = ManagerType.GetMethod(method);
        Assert.IsNotNull(info, "Missing method: " + method);
        return info.Invoke(manager, null);
    }

    static object Get(Component manager, string property)
    {
        PropertyInfo info = ManagerType.GetProperty(property);
        Assert.IsNotNull(info, "Missing property: " + property);
        return info.GetValue(manager);
    }

    static string Snapshot(Component manager)
    {
        return Invoke(manager, "DebugSnapshot") as string ?? "no snapshot";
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
        Assert.AreEqual("Playing", Get(gm, "State").ToString(), Snapshot(gm));

        Invoke(gm, "DebugForceLose");
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual("Defeat", Get(gm, "State").ToString(), "Expected GAME OVER after player death. " + Snapshot(gm));
    }
}
