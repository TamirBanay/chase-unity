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
                // the wet road mirrors the picture itself; phones with little memory get the sky mirrored instead
                bool strong = SystemInfo.systemMemorySize > 3500;
                urp.supportsCameraDepthTexture = urp.supportsCameraOpaqueTexture = strong;
                Shader.SetGlobalFloat("_ChaseMirror", strong ? 1f : 0f);
                urp.shadowDistance = CameraFollow.StreetLevel ? 55f : 110f; // a shorter range gives sharper shadows
            }

            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;

            // The sun; its colour and strength, the ambient light and the haze come from the weather (Weather.Apply).
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional)
                sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .82f;
            sun.transform.rotation = Quaternion.Euler(38f, -48f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true; // a haze far up the screen gives depth to the tilted view
            RenderSettings.fogMode = FogMode.Linear;
            Weather.Apply(WeatherKind.Clear);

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
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(.95f);
            bloom.intensity.Override(.75f);
            bloom.scatter.Override(.72f);

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-4f);
            color.contrast.Override(8f);
            color.postExposure.Override(.75f);

            var lift = profile.Add<LiftGammaGain>(true); // film grading: teal shadows, warm highlights
            lift.lift.Override(new Vector4(.94f, 1f, 1.05f, 0f));
            lift.gain.Override(new Vector4(1.04f, 1.01f, .96f, 0f));

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(.18f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(.34f);
            vignette.smoothness.Override(.45f);
        }
    }
}
