using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chase
{
    /// <summary>Lighting, shadows, anti-aliasing and post-processing: the overall look of the game.</summary>
    public static class Look
    {
        public static void Apply(Camera camera)
        {
            // Sharper picture and visible shadows from the high top-down camera.
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = 1f;
                urp.msaaSampleCount = 4;
                urp.shadowDistance = 110f; // the camera is closer now: a shorter range gives sharper shadows
            }

            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            // Warm late-afternoon sun with long, soft-edged shadows.
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional)
                sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Prims.Hex("#ffe2bd");
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .65f;
            sun.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

            // Cool sky light from above, warm bounce from below: soft, colourful shading.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Prims.Hex("#b4d4f5");
            RenderSettings.ambientEquatorColor = Prims.Hex("#a3abbd");
            RenderSettings.ambientGroundColor = Prims.Hex("#5a4f4a");
            // a light haze far up the screen gives depth to the tilted view
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Prims.Hex("#a9b8cc");
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 170f;

            AddPostProcessing();
        }

        static void AddPostProcessing()
        {
            var go = new GameObject("Chase Look");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f; // above the scene's sample volume
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(.6f);

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(20f);
            color.contrast.Override(10f);
            color.postExposure.Override(.3f);

            var lift = profile.Add<LiftGammaGain>(true); // warm highlights, cool shadows
            lift.lift.Override(new Vector4(.96f, .98f, 1.04f, 0f));
            lift.gain.Override(new Vector4(1.04f, 1.01f, .96f, 0f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(.22f);
            vignette.smoothness.Override(.45f);
        }
    }
}
