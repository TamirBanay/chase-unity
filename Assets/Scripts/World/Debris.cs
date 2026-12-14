using UnityEngine;

namespace Chase
{
    /// <summary>Cheap explosion: a burst of small cubes that fly, bounce and shrink away.</summary>
    public class Debris : MonoBehaviour
    {
        static readonly Color[] Colors =
        {
            Prims.Hex("#ffc533"), Prims.Hex("#ff6a2b"), Prims.Hex("#ff3d47"), Prims.Hex("#9aa1ab"),
        };

        Vector3 velocity;
        float life, maxLife, size;

        public static void Burst(Vector3 at, int count = 16)
        {
            for (int k = 0; k < count; k++)
            {
                float size = Random.Range(.3f, .7f);
                var g = Prims.GlowBox(null, at + Vector3.up, Vector3.one * size, Colors[k % Colors.Length], k % 4 == 3 ? .4f : 2.5f);
                var d = g.AddComponent<Debris>();
                d.size = size;
                d.velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(.6f, 1.6f), Random.Range(-1f, 1f)) * Random.Range(6f, 16f);
                d.life = d.maxLife = Random.Range(.6f, 1.1f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            velocity.y -= 30f * dt;
            var p = transform.position + velocity * dt;
            if (p.y < .2f) { p.y = .2f; velocity *= .5f; velocity.y = Mathf.Abs(velocity.y) * .3f; }
            transform.position = p;
            transform.Rotate(velocity * 20f * dt);

            life -= dt;
            transform.localScale = Vector3.one * size * Mathf.Max(0f, life / maxLife);
            if (life <= 0f) { Destroy(this); Prims.Recycle(gameObject); }
        }
    }
}
