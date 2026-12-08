using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

// Object pooling for things that spawn many times per second:
// player bullets, enemy/boss bullets and the Juice particle effects.
//
// Before: every shot did Instantiate, and Destroy a few seconds later.
// That leaves garbage in memory, and the garbage collector (GC) then
// stops the game for a frame: the "saw" in the Profiler Memory chart.
// Now: one ObjectPool per prefab. Get() reuses an inactive object and
// creates a new one only when none is free. Release() switches it off.
//
//   Pool.Get(prefab, position, rotation)   instead of Instantiate
//   Pool.Release(gameObject)               instead of Destroy
public static class Pool
{
    const int StartSize = 20;   // objects kept ready per prefab
    const int MaxSize = 60;     // more than this inactive at once: the extra ones are destroyed

    // prefab -> its pool
    static readonly Dictionary<GameObject, ObjectPool<GameObject>> pools =
        new Dictionary<GameObject, ObjectPool<GameObject>>();

    // object made by a pool -> that pool (so Release knows where it goes)
    static readonly Dictionary<GameObject, ObjectPool<GameObject>> owners =
        new Dictionary<GameObject, ObjectPool<GameObject>>();

    // Statistics for the Profiler test: how many objects were really created
    public static int Created { get; private set; }
    public static int Reused { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        Clear(default, LoadSceneMode.Single);
        SceneManager.sceneLoaded -= Clear;
        SceneManager.sceneLoaded += Clear;
    }

    // Pooled objects live in the scene: a new scene destroys them,
    // so the pools start empty again.
    static void Clear(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        pools.Clear();
        owners.Clear();
    }

    public static T Get<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        GameObject obj = Get(prefab.gameObject, position, rotation);
        return obj.GetComponent<T>();
    }

    public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (!pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
        {
            pool = MakePool(prefab);
            pools.Add(prefab, pool);
        }

        int before = Created;
        GameObject obj = pool.Get();
        if (Created == before) Reused++;

        // Move first, then switch on: the bullet never appears at the old place
        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);
        return obj;
    }

    public static void Release(GameObject obj)
    {
        if (obj == null || !obj.activeSelf) return;   // already back in the pool (two hits in one frame)

        if (owners.TryGetValue(obj, out ObjectPool<GameObject> pool))
            pool.Release(obj);
        else
            Object.Destroy(obj);   // not from a pool (placed in the scene by hand)
    }

    static ObjectPool<GameObject> MakePool(GameObject prefab)
    {
        ObjectPool<GameObject> pool = null;
        pool = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                GameObject obj = Object.Instantiate(prefab);
                obj.SetActive(false);
                owners.Add(obj, pool);
                Created++;
                return obj;
            },
            actionOnGet: null,   // Get() above moves it and switches it on
            actionOnRelease: obj => obj.SetActive(false),
            actionOnDestroy: obj =>
            {
                owners.Remove(obj);
                Object.Destroy(obj);
            },
            collectionCheck: false,   // our own activeSelf check stops double release
            defaultCapacity: StartSize,
            maxSize: MaxSize);
        return pool;
    }
}
