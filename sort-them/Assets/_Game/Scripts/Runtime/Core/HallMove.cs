using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SortThem
{
    public static class HallMove
    {
        const float Extra = 1.25f;
        const float Min = -14f, OldInner = -4f, OldMax = 14f, Inner = -1.5f, Max = 16.5f;
        const int MovedCars = 20;
        const float FrameBudget = 0.008f;
        const float CastHeight = 8f;
        const float SettleShare = 0.3f;
        const float WaveTail = 2f;
        const float WaveCalm = 0.4f;
        const float WaveMaxTime = 25f;
        const float WaveLastTime = 3f;
        const int WavePasses = 2;
        const int WaveAwake = 1000;

        static readonly Collider[] Hits = new Collider[32];

        public static int Moved { get; private set; }
        public static int Dropped { get; private set; }
        public static int Relocated { get; private set; }
        public static int Steps { get; private set; }
        public static int Left { get; private set; }
        public static float Seconds { get; private set; }

        static bool _stepping;

        static float Shift(float t)
        {
            if (t < -9.88f) return t + Mathf.Lerp(0f, Extra, Mathf.InverseLerp(-13.13f, -9.88f, t));
            return t + Mathf.Lerp(Extra, Extra * 2f, Mathf.InverseLerp(-8.12f, -4.87f, t));
        }

        static bool Within(Vector3 p, float inner, float max) =>
            p.x > Min && p.z > Min && p.x < max && p.z < max && (p.x < inner || p.z < inner);

        public static bool Inside(Vector3 p) => Within(p, Inner, Max);

        public static bool NeedsMap(SaveData save)
        {
            if (save.Layout >= 2) return false;
            int outside = 0;
            foreach (var car in save.Cars)
                if (car.State == CarState.Loose && !Within(SaveData.Position(car), OldInner, OldMax)) outside++;
            return outside < MovedCars;
        }

        public static Vector3 Map(Vector3 p) => new Vector3(Shift(p.x), p.y, Shift(p.z));

        public static IEnumerator Settle(List<CarInstance> cars, GameConfig cfg, Action<float> progress)
        {
            Moved = Dropped = Relocated = 0;
            var loose = new List<CarInstance>();
            foreach (var car in cars)
                if (car.State == CarState.Loose && car.gameObject.activeSelf && car.Col is BoxCollider) loose.Add(car);
            loose.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
            foreach (var car in loose)
            {
                if (!car.Body.isKinematic) car.Body.isKinematic = true;
                car.Col.enabled = false;
            }
            Physics.SyncTransforms();
            var rng = new System.Random(loose.Count);
            float frameStart = Time.realtimeSinceStartup;
            for (int i = 0; i < loose.Count; i++)
            {
                var car = loose[i];
                var p = car.transform.position;
                var q = car.transform.rotation;
                var from = p;
                if (!Rest(car, ref p, ref q) || Through(from, p) || !Inside(p)) Relocate(car, cfg, rng, out p, out q);
                car.SetLoose(p, q, true);
                car.Col.enabled = true;
                Physics.SyncTransforms();
                Moved++;
                if (Time.realtimeSinceStartup - frameStart < FrameBudget) continue;
                progress?.Invoke((i + 1f) / loose.Count * SettleShare);
                yield return null;
                frameStart = Time.realtimeSinceStartup;
            }
        }

        static void Relocate(CarInstance car, GameConfig cfg, System.Random rng, out Vector3 p, out Quaternion q)
        {
            var zone = PileDrop.Point(cfg, PileDrop.PickZone(cfg, rng), rng);
            p = new Vector3(zone.x, cfg.FloorY + 2.5f, zone.z);
            q = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            Rest(car, ref p, ref q);
            Relocated++;
        }

        static bool Through(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, Physics.AllLayers & ~(1 << Layers.LooseItems) & ~(1 << Layers.Player), QueryTriggerInteraction.Ignore);

        public static IEnumerator Wave(List<CarInstance> cars, GameConfig cfg, Vector3 origin, Action<float> progress)
        {
            Steps = Left = 0;
            var queue = new List<(float dist, CarInstance car)>();
            var starts = new Dictionary<CarInstance, Vector3>();
            foreach (var car in cars)
            {
                if (car.State != CarState.Loose || !car.gameObject.activeSelf) continue;
                var d = car.transform.position - origin;
                d.y = 0f;
                queue.Add((d.magnitude, car));
                starts[car] = car.transform.position;
            }
            queue.Sort((a, b) => a.dist.CompareTo(b.dist));
            var awake = new List<(float dist, CarInstance car, float calm)>();
            float step = Time.fixedDeltaTime;
            float began = Time.realtimeSinceStartup, giveUp = began + WaveMaxTime;
            int next = 0, moving = 0, pass = 0;
            float last = 0f;
            BeginSteps();
            while ((next < queue.Count || awake.Count > 0) && Time.realtimeSinceStartup < giveUp)
            {
                float frameStart = Time.realtimeSinceStartup;
                do
                {
                    while (next < queue.Count && moving < WaveAwake)
                    {
                        moving++;
                        var (dist, car) = queue[next++];
                        car.Unfreeze();
                        awake.Add((dist, car, 0f));
                    }
                    Physics.Simulate(step);
                    Steps++;
                    last = next < queue.Count ? 0f : last + step;
                    moving = 0;
                    float front = next < queue.Count ? queue[next].dist - WaveTail : float.MaxValue;
                    for (int i = awake.Count - 1; i >= 0; i--)
                    {
                        var (dist, car, calm) = awake[i];
                        var body = car.Body;
                        bool still = body.IsSleeping() || body.linearVelocity.sqrMagnitude < 0.0025f && body.angularVelocity.sqrMagnitude < 0.04f;
                        calm = still ? calm + step : 0f;
                        if (calm < WaveCalm) moving++;
                        if (last < WaveLastTime && (calm < WaveCalm || dist > front))
                        {
                            awake[i] = (dist, car, calm);
                            continue;
                        }
                        car.Freeze();
                        awake[i] = awake[awake.Count - 1];
                        awake.RemoveAt(awake.Count - 1);
                    }
                }
                while ((next < queue.Count || awake.Count > 0) && Time.realtimeSinceStartup - frameStart < FrameBudget);
                progress?.Invoke(SettleShare + (1f - SettleShare) * (pass + next / Mathf.Max(1f, queue.Count)) / WavePasses);
                if (next >= queue.Count && awake.Count == 0 && ++pass < WavePasses) { next = moving = 0; last = 0f; }
                yield return null;
            }
            Left = pass < WavePasses ? queue.Count - next + awake.Count : 0;
            EndSteps();
            Seconds = Time.realtimeSinceStartup - began;
            Physics.SyncTransforms();
            var rng = new System.Random(queue.Count);
            foreach (var (car, start) in starts)
            {
                if (!Through(start, car.transform.position) && Inside(car.transform.position)) continue;
                car.Col.enabled = false;
                Relocate(car, cfg, rng, out var p, out var q);
                car.SetLoose(p, q, true);
                car.Col.enabled = true;
                Physics.SyncTransforms();
            }
            progress?.Invoke(1f);
        }

        static void BeginSteps()
        {
            _stepping = true;
            Physics.simulationMode = SimulationMode.Script;
        }

        public static void EndSteps()
        {
            if (!_stepping) return;
            _stepping = false;
            Physics.simulationMode = SimulationMode.FixedUpdate;
        }

        static bool Rest(CarInstance car, ref Vector3 p, ref Quaternion q)
        {
            var box = (BoxCollider)car.Col;
            var scale = car.transform.lossyScale;
            var offset = Vector3.Scale(box.center, scale);
            var half = Vector3.Scale(box.size, scale) * 0.46f;
            int cars = 1 << Layers.LooseItems;
            int world = Physics.AllLayers & ~cars & ~(1 << Layers.Player);

            bool clear = false;
            for (int pass = 0; pass < 8; pass++)
            {
                int n = Physics.OverlapBoxNonAlloc(p + q * offset, half, Hits, q, world, QueryTriggerInteraction.Ignore);
                if (n == 0) { clear = true; break; }
                bool pushed = false;
                for (int i = 0; i < n && !pushed; i++)
                {
                    var o = Hits[i];
                    if (!Escape(p + q * offset, q, half, o, out var push)) continue;
                    p += push;
                    pushed = true;
                }
                if (!pushed) break;
            }
            if (!clear) return false;
            if (Physics.CheckBox(p + q * offset, half, q, cars, QueryTriggerInteraction.Ignore)) return true;
            if (!Physics.BoxCast(p + q * offset, half, Vector3.down, out var hit, q, CastHeight, world | cars, QueryTriggerInteraction.Ignore)) return false;
            if (hit.distance < 0.03f) return true;

            Dropped++;
            var flat = Flatten(q, hit.normal);
            var from = p + Vector3.up * 0.05f;
            if (hit.normal.y > 0.7f
                && !Physics.CheckBox(from + flat * offset, half, flat, world | cars, QueryTriggerInteraction.Ignore)
                && Physics.BoxCast(from + flat * offset, half, Vector3.down, out var flatHit, flat, CastHeight, world | cars, QueryTriggerInteraction.Ignore))
            {
                q = flat;
                p = from;
                hit = flatHit;
            }
            p += Vector3.down * Mathf.Max(0f, hit.distance - half.y * 0.08f);
            return true;
        }

        static bool Escape(Vector3 center, Quaternion q, Vector3 half, Collider other, out Vector3 push)
        {
            var b = other.bounds;
            Vector3 x = q * new Vector3(half.x, 0f, 0f), y = q * new Vector3(0f, half.y, 0f), z = q * new Vector3(0f, 0f, half.z);
            var e = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            float best = float.MaxValue;
            push = Vector3.zero;
            Consider(b.max.x - (center.x - e.x), Vector3.right, ref best, ref push);
            Consider(center.x + e.x - b.min.x, Vector3.left, ref best, ref push);
            Consider(b.max.z - (center.z - e.z), Vector3.forward, ref best, ref push);
            Consider(center.z + e.z - b.min.z, Vector3.back, ref best, ref push);
            Consider(b.max.y - (center.y - e.y), Vector3.up, ref best, ref push);
            return best < 1.5f;
        }

        static void Consider(float depth, Vector3 dir, ref float best, ref Vector3 push)
        {
            if (depth <= 0f || depth >= best) return;
            best = depth;
            push = dir * (depth + 0.005f);
        }

        static Quaternion Flatten(Quaternion q, Vector3 normal)
        {
            Vector3 up = q * Vector3.up, right = q * Vector3.right;
            float u = Vector3.Dot(up, normal), r = Vector3.Dot(right, normal);
            var axis = Mathf.Abs(u) >= Mathf.Abs(r) ? up * Mathf.Sign(u) : right * Mathf.Sign(r);
            return Quaternion.FromToRotation(axis, normal) * q;
        }
    }
}
