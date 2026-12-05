using System.Collections.Generic;
using UnityEngine;

public static class TacticalTextureLibrary
{
    private static readonly Dictionary<string, Texture2D> LoadedTextures = new Dictionary<string, Texture2D>();

    public static Texture2D Load(string textureName)
    {
        if (string.IsNullOrWhiteSpace(textureName))
        {
            return null;
        }

        if (LoadedTextures.TryGetValue(textureName, out Texture2D cached))
        {
            return cached;
        }

        Texture2D texture = Resources.Load<Texture2D>("TacticalTextures/" + textureName);
        LoadedTextures.Add(textureName, texture);
        return texture;
    }

    public static void Apply(Material material, string textureName, Vector2 tiling)
    {
        if (material == null)
        {
            return;
        }

        Texture2D texture = Load(textureName);
        if (texture == null)
        {
            return;
        }

        material.mainTexture = texture;
        material.mainTextureScale = tiling;
    }
}
