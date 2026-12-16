using System.Numerics;
using ImGuiNET;
using Raylib_cs;
using Wriggle.Core;

namespace WrigglePlatformer.Scenes;

public sealed class GameScene : Scene
{
    public override string Name => "Game";

    private const float MaxDt = 1f / 30f;
    private const float CameraSmoothing = 8f;

    private readonly List<Vector2> _coins = [];
    private Player _player = null!;
    private Vector2 _spawn;
    private Rectangle _goal;
    private int _flagCol, _flagRow;
    private Camera2D _camera;
    private int _coinsTotal;
    private int _coinsCollected;
    private bool _won;
    private float _time;

    // Tweaked live in the ImGui window.
    private float _gravity = 1800f;
    private float _speed = 260f;
    private float _jumpStrength = 650f;

    public override void OnEnter()
    {
        Controller.Rebind("move-x",
            InputBinding.KeyboardAxis(KeyboardKey.A, KeyboardKey.D),
            InputBinding.KeyboardAxis(KeyboardKey.Left, KeyboardKey.Right));
        Controller.Rebind("jump", InputBinding.Keyboard(KeyboardKey.Space));
        Controller.Rebind("restart", InputBinding.Keyboard(KeyboardKey.R));

        _camera = new Camera2D { Zoom = 1f };
        ResetLevel();
    }

    // Called from OnEnter and R: scene instances are cached, so reset everything here.
    private void ResetLevel()
    {
        _coins.Clear();
        _coinsCollected = 0;
        _won = false;
        _time = 0f;

        for (int row = 0; row < Level.Height; row++)
        {
            for (int col = 0; col < Level.Width; col++)
            {
                char tile = Level.At(col, row);
                Vector2 center = new((col + 0.5f) * Level.TileSize, (row + 0.5f) * Level.TileSize);
                if (tile == 'o') _coins.Add(center);
                else if (tile == 'P')
                    _spawn = new Vector2(center.X - Player.Size / 2f, (row + 1) * Level.TileSize - Player.Size);
                else if (tile == 'F')
                {
                    _flagCol = col;
                    _flagRow = row;
                    _goal = new Rectangle(col * Level.TileSize, (row - 1) * Level.TileSize, Level.TileSize, Level.TileSize * 2);
                }
            }
        }

        _coinsTotal = _coins.Count;
        _player = new Player(_spawn);
        _camera.Target = _spawn + new Vector2(Player.Size / 2f);
        _camera.Offset = new Vector2(Raylib.GetScreenWidth(), Raylib.GetScreenHeight()) / 2f;
    }

    public override void Update(float dt)
    {
        // Clamp dt so a hitch or slow first frame can't skip through a tile.
        dt = MathF.Min(dt, MaxDt);
        _time += dt;

        if (Controller.WasPressed("restart"))
        {
            ResetLevel();
            return;
        }

        if (!_won)
        {
            _player.Update(dt, Controller.Value("move-x"), Controller.WasPressed("jump"),
                _speed, _gravity, _jumpStrength);
            CollectCoins();

            if (_player.Position.Y > Level.PixelHeight + 200f ||
                _player.Position.X < -200f || _player.Position.X > Level.PixelWidth + 200f)
            {
                _player.Reset(_spawn);
                _camera.Target = _spawn + new Vector2(Player.Size / 2f);
            }

            if (Raylib.CheckCollisionRecs(_player.Bounds, _goal)) _won = true;
        }

        UpdateCamera(dt);
    }

    private void CollectCoins()
    {
        for (int i = _coins.Count - 1; i >= 0; i--)
        {
            Rectangle coin = new(_coins[i].X - 11f, _coins[i].Y - 11f, 22f, 22f);
            if (!Raylib.CheckCollisionRecs(_player.Bounds, coin)) continue;
            _coins.RemoveAt(i);
            _coinsCollected++;
        }
    }

    private void UpdateCamera(float dt)
    {
        _camera.Offset = new Vector2(Raylib.GetScreenWidth(), Raylib.GetScreenHeight()) / 2f;
        Vector2 desired = _player.Position + new Vector2(Player.Size / 2f);
        float t = 1f - MathF.Exp(-CameraSmoothing * dt);
        Vector2 target = Vector2.Lerp(_camera.Target, desired, t);

        float halfW = _camera.Offset.X / _camera.Zoom;
        float halfH = _camera.Offset.Y / _camera.Zoom;
        target.X = ClampCameraAxis(target.X, halfW, Level.PixelWidth);
        target.Y = ClampCameraAxis(target.Y, halfH, Level.PixelHeight);
        _camera.Target = target;
    }

    private static float ClampCameraAxis(float value, float halfView, float worldSize) =>
        worldSize <= halfView * 2f
            ? worldSize / 2f
            : Math.Clamp(value, halfView, worldSize - halfView);

