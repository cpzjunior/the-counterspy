// Entry point. "using var" disposes the game (and its GPU/audio resources) when the window closes.
using var game = new TheCounterspy.CounterspyGame(new TheCounterspy.Platform.DesktopPlatform());
game.Run();
