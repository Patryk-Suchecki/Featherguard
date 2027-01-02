using UnityEngine;

namespace Featherguard.Feedback
{
    public interface IBrambleFeedback
    {
        void Runner(Vector3 from, Vector3 to, float width, in ShardColors colors, float seconds);
        void Coil(Vector3 ground, float radius, float height, in ShardColors colors, float seconds);
        void Hedge(Vector3 ground, Vector3 facing, float length, float height, in ShardColors colors, float seconds);
        void Leaves(Vector3 ground, float radius, in ShardColors colors, float seconds);
    }
}
