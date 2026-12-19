using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Chase
{
    /// <summary>
    /// Slowly turning 3D models of the garage cars, each drawn by its own small camera into a texture
    /// that the garage cards show. The stage sits far below the city, and the cameras run only while
    /// the menu is open.
    /// </summary>
    public class CarPreview : MonoBehaviour
    {
        static CarPreview instance;
        readonly Dictionary<string, RenderTexture> textures = new Dictionary<string, RenderTexture>();
        readonly List<Camera> cameras = new List<Camera>();
        readonly List<Transform> turntables = new List<Transform>();
        bool active;
        string paint = Paints.Stock;

        const int Width = 320, Height = 220;
        static readonly Vector3 Stage = new Vector3(0f, -1000f, 0f);

        /// <summary>The texture showing this car, or null before the stage exists.</summary>
        public static Texture For(string carId) => Ensure().textures.TryGetValue(carId, out var t) ? t : null;

        public static bool Active
        {
            set
            {
                var p = Ensure();
                if (p.active == value) return;
                p.active = value;
                foreach (var c in p.cameras) c.enabled = value;
            }
        }

        static CarPreview Ensure()
        {
            if (instance) return instance;
            instance = new GameObject("Car previews").AddComponent<CarPreview>();
            instance.Build();
            return instance;
        }

        void Build()
        {
            for (int i = 0; i < Cars.All.Length; i++)
            {
                var car = Cars.All[i];
                var spot = Stage + new Vector3(i * 30f, 0f, 0f);

                var turntable = new GameObject(car.Id).transform;
                turntable.SetParent(transform, false);
                turntable.position = spot;
                CarModel.Build(turntable, car.Color, false, CopKind.Car, car.Id, paint);
                turntables.Add(turntable);

                var rt = new RenderTexture(Width, Height, 24) { antiAliasing = 4, name = "Preview " + car.Id };
                textures[car.Id] = rt;

                var cam = new GameObject("Camera " + car.Id).AddComponent<Camera>();
                cam.transform.SetParent(transform, false);
                cam.transform.position = spot + new Vector3(0f, 2.2f, -4.7f);
                cam.transform.LookAt(spot + new Vector3(0f, .55f, 0f));
                cam.fieldOfView = 36f;
                cam.nearClipPlane = .3f;
                cam.farClipPlane = 20f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f); // the card shows through
                cam.targetTexture = rt;
                cam.enabled = active;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;
                data.renderShadows = false;
                cameras.Add(cam);
            }
        }

        /// <summary>Builds the garage cars again in a new paint (see Core/Paints.cs).</summary>
        public static void Repaint(string paint)
        {
            var p = Ensure();
            p.paint = paint;
            for (int i = 0; i < p.turntables.Count; i++)
            {
                var t = p.turntables[i];
                for (int c = t.childCount - 1; c >= 0; c--) Destroy(t.GetChild(c).gameObject);
                var rotation = t.rotation;
                t.rotation = Quaternion.identity; // build upright, then turn back
                CarModel.Build(t, Cars.All[i].Color, false, CopKind.Car, Cars.All[i].Id, paint);
                t.rotation = rotation;
            }
        }

        void Update()
        {
            if (!active) return;
            float angle = Time.unscaledTime * 40f;
            for (int i = 0; i < turntables.Count; i++)
                turntables[i].rotation = Quaternion.Euler(0f, angle + i * 50f, 0f);
        }
    }
}
