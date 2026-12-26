using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chase
{
    /// <summary>
    /// A picture of the street in every direction, taken once at the start of a run (and when the weather changes) and
    /// mirrored in the cars' paint and the windows (_ChaseCity in Shaders/ChaseWorld).
    /// </summary>
    public class CityReflection : MonoBehaviour
    {
        static CityReflection instance;
        RenderTexture cube;
        Camera eye;
        int wait = -1;

        /// <summary>Takes the picture again in a few frames, when the city around the car has been built.</summary>
        public static void Refresh()
        {
            if (!instance) instance = new GameObject("City reflection").AddComponent<CityReflection>();
            instance.wait = 5;
        }

        void LateUpdate()
        {
            if (wait < 0 || --wait >= 0) return;
            var main = Camera.main;
            if (!main) return;
            if (!cube)
            {
                cube = new RenderTexture(128, 128, 16, RenderTextureFormat.DefaultHDR)
                    { dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, name = "City reflection" };
                eye = new GameObject("Eye").AddComponent<Camera>();
                eye.transform.SetParent(transform, false);
                eye.enabled = false;
                eye.allowMSAA = false;
                eye.nearClipPlane = .3f;
                eye.farClipPlane = 300f;
                eye.clearFlags = CameraClearFlags.Skybox;
                var data = eye.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;
                data.renderShadows = false;
                data.requiresColorOption = CameraOverrideOption.Off;
                data.requiresDepthOption = CameraOverrideOption.Off;
            }
            // from a street between two junctions, where shops line both sides
            const float C = Cfg.Cell;
            var p = main.transform.position;
            eye.transform.position = new Vector3(Mathf.Round(p.x / C) * C, 2.4f, (Mathf.Floor(p.z / C) + .5f) * C);
            eye.RenderToCubemap(cube);
            Shader.SetGlobalTexture("_ChaseCity", cube);
            Shader.SetGlobalFloat("_ChaseCityReady", 1f);
        }
    }
}
