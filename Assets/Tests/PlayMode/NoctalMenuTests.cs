using System.Collections;
using Noctal;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Page = Noctal.NoctalMenu.Page;

public class NoctalMenuTests
{
    NoctalMenu Menu => Object.FindObjectOfType<NoctalMenu>();
    int room, form;
    string scene;
    float music;

    [SetUp]
    public void Backup()
    {
        scene = PlayerPrefs.GetString("Noctal.Scene", "");
        room = PlayerPrefs.GetInt("Noctal.Room", -1);
        form = PlayerPrefs.GetInt("Noctal.Anima", -1);
        music = NoctalSettings.Music;
        PlayerPrefs.DeleteKey("Noctal.Room");
    }

    [TearDown]
    public void Restore()
    {
        Time.timeScale = 1;
        if (scene == "") PlayerPrefs.DeleteKey("Noctal.Scene"); else PlayerPrefs.SetString("Noctal.Scene", scene);
        if (room < 0) PlayerPrefs.DeleteKey("Noctal.Room"); else PlayerPrefs.SetInt("Noctal.Room", room);
        if (form < 0) PlayerPrefs.DeleteKey("Noctal.Anima"); else PlayerPrefs.SetInt("Noctal.Anima", form);
        NoctalSettings.Adjust(0, Mathf.RoundToInt((music-NoctalSettings.Music)*20));
        PlayerPrefs.Save();
    }

    static IEnumerator WaitForScene(string name)
    {
        for (int i = 0; i < 180 && SceneManager.GetActiveScene().name != name; i++) yield return null;
        Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator TitlePauseDeathContinue()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        var skin = new NoctalMenuSkin();
        Assert.IsTrue(skin.logo && skin.emblem && skin.temple && skin.font);
        if (Menu.Current == Page.Main) Menu.Back();
        Assert.AreEqual(Page.Title, Menu.Current);
        Menu.Activate();
        Assert.AreEqual(Page.Main, Menu.Current);
        Menu.Navigate(1);
        Assert.AreEqual(2, Menu.Selected);
        Menu.Activate();
        Assert.AreEqual(Page.Options, Menu.Current);
        Menu.Activate(music > .5f ? -1 : 1);
        Assert.AreNotEqual(music, NoctalSettings.Music);
        Menu.Back();
        Menu.Navigate(1);
        Menu.Activate();
        Assert.AreEqual(Page.Credits, Menu.Current);
        Menu.Back();
        Menu.Navigate(-1);
        Menu.Navigate(-1);
        Menu.Activate();
        yield return WaitForScene("V2_Entry");
        Assert.IsTrue(NoctalCampaign.HasSave);
        var level = NoctalLevel.Instance;
        Menu.Pause();
        Assert.AreEqual(Page.Pause, Menu.Current);
        Assert.AreEqual(0, Time.timeScale);
        Menu.Navigate(1);
        Menu.Activate();
        Menu.Back();
        Assert.IsTrue(level.Paused);
        Menu.Navigate(1);
        Menu.Activate();
        Assert.AreEqual(Page.Controls, Menu.Current);
        Menu.Back();
        Menu.Back();
        Assert.AreEqual(1, Time.timeScale);
        foreach (var enemy in Object.FindObjectsOfType<NoctalEnemy>()) enemy.behaviorEnabled = false;
        yield return null;
        float start = level.roomStarts[2] + 1.5f;
        level.player.RespawnAt(new Vector2(start + 1.5f,1));
        level.player.GetComponent<TlamaniAbilities>().UnlockPuma();
        yield return new WaitForSeconds(.15f);
        Assert.AreEqual(2,level.Room, $"Posición {level.player.transform.position}, pausa {level.Paused}");
        var vitals = level.player.GetComponent<TlamaniVitals>();
        Assert.IsTrue(vitals.TakeDamage(99));
        yield return null;
        yield return null;
        Assert.AreEqual(Page.Death, Menu.Current);
        Menu.Activate();
        Assert.IsFalse(vitals.IsDead);
        Assert.AreEqual(1,Time.timeScale);
        Assert.AreEqual(start,level.player.GetComponent<Rigidbody2D>().position.x,.1f);
        Menu.Pause();
        Menu.Navigate(-1);
        Menu.Activate();
        yield return WaitForScene("MainMenu");
        Assert.AreEqual(Page.Main,Menu.Current);
        Menu.Activate();
        Assert.AreEqual(Page.Confirm,Menu.Current);
        Menu.Back();
        Menu.Navigate(1);
        Menu.Activate();
        yield return WaitForScene("V2_Entry");
        level = NoctalLevel.Instance;
        Assert.AreEqual(2,level.Room);
        Assert.IsTrue(level.player.GetComponent<TlamaniAbilities>().PumaUnlocked);
        Assert.AreEqual(start,level.player.transform.position.x,.2f);
    }
}
