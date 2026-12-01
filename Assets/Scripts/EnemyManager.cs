using System.Collections.Generic;
using UnityEngine;

// Only job: hold the enemies, patrol them left/right, and damage the player on contact.
// Landing on an enemy from above kills it and bounces the player.
public class EnemyManager
{
    private class Enemy
    {
        public Vector3 Position;
        public float LeftX;
        public float RightX;
        public float Speed;
        public float Direction = 1f;
        public AABBBounds Bounds;
    }

    private const float EnemyScale = 1f;

    public float StompBounceSpeed = 10f;

    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();

    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly Vector3 boxSize;
    private readonly PlayerHealth health;
    
    private readonly List<Vector2> keepOut = new List<Vector2>();

    private Vector3 ProbeSize => new Vector3(boxSize.x * EnemyScale, boxSize.y * EnemyScale * 0.8f, boxSize.z * EnemyScale);

    public EnemyManager(Vector3 boxSize, PlayerHealth health)
    {
        this.boxSize = boxSize;
        this.health = health;
    }

    public void SpawnOnGround(int count, float minX, float maxX, float groundTopY, float z,
                              float minSpeed, float maxSpeed, float minPatrol, float maxPatrol,
                              float safeZoneX)
    {
        float y = groundTopY + boxSize.y * EnemyScale * 0.5f;

        for (int i = 0; i < count; i++)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                float x = Random.Range(minX, maxX);
                if (Mathf.Abs(x) < safeZoneX) x = x < 0 ? -safeZoneX : safeZoneX;

                Vector3 position = new Vector3(x, y, z);
                if (CollisionManager.Instance.CheckBox(position, ProbeSize)) continue;

                float range = Random.Range(minPatrol, maxPatrol);
                if (OverlapsKeepOut(x - range, x + range)) continue;

                AddEnemy(position, x - range, x + range, Random.Range(minSpeed, maxSpeed));
                break;
            }
        }
    }

    public void AddEnemy(Vector3 position, float leftX, float rightX, float speed)
    {
        Vector3 size = boxSize * EnemyScale;
        enemies.Add(new Enemy
        {
            Position = position,
            LeftX = leftX,
            RightX = rightX,
            Speed = speed,
            Direction = Random.value < 0.5f ? -1f : 1f,
            Bounds = new AABBBounds(position, size, -1)
        });
        Matrices.Add(Matrix4x4.TRS(position, Quaternion.identity, Vector3.one * EnemyScale));
    }

    public void Tick(float deltaTime, PlayerController playerController, Vector3 playerSize)
    {
        Vector3 playerPosition = playerController.Position;
        AABBBounds player = new AABBBounds(playerPosition, playerSize, -1);

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy e = enemies[i];

            float nextX = e.Position.x + e.Direction * e.Speed * deltaTime;
            Vector3 next = new Vector3(nextX, e.Position.y, e.Position.z);

            bool atRouteEnd = nextX > e.RightX || nextX < e.LeftX;
            if (atRouteEnd || CollisionManager.Instance.CheckBox(next, ProbeSize))
            {
                e.Direction = -e.Direction;
            }
            else
            {
                e.Position = next;
            }

            e.Bounds.UpdateBounds(e.Position, boxSize * EnemyScale);
            Matrices[i] = Matrix4x4.TRS(e.Position, Quaternion.identity, Vector3.one * EnemyScale);

            if (!player.Intersects(e.Bounds)) continue;

            bool falling = playerController.VelocityY <= 0f;
            bool fromAbove = playerPosition.y > e.Position.y + boxSize.y * EnemyScale * 0.25f;

            if (falling && fromAbove)
            {
                enemies.RemoveAt(i);
                Matrices.RemoveAt(i);
                playerController.Bounce(StompBounceSpeed);
            }
            else
            {
                health.TakeDamage(1);
            }
        }
    }

    public void AddKeepOut(float centerX, float halfWidth)
    {
        keepOut.Add(new Vector2(centerX - halfWidth, centerX + halfWidth));
    }

    private bool OverlapsKeepOut(float left, float right)
    {
        for (int i = 0; i < keepOut.Count; i++)
        {
            if (left < keepOut[i].y && right > keepOut[i].x) return true;
        }
        return false;
    }
}