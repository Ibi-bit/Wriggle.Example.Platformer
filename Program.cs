using WrigglePlatformer.Core;

namespace WrigglePlatformer;

internal static class Program
{
    private static void Main()
    {
        GameConfig config = GameConfig.Load();
        using Game game = new(config);
        game.Run();
    }
}
