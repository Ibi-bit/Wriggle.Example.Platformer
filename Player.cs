using System.Numerics;
using Raylib_cs;

namespace WrigglePlatformer;

public sealed class Player
{
    public const float Size = 40f;

    public Vector2 Position; // top-left corner
    public Vector2 Velocity;
    public bool OnGround { get; private set; }
    public float Facing { get; private set; } = 1f;

    public Player(Vector2 spawn) => Reset(spawn);

    public Rectangle Bounds => new(Position.X, Position.Y, Size, Size);

    public void Reset(Vector2 spawn)
    {
        Position = spawn;
        Velocity = Vector2.Zero;
        OnGround = false;
        Facing = 1f;
    }

    public void Update(float dt, float moveX, bool jumpPressed, float speed, float gravity, float jumpStrength)
    {
        moveX = Math.Clamp(moveX, -1f, 1f);
        if (moveX != 0f) Facing = MathF.Sign(moveX);

        Velocity.X = moveX * speed;
        if (jumpPressed && OnGround) Velocity.Y = -jumpStrength;
        Velocity.Y += gravity * dt;
        Velocity.Y = MathF.Min(Velocity.Y, 1300f); // keeps each step shorter than a tile

        // Move and resolve one axis at a time so corners never snag.
        MoveX(Velocity.X * dt);
        MoveY(Velocity.Y * dt);
    }

    private void MoveX(float dx)
    {
        if (dx == 0f) return;
        Position.X += dx;

        int col = dx > 0 ? (int)(Position.X + Size) / Level.TileSize : (int)Position.X / Level.TileSize;
        int top = (int)Position.Y / Level.TileSize;
        int bottom = (int)(Position.Y + Size - 0.01f) / Level.TileSize;

        for (int row = top; row <= bottom; row++)
        {
            if (!Level.IsSolid(col, row)) continue;
            Position.X = dx > 0 ? col * Level.TileSize - Size : (col + 1) * Level.TileSize;
            Velocity.X = 0f;
            return;
        }
    }

    private void MoveY(float dy)
    {
        OnGround = false;
        if (dy == 0f) return;
        Position.Y += dy;

        int row = dy > 0 ? (int)(Position.Y + Size) / Level.TileSize : (int)Position.Y / Level.TileSize;
        int left = (int)Position.X / Level.TileSize;
        int right = (int)(Position.X + Size - 0.01f) / Level.TileSize;

        for (int col = left; col <= right; col++)
        {
            if (!Level.IsSolid(col, row)) continue;
            if (dy > 0)
            {
                Position.Y = row * Level.TileSize - Size;
                OnGround = true;
            }
            else
            {
                Position.Y = (row + 1) * Level.TileSize;
            }
            Velocity.Y = 0f;
            return;
        }
    }
}
