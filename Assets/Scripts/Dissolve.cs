using System.Collections;
using UnityEngine;

// Death effect for enemies and the boss: the sprite burns away.
// Needs the EnemyDissolve material (Shader Graph "Dissolve") on the SpriteRenderer.
// The shader cuts every pixel whose noise value is below _Dissolve,
// so moving _Dissolve from 0 to 1 eats the sprite, with a glowing edge.
public class Dissolve : MonoBehaviour
{
    [SerializeField] private float time = 0.6f;   // s: how long the burn takes

    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    private bool playing;

    public void Play()
    {
        if (playing) return;
        playing = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // The enemy is dead: no more AI, hits or damage while it burns
        foreach (MonoBehaviour mb in GetComponents<MonoBehaviour>())
            if (mb != this) mb.enabled = false;
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            c.enabled = false;
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        // A MaterialPropertyBlock changes the value for THIS sprite only
        // and keeps the shared material: no new Material per death
        MaterialPropertyBlock block = new MaterialPropertyBlock();

        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            Set(sr, block, t / time);
            yield return null;
        }

        Destroy(gameObject);
    }

    static void Set(SpriteRenderer sr, MaterialPropertyBlock block, float value)
    {
        if (sr == null) return;
        sr.GetPropertyBlock(block);
        block.SetFloat(DissolveId, value);
        sr.SetPropertyBlock(block);
    }
}
