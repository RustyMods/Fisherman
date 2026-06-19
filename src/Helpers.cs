using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Fisherman;

public static class Helpers
{
    public static bool HasFlagFast(this Heightmap.Biome value,Heightmap.Biome flag)
    {
        return (value & flag) != 0;
    }
    
    private static readonly MethodInfo LoadImage = AccessTools.Method(typeof(ImageConversion), nameof(ImageConversion.LoadImage), new [] { typeof(Texture2D), typeof(byte[]) });
    public static bool LoadImage4x(this Texture2D tex, byte[] data)
    {
        return (bool)LoadImage.Invoke(null, [tex , data]);
    }
    
    public static Sprite RegisterSprite(string fileName, string folderName = "icons")
    {
        Assembly assembly = Assembly.GetExecutingAssembly();

        string path = $"{FishermanPlugin.ModName}.{folderName}.{fileName}";
        using var stream = assembly.GetManifestResourceStream(path);
        if (stream == null) return null;
        byte[] buffer = new byte[stream.Length];
        _ = stream.Read(buffer, 0, buffer.Length);
        Texture2D texture = new Texture2D(2, 2);
        Sprite sprite = texture.LoadImage4x(buffer) ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.zero) : null;
        if (sprite != null) sprite.name = fileName;
        return sprite;
    }
}