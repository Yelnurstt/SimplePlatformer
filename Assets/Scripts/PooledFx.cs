using UnityEngine;

// Added by Juice to every pooled particle effect.
// The effect prefabs had Stop Action = Destroy. With a pool that would
// destroy an object the pool still owns, so here it becomes Callback:
// Unity calls OnParticleSystemStopped and the effect goes back to the pool.
[RequireComponent(typeof(ParticleSystem))]
public class PooledFx : MonoBehaviour
{
    void Awake()
    {
        ParticleSystem.MainModule main = GetComponent<ParticleSystem>().main;
        main.stopAction = ParticleSystemStopAction.Callback;
    }

    void OnParticleSystemStopped()
    {
        Pool.Release(gameObject);
    }
}
