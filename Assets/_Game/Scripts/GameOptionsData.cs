using System;
using System.Collections.Generic;

public struct GameWindowSize
{
    public int Width, Height;
    public GameWindowSize(int width, int height) { Width = width; Height = height; }
    public override string ToString() => Width + " × " + Height;
}

public sealed class GameOptionsData
{
    public int Width = 1280, Height = 720;
    public bool Fullscreen;
    public float Music = .22f, Effects = .4f;
    public GameOptionsData Copy() => new GameOptionsData { Width = Width, Height = Height, Fullscreen = Fullscreen, Music = Music, Effects = Effects };

    public static List<GameWindowSize> AvailableSizes(int monitorWidth, int monitorHeight, bool fullscreen)
    {
        int width = Math.Max(1, monitorWidth - (fullscreen ? 0 : 80));
        int height = Math.Max(1, monitorHeight - (fullscreen ? 0 : 100));
        var choices = new List<GameWindowSize>();
        int[,] common = { { 800, 450 }, { 960, 540 }, { 1280, 720 }, { 1600, 900 }, { 1920, 1080 }, { 2560, 1440 }, { 3840, 2160 } };
        for (int i = 0; i < common.GetLength(0); i++)
            if (common[i, 0] <= width && common[i, 1] <= height) choices.Add(new GameWindowSize(common[i, 0], common[i, 1]));
        if (choices.Count == 0)
        {
            int w = Math.Min(width, Math.Max(1, height * 16 / 9));
            choices.Add(new GameWindowSize(w, Math.Max(1, Math.Min(height, w * 9 / 16))));
        }
        return choices;
    }
    public void Normalize(int monitorWidth, int monitorHeight)
    {
        Music = Volume(Music, .22f); Effects = Volume(Effects, .4f);
        if (Width <= 0 || Height <= 0) { Width = 1280; Height = 720; }
        var choices = AvailableSizes(monitorWidth, monitorHeight, Fullscreen);
        GameWindowSize best = choices[0]; long distance = long.MaxValue;
        foreach (var size in choices)
        {
            long candidate = Math.Abs((long)Width - size.Width) + Math.Abs((long)Height - size.Height);
            if (candidate < distance) { best = size; distance = candidate; }
        }
        Width = best.Width; Height = best.Height;
    }
    private static float Volume(float value, float fallback)
        => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Math.Max(0, Math.Min(1, value));
}
