using UnityEngine;
using UnityEngine.Rendering;

namespace JunkyardGarage
{
    /// <summary>Drives the sun, moon, sky, fog, windows, streetlights, and headlight schedule from the hour.</summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        public bool IsLightsOn { get; private set; }

        private Light sun;
        private Light moon;
        private Camera cam;
        private Material windowMaterial;
        private Material lampMaterial;
        private Light[] streetLights;

        private static readonly float[] KeyHours = { 0f, 4.8f, 6.3f, 8.0f, 16.5f, 18.4f, 20.0f, 24f };
        private static readonly Color[] KeySky =
        {
            Mat.Hex("#0a1020"), Mat.Hex("#0a1020"), Mat.Hex("#d98a6e"), Mat.Hex("#78b3df"),
            Mat.Hex("#78b3df"), Mat.Hex("#de8a62"), Mat.Hex("#0a1020"), Mat.Hex("#0a1020")
        };
        private static readonly Color[] KeyAmbient =
        {
            Mat.Hex("#182238"), Mat.Hex("#182238"), Mat.Hex("#5d5468"), Mat.Hex("#98a8b8"),
            Mat.Hex("#98a8b8"), Mat.Hex("#6d5762"), Mat.Hex("#182238"), Mat.Hex("#182238")
        };

        private static readonly Color WindowDay = Mat.Hex("#182633");
        private static readonly Color WindowNight = Mat.Hex("#ffd98a");
        private static readonly Color LampDay = Mat.Hex("#494a45");
        private static readonly Color LampNight = Mat.Hex("#ffe2a6");
        private static readonly Color SunLow = Mat.Hex("#ffb377");
        private static readonly Color SunHigh = Mat.Hex("#fff6e4");
        private static readonly Color MoonColor = Mat.Hex("#8fa8d8");

        Material countySky;
        public void Initialize(Camera cameraComponent, Material windows, Material lamps, Light[] streetLightsArray)
        {
            cam = cameraComponent;
            countySky=new Material(Resources.Load<Shader>("Shaders/CountySky"));
            RenderSettings.skybox=countySky;
            cam.clearFlags=CameraClearFlags.Skybox;
            windowMaterial = windows;
            lampMaterial = lamps;
            streetLights = streetLightsArray;

            GameObject sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = SunHigh;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;

            GameObject moonGo = new GameObject("Moon");
            moonGo.transform.SetParent(transform, false);
            moonGo.transform.rotation = Quaternion.Euler(52f, 145f, 0f);
            moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = MoonColor;
            moon.intensity = 0.18f;
            moon.shadows = LightShadows.None;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 385f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
        }

        public void Apply(float hour)
        {
            float h = Mathf.Repeat(hour, 24f);
            Color sky = Evaluate(KeyHours, KeySky, h);
            Color ambient = Evaluate(KeyHours, KeyAmbient, h);

            float sunAngle = (h - 6f) * 15f;
            float elevation = Mathf.Sin(sunAngle * Mathf.Deg2Rad);
            float day = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elevation * 4f));
            float night = 1f - day;

            if (sun != null)
            {
                sun.enabled = elevation > -0.02f;
                float clampedAngle = Mathf.Clamp(sunAngle, 6f, 174f);
                sun.transform.rotation = Quaternion.Euler(clampedAngle, -35f, 0f);
                sun.intensity = Mathf.Lerp(0.2f, 1.15f, day);
                sun.color = Color.Lerp(SunLow, SunHigh, Mathf.Clamp01(elevation * 2.2f));
            }
            if (moon != null)
            {
                moon.enabled = elevation <= 0.02f;
                moon.intensity = 0.2f * night;
            }

            RenderSettings.ambientSkyColor=ambient*1.08f;
            RenderSettings.ambientEquatorColor=ambient*.93f;
            RenderSettings.ambientGroundColor=ambient*new Color(.67f,.62f,.54f);
            sky=Color.Lerp(sky,new Color(.78f,.865f,.89f),.67f*day);
            countySky.SetColor("_Horizon",sky);
            countySky.SetVector("_SunDir",-sun.transform.forward);
            countySky.SetFloat("_Day",day);
            RenderSettings.fogColor = sky;
            if (cam != null)
            {
                cam.backgroundColor = sky;
            }

            if (windowMaterial != null)
            {
                windowMaterial.SetColor("_Color", Color.Lerp(WindowDay, WindowNight, night));
            }
            if (lampMaterial != null)
            {
                lampMaterial.SetColor("_Color", Color.Lerp(LampDay, LampNight, night));
            }

            IsLightsOn = elevation < 0.08f;
            if (streetLights != null)
            {
                for (int i = 0; i < streetLights.Length; i++)
                {
                    if (streetLights[i] != null)
                    {
                        streetLights[i].enabled = IsLightsOn;
                    }
                }
            }
        }

        private static Color Evaluate(float[] hours, Color[] colors, float h)
        {
            if (h <= hours[0])
            {
                return colors[0];
            }
            for (int i = 0; i < hours.Length - 1; i++)
            {
                if (h >= hours[i] && h <= hours[i + 1])
                {
                    float span = Mathf.Max(0.0001f, hours[i + 1] - hours[i]);
                    float t = Mathf.Clamp01((h - hours[i]) / span);
                    return Color.Lerp(colors[i], colors[i + 1], t);
                }
            }
            return colors[colors.Length - 1];
        }
    }
}

