using System.Collections.Generic;
using UnityEngine;

public class GoalManager
{
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();
    public float CenterX { get; private set; }
    public float HalfWidth { get; private set; }
    public bool Reached { get; private set; }

    private readonly Vector3 boxSize;
    private AABBBounds bounds;

    public GoalManager(Vector3 boxSize)
    {
        this.boxSize = boxSize;
    }
    
    public void Spawn(float groundRightEdgeX, float groundTopY, float z, Vector3 scale, float edgeMargin)
    {
        Vector3 size = Vector3.Scale(boxSize, scale);
        HalfWidth = size.x * 0.5f;
        CenterX = groundRightEdgeX - edgeMargin - HalfWidth;

        Vector3 position = new Vector3(CenterX, groundTopY + size.y * 0.5f, z);
        bounds = new AABBBounds(position, size, -1);
        Matrices.Add(Matrix4x4.TRS(position, Quaternion.identity, scale));
    }

    public void Tick(Vector3 playerPosition, Vector3 playerSize)
    {
        if (Reached || bounds == null) return;

        AABBBounds player = new AABBBounds(playerPosition, playerSize, -1);
        if (player.Intersects(bounds))
        {
            Reached = true;
        }
    }
}