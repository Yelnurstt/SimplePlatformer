using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooter : MonoBehaviour
{
    public PlayerStats stats;   // shoot cooldown, bullet speed and damage: Player_Stats asset
    public GameObject bulletPrefab;
    public float spawnOffset = 0.45f;  // m: the magic leaves the hand, not empty air (technical)
    public float handHeight = -0.05f;  // m: hand height from the player's center (technical)
    public AudioClip shootSound;

    private float facing = 1f;
    private float nextShotTime = 0f;

    public void OnMove(InputValue value)
    {
        float x = value.Get<Vector2>().x;

        if (Mathf.Abs(x) > 0.1f)
        {
            facing = Mathf.Sign(x);
        }
    }

    private Coroutine castRoutine;

    // 0.12 s: wider and lower, then back (like a recoil when the spell leaves the hand)
    IEnumerator CastPose()
    {
        Vector3 normal = transform.localScale;
        transform.localScale = new Vector3(normal.x * 1.15f, normal.y * 0.9f, normal.z);
        yield return new WaitForSeconds(0.12f);
        transform.localScale = normal;
        castRoutine = null;
    }

    public void OnFire(InputValue value)
    {
        if (!value.isPressed)
        {
            return;
        }

        if (Time.time < nextShotTime)
        {
            return;
        }

        if (bulletPrefab == null)
        {
            Debug.LogWarning("Bullet Prefab is missing!");
            return;
        }

        nextShotTime = Time.time + stats.shootCooldown;

        Vector3 spawnPosition = transform.position
            + new Vector3(facing * spawnOffset, handHeight, 0f);

        // Cast: a small magic flash at the hand and a short "push" of the body,
        // so the shot comes FROM the player
        Juice.Instance.Cast(spawnPosition);
        if (Juice.On && castRoutine == null) castRoutine = StartCoroutine(CastPose());

        GameObject bullet = Pool.Get(   // reused bullet, not a new one
            bulletPrefab,
            spawnPosition,
            Quaternion.identity
        );

        PlayerBullet playerBullet = bullet.GetComponent<PlayerBullet>();
        if (playerBullet != null)
        {
            playerBullet.Setup(facing, stats.bulletSpeed, stats.bulletDamage);
        }

        if (shootSound != null)
        {
            AudioManager.Instance.PlaySfx(shootSound, 0.6f);
        }
    }
}