    public override void Draw()
    {
        Raylib.DrawRectangleGradientV(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight(),
            new Color(25, 32, 58, 255), new Color(74, 104, 138, 255));
        Raylib.DrawCircleV(new Vector2(Raylib.GetScreenWidth() - 140f, 130f), 46f, new Color(255, 242, 204, 45));

        Raylib.BeginMode2D(_camera);
        DrawTiles();
        DrawFlag();
        DrawCoins();
        DrawPlayer();
        Raylib.EndMode2D();

        DrawHud();
    }

    private void DrawTiles()
    {
        Color body = new(43, 51, 80, 255);
        Color top = new(94, 214, 186, 255);
        for (int row = 0; row < Level.Height; row++)
        {
            for (int col = 0; col < Level.Width; col++)
            {
                if (!Level.IsSolid(col, row)) continue;
                float x = col * Level.TileSize;
                float y = row * Level.TileSize;
                Raylib.DrawRectangleRec(new Rectangle(x, y, Level.TileSize, Level.TileSize), body);
                if (!Level.IsSolid(col, row - 1))
                    Raylib.DrawRectangleRec(new Rectangle(x, y, Level.TileSize, 8f), top);
            }
        }
    }

    private void DrawCoins()
    {
        foreach (Vector2 coin in _coins)
        {
            float bob = MathF.Sin(_time * 4f + coin.X * 0.05f) * 3f;
            Vector2 center = coin + new Vector2(0f, bob);
            Raylib.DrawCircleV(center, 11f, new Color(255, 205, 86, 255));
            Raylib.DrawCircleV(center, 6f, new Color(255, 235, 160, 255));
        }
    }

    private void DrawFlag()
    {
        float x = (_flagCol + 0.5f) * Level.TileSize;
        float bottom = (_flagRow + 1) * Level.TileSize;
        float top = (_flagRow - 1) * Level.TileSize + 6f;
        Raylib.DrawRectangleRec(new Rectangle(x - 2f, top, 4f, bottom - top), new Color(230, 230, 240, 255));
        Vector2 tip = new(x + 40f, top + 14f);
        Raylib.DrawTriangle(new Vector2(x, top), new Vector2(x, top + 28f), tip, new Color(240, 96, 96, 255));
    }

    private void DrawPlayer()
    {
        Rectangle body = _player.Bounds;
        Raylib.DrawRectangleRounded(body, 0.18f, 6, new Color(255, 176, 74, 255));

        float look = _player.Facing * 3f;
        float eyeY = body.Y + 12f;
        Raylib.DrawRectangleRec(new Rectangle(body.X + 9f + look, eyeY, 8f, 9f), Color.White);
        Raylib.DrawRectangleRec(new Rectangle(body.X + 23f + look, eyeY, 8f, 9f), Color.White);
        Raylib.DrawRectangleRec(new Rectangle(body.X + 10f + look * 2f, eyeY + 2f, 4f, 5f), new Color(30, 30, 45, 255));
        Raylib.DrawRectangleRec(new Rectangle(body.X + 24f + look * 2f, eyeY + 2f, 4f, 5f), new Color(30, 30, 45, 255));
    }

    private void DrawHud()
    {
        int width = Raylib.GetScreenWidth();
        int height = Raylib.GetScreenHeight();

        Raylib.DrawRectangleRec(new Rectangle(20f, 20f, 178f, 42f), new Color(15, 18, 30, 190));
        Raylib.DrawCircleV(new Vector2(43f, 41f), 9f, new Color(255, 205, 86, 255));
        Raylib.DrawText($"Coins: {_coinsCollected} / {_coinsTotal}", 60, 29, 22, Color.White);

        if (_won)
        {
            Raylib.DrawRectangleRec(new Rectangle(0, 0, width, height), new Color(10, 12, 22, 150));
            const string title = "You win!";
            const string hint = "Press R to play again";
            Raylib.DrawText(title, (width - Raylib.MeasureText(title, 64)) / 2, height / 2 - 70, 64, new Color(255, 220, 120, 255));
            Raylib.DrawText(hint, (width - Raylib.MeasureText(hint, 24)) / 2, height / 2 + 16, 24, Color.White);
            return;
        }

        const string help = "A/D or arrows to move   -   Space to jump   -   R to restart";
        Raylib.DrawText(help, (width - Raylib.MeasureText(help, 18)) / 2, height - 36, 18, new Color(220, 226, 238, 220));
    }

    public override void DrawDebugUI()
    {
        ImGui.SetNextWindowPos(new Vector2(12f, 230f), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("Platformer", ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.SliderFloat("Gravity", ref _gravity, 200f, 4000f);
            ImGui.SliderFloat("Speed", ref _speed, 50f, 600f);
            ImGui.SliderFloat("Jump strength", ref _jumpStrength, 200f, 1200f);
            ImGui.Text($"Coins: {_coinsCollected} / {_coinsTotal}");
            if (ImGui.Button("Reset level")) ResetLevel();
        }
        ImGui.End();
    }

    public override void OnExit()
    {
    }
}
