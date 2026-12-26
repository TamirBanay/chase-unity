using System.Collections.Generic;
using UnityEngine;

namespace Chase
{
    /// <summary>
    /// The detailed cars (Resources/Models/Real, by Daniel Zhabotinsky, CC BY 4.0, made ready by Editor/CarBaker): sedan, sport,
    /// van, taxi, police, swat and suv. Wheels turn, and the paint is the material's colour.
    /// </summary>
    public static class RealCar
    {
        static readonly Dictionary<(string, Color), Material> paints = new Dictionary<(string, Color), Material>();

        /// <summary>Adds the car to 'parent', front along +Z, standing on y = 0. No model in the result if it is missing.</summary>
        public static CarParts Spawn(string name, Transform parent, Color paint)
        {
            var prefab = Resources.Load<GameObject>("Models/Real/" + name);
            if (!prefab) return default;
            var car = Object.Instantiate(prefab, parent, false).transform;
            car.name = "Model";
            car.gameObject.AddComponent<Wheels>().Init();
            var red = car.Find("Red"); var blue = car.Find("Blue");
            var body = car.Find("Body").GetComponent<Renderer>();
            if (!paints.TryGetValue((name, paint), out var mat) || !mat)
                paints[(name, paint)] = mat = new Material(body.sharedMaterial) { color = paint };
            foreach (var r in car.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            return new CarParts { model = car, red = red ? red.GetComponent<Renderer>() : null, blue = blue ? blue.GetComponent<Renderer>() : null };
        }
    }
}
