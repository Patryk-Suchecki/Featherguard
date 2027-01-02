using UnityEngine;

namespace Featherguard.Feedback
{
    public sealed class BrambleFeedback : IBrambleFeedback
    {
        readonly Material material;
        readonly Camera camera;

        public BrambleFeedback(Material material, Camera camera)
        {
            this.material = material;
            this.camera = camera;
        }

        public void Runner(Vector3 from, Vector3 to, float width, in ShardColors colors, float seconds) =>
            Brambles.Runner(from, to, width, colors, seconds, material, camera);

        public void Coil(Vector3 ground, float radius, float height, in ShardColors colors, float seconds) =>
            Brambles.Coil(ground, radius, height, colors, seconds, material, camera);

        public void Hedge(Vector3 ground, Vector3 facing, float length, float height, in ShardColors colors, float seconds) =>
            Brambles.Hedge(ground, facing, length, height, colors, seconds, material, camera);

        public void Leaves(Vector3 ground, float radius, in ShardColors colors, float seconds) =>
            Updraft.Spawn(ground, radius, colors, seconds, material, camera);
    }
}
