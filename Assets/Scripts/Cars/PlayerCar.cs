using UnityEngine;

namespace Chase
{
    /// <summary>The player's car: always drives forward, the player only steers.</summary>
    public class PlayerCar : MonoBehaviour
    {
        public CarDef Def { get; private set; }
        public Vector2 pos;
        public float heading = Mathf.PI / 2f; // radians, PI/2 = facing +Z (up the screen)
        public float speed;
        public int hearts;
        public float invulnerable;

        Transform model;

        public Vector2 Dir => new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));

        public void Init(CarDef def)
        {
            Def = def;
            pos = Vector2.zero;
            heading = Mathf.PI / 2f;
            speed = 0f;
            hearts = def.Hearts;
            invulnerable = 1.5f;
            if (model) Destroy(model.gameObject);
            model = CarModel.Build(transform, def.Color, false).model;
            gameObject.SetActive(true);
            Apply();
        }

        /// <param name="steer">-1 = left, +1 = right</param>
        public void Tick(float dt, float steer)
        {
            heading -= steer * Def.Turn * dt * Mathf.Min(1f, speed / 14f + .3f);
            speed = Mathf.Min(Def.Speed, speed + Cfg.PlayerAccel * dt);
            pos += Dir * speed * dt;

            if (CityGrid.Collide(ref pos, Cfg.CarRadius, heading, out var n))
            {
                float into = -Vector2.Dot(Dir, n);
                if (into > 0f) speed *= 1f - .75f * into; // scraping a wall slows you down
            }

            invulnerable -= dt;
            model.gameObject.SetActive(invulnerable <= 0f || Mathf.FloorToInt(invulnerable * 10f) % 2 == 0);
            Apply();
        }

        void Apply()
        {
            transform.position = CityGrid.ToWorld(pos);
            transform.rotation = CityGrid.Rotation(heading);
        }
    }
}
