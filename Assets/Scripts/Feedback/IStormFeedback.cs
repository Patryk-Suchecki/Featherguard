using UnityEngine;

namespace Featherguard.Feedback
{
    public interface IStormFeedback
    {
        Vector3 SkyAbove(Vector3 point);
        void Bolt(Vector3 from, Vector3 to, float width, in ShardColors colors, float seconds);
        void Gather(Transform anchor, Vector3 offset, float size, in ShardColors colors, float seconds);
        void Electrify(Transform anchor, Vector3 offset, Vector2 size, in ShardColors colors, float seconds);
        void Sign(Vector3 ground, float radius, in ShardColors colors, float seconds);
        void Updraft(Vector3 ground, float radius, in ShardColors colors, float seconds);
        void Sky(in ShardColors colors, float seconds);
        void Flash();
    }
}
