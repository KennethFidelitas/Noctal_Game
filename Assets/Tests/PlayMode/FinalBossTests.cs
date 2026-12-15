using System.Collections;
using System.Linq;
using Noctal;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FinalBossTests
{
    private NoctalLevel level;
    private TlamaniMotor player;
    private TlamaniVitals vitals;
    private NoctalEnemy boss;
    private Xolopitemac actor;
    private SpriteRenderer visual;

    [UnitySetUp]
    public IEnumerator Load()
    {
        Time.timeScale = 1;
        yield return SceneManager.LoadSceneAsync("Final_Boss");
        yield return null;
        // Match the 1280 x 720 render target before the camera frames the arena.
        Camera.main.aspect = 16f / 9f;
        level = NoctalLevel.Instance;
        player = level.player;
        vitals = player.GetComponent<TlamaniVitals>();
        player.GetComponent<TlamaniKeyboard>().enabled = false;
        boss = level.boss;
        actor = boss.GetComponent<Xolopitemac>();
        visual = actor.GetComponent<SpriteRenderer>();
        yield return new WaitForSeconds(.3f);
    }

    [UnityTest]
    public IEnumerator CamaraCubreLaArenaSinBordes()
    {
        var camera = Camera.main;
        var art = GameObject.Find("Escudos y armaduras").GetComponent<SpriteRenderer>().bounds;
        var wall = GameObject.Find("Muro de ladrillos").GetComponent<SpriteRenderer>();
        try
        {
            foreach (float aspect in new[] { 4f/3, 16f/10, 16f/9, 21f/9 })
            {
                camera.aspect = aspect;
                yield return null;
                var min = camera.ViewportToWorldPoint(Vector3.zero);
                var max = camera.ViewportToWorldPoint(Vector3.one);
                Assert.AreEqual(art.min.x, min.x, .001f);
                Assert.AreEqual(art.max.x, max.x, .001f);
                Assert.GreaterOrEqual(min.y, -32f/24 - .001f);
                Assert.Less(min.y, 0);
                Assert.GreaterOrEqual(max.y, 116f/24);
                Assert.GreaterOrEqual(wall.bounds.max.y + .001f, max.y);
                Assert.AreEqual(0, wall.bounds.min.y, .001f);
            }
        }
        finally { camera.ResetAspect(); }
    }

    private IEnumerator Until(System.Func<bool> condition, float timeout = 4f)
    {
        float end = Time.time + timeout;
        while (!condition() && Time.time < end) yield return new WaitForFixedUpdate();
        Assert.IsTrue(condition(), "Último fotograma: " + visual.sprite.name);
    }

    private void AssertProtected()
    {
        int health = boss.Health;
        Assert.IsFalse(boss.IsExposed, visual.sprite.name);
        Assert.IsFalse(boss.ReceiveHit(1, player.transform.position), visual.sprite.name);
        Assert.AreEqual(health, boss.Health);
    }

    [UnityTest]
    public IEnumerator EscudosCansancioDanoYReintento()
    {
        Assert.IsTrue(player.IsGrounded);
        Assert.IsNotNull(Object.FindObjectOfType<NoctalVitalsHud>());
        Assert.IsNotNull(GameObject.Find("Corazón 5"));
        Assert.AreEqual(1, Object.FindObjectsOfType<NoctalEnemy>().Length);
        var bar = Object.FindObjectOfType<FinalBossHealthBar>();
        Assert.IsTrue(bar.IsAppearing);
        Assert.AreEqual(0, bar.DisplayedHealth);
        yield return new WaitForSeconds(.8f);
        Assert.IsFalse(bar.IsAppearing);
        Assert.AreEqual(1, bar.DisplayedHealth);
        NoctalGddSceneTests.Capture("final-boss-vida");
        float startX = boss.transform.position.x;
        boss.ExposeToLight(5);
        Assert.IsFalse(boss.ReceiveHit(1, player.transform.position));
        yield return Until(() => actor.projectile.enabled);
        Assert.AreEqual(actor.eastPile.position.x, boss.transform.position.x, .05f);
        Assert.IsFalse(actor.projectile.flipX);
        Assert.Contains(visual.sprite, actor.spin);
        AssertProtected();
        yield return Until(() => actor.GetComponentsInChildren<SpriteRenderer>()
            .Count(r => r.enabled && actor.shield.Contains(r.sprite)) >= 2);
        NoctalGddSceneTests.Capture("final-boss-escudos");
        yield return Until(() => vitals.Health < vitals.MaximumHealth);
        yield return Until(() => boss.IsExposed);
        Assert.Contains(visual.sprite, actor.weak);
        player.RespawnAt((Vector2)boss.transform.position + new Vector2(-1,.65f));
        yield return new WaitForSeconds(.25f);
        Assert.IsTrue(player.GetComponent<TlamaniAbilities>().TryAttack());
        yield return Until(() => actor.hurt.Contains(visual.sprite));
        AssertProtected();
        Assert.AreEqual(boss.maximumHealth - 1, boss.Health);
        yield return Until(() => actor.weak.Contains(visual.sprite));
        Assert.AreEqual((float)boss.Health / boss.maximumHealth, bar.DisplayedHealth, .001f);
        Assert.IsTrue(boss.ReceiveHit(boss.Health, player.transform.position));
        yield return null;
        Assert.AreEqual(0, bar.DisplayedHealth);
        Assert.IsTrue(level.Won);
        level.Retry();
        yield return null;
        Assert.IsFalse(level.Won);
        Assert.IsTrue(bar.IsAppearing);
        Assert.AreEqual(0, bar.DisplayedHealth);
        Assert.AreEqual(boss.maximumHealth, boss.Health);
        Assert.IsFalse(boss.IsPhaseTwo);
        Assert.IsFalse(actor.projectile.enabled);
        yield return new WaitForSeconds(.2f);
        Assert.AreEqual(startX, boss.transform.position.x, .05f);
        player.RespawnAt(new Vector2(actor.eastPile.position.x - 1, .65f));
        yield return Until(() => actor.projectile.enabled);
        Assert.AreEqual(actor.westPile.position.x, boss.transform.position.x, .05f);
        Assert.IsTrue(actor.projectile.flipX);
    }

    [UnityTest]
    public IEnumerator DosSaltosNormalesYTercerSaltoDebilAntesDeRecuperarYDisparar()
    {
        yield return Until(() => boss.IsExposed, 8);
        vitals.Restore();
        yield return Until(() => !boss.IsExposed);
        Assert.IsFalse(boss.ReceiveHit(1, player.transform.position));
        var spikes = actor.transform.Find("Onda de picos").GetComponentsInChildren<SpriteRenderer>();
        float previous = boss.transform.position.x;
        for (int i = 0; i < 3; i++)
        {
            yield return Until(() => visual.sprite == actor.jump[5]);
            Assert.Greater(boss.GetComponent<CapsuleCollider2D>().offset.y, 3f);
            AssertProtected();
            yield return Until(() => visual.sprite == actor.jump[8]);
            Assert.Less(boss.transform.position.x, previous - 3);
            previous = boss.transform.position.x;
            yield return new WaitForFixedUpdate();
            yield return Until(() => spikes.Any(s => s.enabled));
            var first = spikes.Single(s => s.enabled);
            Assert.AreEqual(previous, first.transform.position.x, .4f);
            yield return new WaitForSeconds(.32f);
            Assert.Greater(spikes.Count(s => s.enabled), 1);
            Assert.Less(spikes.Count(s => s.enabled), spikes.Length);
            Assert.Contains(visual.sprite, i < 2 ? actor.jump : actor.weakLanding);
            AssertProtected();
            if (i == 0)
            {
                yield return new WaitForSeconds(.32f);
                NoctalGddSceneTests.Capture("final-boss-picos");
            }
            Assert.IsFalse(boss.IsExposed);
        }
        yield return Until(() => boss.IsExposed);
        Assert.Contains(visual.sprite, actor.weak);
        Assert.Less(vitals.Health, vitals.MaximumHealth);
        Assert.IsTrue(boss.ReceiveHit(1, player.transform.position));
        Assert.Contains(visual.sprite, actor.hurt);
        AssertProtected();
        yield return Until(() => actor.weak.Contains(visual.sprite));
        Assert.IsTrue(boss.IsExposed);
        yield return Until(() => actor.recover.Contains(visual.sprite));
        AssertProtected();
        yield return Until(() => actor.idle.Contains(visual.sprite));
        yield return Until(() => actor.projectile.enabled);
        Assert.Contains(visual.sprite, actor.spin);
        Assert.AreEqual(actor.westPile.position.x, boss.transform.position.x, .05f);
        Assert.IsTrue(actor.projectile.flipX);
        level.Retry();
        Assert.IsFalse(spikes.Any(s => s.enabled));
        Assert.IsFalse(boss.IsExposed);
        Assert.AreEqual(vitals.MaximumHealth, vitals.Health);
    }
}
