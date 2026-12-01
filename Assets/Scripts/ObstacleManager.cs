using System.Collections.Generic;
using UnityEngine;

// Only job: build the level's obstacles.
// Walls and platforms are solid (registered through BoxWorld/CollisionManager).
// Hazards are not solid; touching one kills the player.
// Every ground obstacle reserves its stretch of X so nothing overlaps and the level stays passable.
public class ObstacleManager
{
    private const float HazardHeightScale = 0.5f;
    private const float PlatformPadding = 0.5f;
    private const float Padding = 3f;
    private const int MaxAttempts = 100;

    private const float PlatformGap = 1.5f;
    private const int PlatformTiers = 2;
    private readonly List<Vector2>[] platformTiers = { new List<Vector2>(), new List<Vector2>() };

    public List<Matrix4x4> HazardMatrices { get; } = new List<Matrix4x4>();

    private readonly List<AABBBounds> hazardBounds = new List<AABBBounds>();
    private readonly List<Vector2> groundBlocked = new List<Vector2>();
    private readonly BoxWorld world;
    private readonly Vector3 boxSize;
    private readonly PlayerHealth health;

    public ObstacleManager(BoxWorld world, Vector3 boxSize, PlayerHealth health)
    {
        this.world = world;
        this.boxSize = boxSize;
        this.health = health;
    }

    public void ReserveSpawnArea(float halfWidth)
    {
        groundBlocked.Add(new Vector2(-halfWidth, halfWidth));
    }

    public void SpawnWalls(int count, float minX, float maxX, float groundTopY, float z)
    {
        for (int i = 0; i < count; i++)
        {
            float minScaleRange = 1f;
            float maxScaleRange = 2f;
            float minHeightRange = 1f;
            float maxHeightRange = 2.2f;

            Vector3 scale = new Vector3(Random.Range(minScaleRange, maxScaleRange), Random.Range(minHeightRange, maxHeightRange), 1f);
            float halfWidth = boxSize.x * scale.x * 0.5f;

            if (!TryFindX(minX, maxX, halfWidth, Padding, out float x)) continue;
            Reserve(x, halfWidth);

            float y = groundTopY + boxSize.y * scale.y * 0.5f;
            world.AddObstacle(new Vector3(x, y, z), scale);
        }
    }

    public void SpawnHazards(int count, float minX, float maxX, float groundTopY, float z)
    {
        for (int i = 0; i < count; i++)
        {
            float minScaleRange = 1f;
            float maxScaleRange = 2f;
            Vector3 scale = new Vector3(Random.Range(minScaleRange, maxScaleRange), HazardHeightScale, 1f);
            Vector3 size = Vector3.Scale(boxSize, scale);

            if (!TryFindX(minX, maxX, size.x * 0.5f, Padding, out float x)) continue;
            Reserve(x, size.x * 0.5f);

            Vector3 position = new Vector3(x, groundTopY + size.y * 0.5f, z);
            hazardBounds.Add(new AABBBounds(position, size, -1));
            HazardMatrices.Add(Matrix4x4.TRS(position, Quaternion.identity, scale));
        }
    }

    public void SpawnPlatforms(int count, float minX, float maxX, float groundTopY, float z)
    {
        int placed = 0;

        for (int i = 0; i < count; i++)
        {
            int tier = Random.Range(0, PlatformTiers);
            Vector3 scale = new Vector3(Random.Range(3f, 6f), 1f, 1f);
            float halfWidth = boxSize.x * scale.x * 0.5f;

            if (!TryFindPlatformX(minX, maxX, halfWidth, platformTiers[tier], out float x)) continue;
            platformTiers[tier].Add(new Vector2(x - halfWidth, x + halfWidth));

            float clearance = tier == 0 ? Random.Range(1.5f, 2.5f) : Random.Range(4.5f, 5f);
            float y = groundTopY + clearance + boxSize.y * scale.y * 0.5f;
            world.AddObstacle(new Vector3(x, y, z), scale);
            placed++;
        }

        if (placed < count)
        {
            Debug.LogWarning($"Only placed {placed} of {count} platforms. Widen Min X / Max X or lower the count.");
        }
    }

    public void Tick(Vector3 playerPosition, Vector3 playerSize)
    {
        AABBBounds player = new AABBBounds(playerPosition, playerSize, -1);

        for (int i = 0; i < hazardBounds.Count; i++)
        {
            if (player.Intersects(hazardBounds[i]))
            {
                health.Kill();
                return;
            }
        }
    }

    private bool TryFindX(float minX, float maxX, float halfWidth, float padding, out float x)
    {
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            float candidate = Random.Range(minX + halfWidth, maxX - halfWidth);
            if (IsFree(candidate, halfWidth, padding))
            {
                x = candidate;
                return true;
            }
        }

        x = 0f;
        return false;
    }

    private bool TryFindPlatformX(float minX, float maxX, float halfWidth, List<Vector2> sameTier, out float x)
    {
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            float candidate = Random.Range(minX + halfWidth, maxX - halfWidth);

            bool clearOfWallsAndHazards = IsFree(candidate, halfWidth, PlatformPadding);
            bool clearOfPlatforms = IsFreeOf(sameTier, candidate, halfWidth, PlatformGap);

            if (clearOfWallsAndHazards && clearOfPlatforms)
            {
                x = candidate;
                return true;
            }
        }

        x = 0f;
        return false;
    }

    private static bool IsFreeOf(List<Vector2> spans, float x, float halfWidth, float padding)
    {
        float left = x - halfWidth - padding;
        float right = x + halfWidth + padding;

        for (int i = 0; i < spans.Count; i++)
        {
            if (left < spans[i].y && right > spans[i].x) return false;
        }
        return true;
    }

    private bool IsFree(float x, float halfWidth, float padding)
    {
        float left = x - halfWidth - padding;
        float right = x + halfWidth + padding;

        for (int i = 0; i < groundBlocked.Count; i++)
        {
            if (left < groundBlocked[i].y && right > groundBlocked[i].x) return false;
        }
        return true;
    }

    private bool IsFree(float x, float halfWidth)
    {
        float left = x - halfWidth - Padding;
        float right = x + halfWidth + Padding;

        for (int i = 0; i < groundBlocked.Count; i++)
        {
            if (left < groundBlocked[i].y && right > groundBlocked[i].x) return false;
        }
        return true;
    }

    private void Reserve(float x, float halfWidth)
    {
        groundBlocked.Add(new Vector2(x - halfWidth, x + halfWidth));
    }

    public void ReserveArea(float centerX, float halfWidth)
    {
        groundBlocked.Add(new Vector2(centerX - halfWidth, centerX + halfWidth));
    }
}