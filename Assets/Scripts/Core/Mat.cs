using System.Collections.Generic;
using UnityEngine;

namespace JunkyardGarage
{
    /// <summary>Creates and caches materials for the custom built-in pipeline shaders.</summary>
    public static class Mat
    {
        private static Dictionary<string, Material> cache;
        private static Shader litShader;
        private static Shader unlitShader;
        private static Shader transparentShader;

        public static void Reset()
        {
            cache = new Dictionary<string, Material>();
            litShader = Resources.Load<Shader>("Shaders/JunkyardLit");
            unlitShader = Resources.Load<Shader>("Shaders/JunkyardUnlit");
            transparentShader = Resources.Load<Shader>("Shaders/JunkyardTransparent");

            if (litShader == null)
            {
                litShader = Shader.Find("Standard");
            }
            if (unlitShader == null)
            {
                unlitShader = Shader.Find("Unlit/Color");
            }
            if (transparentShader == null)
            {
                transparentShader = Shader.Find("Sprites/Default");
            }

            if (litShader == null || unlitShader == null)
            {
                Debug.LogError("Junkyard Garage: shaders are missing from Resources/Shaders.");
            }
        }

        public static Color Hex(string hex)
        {
            Color color;
            if (ColorUtility.TryParseHtmlString(hex, out color))
            {
                return color;
            }
            return Color.magenta;
        }

        public static Material Lit(Color color, float smoothness = 0.2f, float metallic = 0f)
        {
            EnsureReady();
            string key = "L|" + ColorKey(color) + "|" + smoothness.ToString("F2") + "|" + metallic.ToString("F2");
            Material cached;
            if (cache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Material material = new Material(litShader);
            material.name = "Lit_" + key;
            material.SetColor("_Color", color);
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            cache[key] = material;
            return material;
        }

        public static Material Unlit(Color color)
        {
            EnsureReady();
            string key = "U|" + ColorKey(color);
            Material cached;
            if (cache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Material material = new Material(unlitShader);
            material.name = "Unlit_" + key;
            material.SetColor("_Color", color);
            cache[key] = material;
            return material;
        }

        public static Material Transparent(Color color)
        {
            EnsureReady();
            string key = "T|" + ColorKey(color);
            Material cached;
            if (cache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Material material = new Material(transparentShader);
            material.name = "Transparent_" + key;
            material.SetColor("_Color", color);
            cache[key] = material;
            return material;
        }

        /// <summary>Returns a private copy that can be changed without touching the cache.</summary>
        public static Material Instance(Material source)
        {
            return new Material(source);
        }

        private static void EnsureReady()
        {
            if (cache == null || litShader == null || unlitShader == null || transparentShader == null)
            {
                Reset();
            }
        }

        private static string ColorKey(Color color)
        {
            return color.r.ToString("F3") + "," + color.g.ToString("F3") + "," + color.b.ToString("F3") + "," + color.a.ToString("F3");
        }
    }
}
