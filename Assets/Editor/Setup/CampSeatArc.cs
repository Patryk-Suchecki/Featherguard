using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class CampSeatArc
    {
        public static List<SeatPlacement> Extend(IReadOnlyList<SeatPlacement> layout, Vector3 fire, int count, Func<float, float, float> groundHeight)
        {
            var seats = layout.Take(count).ToList();
            if (seats.Count >= count || layout.Count < 2) return seats;

            var first = Polar(layout[0], fire);
            var last = Polar(layout[^1], fire);
            float step = (last.Angle - first.Angle) / (layout.Count - 1);
            for (int i = 1; seats.Count < count; i++)
            {
                seats.Add(Seat(fire, first.Angle - step * i, first.Radius, groundHeight));
                if (seats.Count < count)
                    seats.Add(Seat(fire, last.Angle + step * i, last.Radius, groundHeight));
            }
            return seats;
        }

        static (float Angle, float Radius) Polar(SeatPlacement seat, Vector3 fire)
        {
            float dx = seat.position[0] - fire.x;
            float dz = seat.position[2] - fire.z;
            return (Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, Mathf.Sqrt(dx * dx + dz * dz));
        }

        static SeatPlacement Seat(Vector3 fire, float angle, float radius, Func<float, float, float> groundHeight)
        {
            float radians = angle * Mathf.Deg2Rad;
            float x = fire.x + Mathf.Sin(radians) * radius;
            float z = fire.z + Mathf.Cos(radians) * radius;
            return new SeatPlacement { position = new[] { x, groundHeight(x, z), z }, yaw = Mathf.DeltaAngle(0f, angle + 180f) };
        }
    }
}
