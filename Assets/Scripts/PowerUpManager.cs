using System.Collections.Generic;
using UnityEngine;
public class PowerUpManager
{
    private const float PickupScale = 0.6f;

    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();

    private readonly List<AABBBounds> bounds = new List<AABBBounds>();
    private readonly Vector3 boxSize;
    private readonly PlayerHealth health;

    public PowerUpManager(Vector3 boxSize, PlayerHealth health)
    {
        this.boxSize = boxSize;
        this.health = health;
    }

    public void SpawnExtraLives(int count, Vector2 xRange, Vector2 yRange, float z)
    {
        for (int i = 0; i < count; i++)
        {
            AddExtraLife(new Vector3(Random.Range(xRange.x, xRange.y), Random.Range(yRange.x, yRange.y), z));
        }
    }

    public void AddExtraLife(Vector3 position)
    {
        Vector3 scale = Vector3.one * PickupScale;
        bounds.Add(new AABBBounds(position, Vector3.Scale(boxSize, scale), -1));
        Matrices.Add(Matrix4x4.TRS(position, Quaternion.identity, scale));
    }

    public void Tick(Vector3 playerPosition, Vector3 playerSize)
    {
        AABBBounds player = new AABBBounds(playerPosition, playerSize, -1);

        for (int i = bounds.Count - 1; i >= 0; i--)
        {
            if (!player.Intersects(bounds[i])) continue;

            health.AddLife();
            bounds.RemoveAt(i);
            Matrices.RemoveAt(i);
        }
    }
    
    public void SpawnExtraLivesOnGround(int count, float minX, float maxX, float groundTopY, float z)
    {
        float y = groundTopY + boxSize.y * PickupScale * 0.5f;

        for (int i = 0; i < count; i++)
        {
            AddExtraLife(new Vector3(Random.Range(minX, maxX), y, z));
        }
    }
}