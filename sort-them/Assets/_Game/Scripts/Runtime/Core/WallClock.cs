using System;
using UnityEngine;

namespace SortThem
{
    public class WallClock : MonoBehaviour
    {
        public Transform Hour;
        public Transform Minute;
        public Transform Second;

        int _shown = -1;

        void OnEnable() => _shown = -1;

        void Update()
        {
            var now = DateTime.Now;
            if (now.Second == _shown) return;
            _shown = now.Second;
            Show(now.Hour, now.Minute, now.Second);
        }

        public void Show(int hour, int minute, int second)
        {
            Second.localRotation = Quaternion.Euler(0f, 0f, second * 6f);
            Minute.localRotation = Quaternion.Euler(0f, 0f, (minute + second / 60f) * 6f);
            Hour.localRotation = Quaternion.Euler(0f, 0f, (hour % 12 + minute / 60f) * 30f);
        }
    }
}
