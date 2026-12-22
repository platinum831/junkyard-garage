// Small stand-in for the UnityEngine types that the pure game logic uses.
// The real UnityEngine DLLs cannot run outside the Unity Editor (native internal calls).
using System;
using System.Globalization;
using System.Text.Json;

namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public static float Clamp(float v, float min, float max) { return v < min ? min : (v > max ? max : v); }
        public static int Clamp(int v, int min, int max) { return v < min ? min : (v > max ? max : v); }
        public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static int Max(int a, int b) { return a > b ? a : b; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static float Abs(float v) { return Math.Abs(v); }
        public static float Sqrt(float v) { return (float)Math.Sqrt(v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float Repeat(float t, float length) { return Clamp(t - (float)Math.Floor(t / length) * length, 0f, length); }
        public static int CeilToInt(float v) { return (int)Math.Ceiling(v); }
        public static int FloorToInt(float v) { return (int)Math.Floor(v); }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public override string ToString() { return x + "," + y + "," + z; }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color magenta { get { return new Color(1f, 0f, 1f, 1f); } }
        public override string ToString() { return r.ToString("F3") + "," + g.ToString("F3") + "," + b.ToString("F3"); }
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string html, out Color color)
        {
            color = Color.magenta;
            if (string.IsNullOrEmpty(html)) { return false; }
            string s = html.TrimStart('#');
            if (s.Length != 6 && s.Length != 8) { return false; }
            int r, g, b, a = 255;
            if (!int.TryParse(s.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r)) { return false; }
            if (!int.TryParse(s.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g)) { return false; }
            if (!int.TryParse(s.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b)) { return false; }
            if (s.Length == 8 && !int.TryParse(s.Substring(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a)) { return false; }
            color = new Color(r / 255f, g / 255f, b / 255f, a / 255f);
            return true;
        }
    }

    public static class Debug
    {
        public static void Log(string message) { }
        public static void LogWarning(string message) { }
        public static void LogError(string message) { }
    }

    public static class Application
    {
        public static string persistentDataPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "jg-headless");
    }

    // Mimics JsonUtility: public fields, lists, nested [Serializable] classes, pretty output.
    public static class JsonUtility
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = true
        };

        public static string ToJson(object obj, bool prettyPrint) { return JsonSerializer.Serialize(obj, Options); }

        public static T FromJson<T>(string json) { return JsonSerializer.Deserialize<T>(json, Options); }
    }

    // Only Mat.Hex is needed by the tested files. The real Mat.cs needs shaders and is compile-checked separately.
    public static class Mat
    {
        public static Color Hex(string hex)
        {
            Color color;
            if (ColorUtility.TryParseHtmlString(hex, out color)) { return color; }
            return Color.magenta;
        }
    }
}
