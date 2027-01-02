using UnityEngine;

namespace Featherguard.Feedback
{
    public sealed class StormFeedback : IStormFeedback
    {
        const float SkyLevel = 1.04f;

        readonly Material material;
        readonly Material clouds;
        readonly Camera camera;
        StormSky sky;

        public StormFeedback(Material material, Material clouds, Camera camera)
        {
            this.material = material;
            this.clouds = clouds;
            this.camera = camera;
        }

        public Vector3 SkyAbove(Vector3 point)
        {
            var screen = camera.WorldToViewportPoint(point);
            return camera.ViewportToWorldPoint(new Vector3(screen.x + Random.Range(-0.05f, 0.05f), Mathf.Max(SkyLevel, screen.y + 0.1f), screen.z));
        }

        public void Bolt(Vector3 from, Vector3 to, float width, in ShardColors colors, float seconds) =>
            LightningBolt.Spawn(from, to, width, colors, seconds, material, camera);

        public void Gather(Transform anchor, Vector3 offset, float size, in ShardColors colors, float seconds) =>
            Crackle.Spawn(anchor, offset, Vector2.one * size, 5, true, colors, seconds, material, camera);

        public void Electrify(Transform anchor, Vector3 offset, Vector2 size, in ShardColors colors, float seconds) =>
            Crackle.Spawn(anchor, offset, size, 6, false, colors, seconds, material, camera);

        public void Sign(Vector3 ground, float radius, in ShardColors colors, float seconds) =>
            ThunderSign.Spawn(ground, radius, colors, seconds, material, camera);

        public void Updraft(Vector3 ground, float radius, in ShardColors colors, float seconds) =>
            Feedback.Updraft.Spawn(ground, radius, colors, seconds, material, camera);

        public void Sky(float seconds)
        {
            if (clouds != null) sky = StormSky.Spawn(seconds, material, clouds, camera);
        }

        public void Flash(Vector3 point)
        {
            if (sky != null) sky.Flash(point);
        }
    }
}
