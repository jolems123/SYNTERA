using UnityEngine;

namespace Syntera
{
    // Sky, haze, ambient light and soft shadows. Uses built-in Unity features only.
    public static class SynteraAtmosphere
    {
        public const string SkyShader = "Skybox/Procedural"; // kept in builds by SynteraEditorTools

        public static void Apply(Light sun)
        {
            sun.color = new Color(1f, .95f, .86f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .8f;
            sun.shadowBias = .04f;
            sun.shadowNormalBias = .4f;
            RenderSettings.sun = sun;
            QualitySettings.shadowDistance = 110f;

            var shader = Shader.Find(SkyShader);
            if (shader != null)
            {
                var sky = new Material(shader);
                sky.SetColor("_SkyTint", new Color(.45f, .52f, .6f));
                sky.SetColor("_GroundColor", new Color(.42f, .42f, .4f));
                sky.SetFloat("_AtmosphereThickness", .85f);
                sky.SetFloat("_Exposure", 1.15f);
                sky.SetFloat("_SunSize", .035f);
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.52f, .62f, .74f);
            RenderSettings.ambientEquatorColor = new Color(.46f, .48f, .5f);
            RenderSettings.ambientGroundColor = new Color(.24f, .23f, .21f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.68f, .75f, .81f);
            RenderSettings.fogDensity = .006f;
        }
    }
}
