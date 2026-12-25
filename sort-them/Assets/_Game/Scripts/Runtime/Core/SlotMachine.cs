using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SortThem
{
    public class SlotMachine : MonoBehaviour
    {
        public bool Reels;
        public GameObject Other;
        public MeshFilter Body;
        public Transform BallRoot;
        public Transform Knob;
        public Transform ExitBall;
        public Vector3 PitSize = new Vector3(0.56f, 0.4f, 0.46f);
        public float PitFloor = 0.07f;
        public float BallRadius = 0.065f;
        public Mesh BallMesh;
        public Material[] PrizeMaterials = System.Array.Empty<Material>();
        public Material BombMaterial;
        public PhysicsMaterial BallPhysics;
        public float ExitDepth = 0.14f;
        public float SettleTime = 3f;

        struct Ball
        {
            public Rigidbody Body;
            public bool Bomb;
        }

        readonly List<Ball> _balls = new List<Ball>();
        MeshFilter _exitFilter;
        MeshRenderer _exitRenderer;
        Vector3 _exitRest;
        float _freezeAt;
        bool _frozen = true;
        bool _syncBalls;

        public bool Dispensing { get; private set; }
        public bool BallReady { get; private set; }
        public bool Busy => Dispensing || BallReady;
        public UpgradeData Reward { get; private set; }
        public bool Bomb { get; private set; }

        public MeshFilter OutlineMesh => BallReady && _exitFilter != null ? _exitFilter : Body;

        void Awake()
        {
            if (Reels != SlotVariant.Reels)
            {
                if (Other != null) Other.SetActive(true);
                gameObject.SetActive(false);
                return;
            }
            if (ExitBall == null) return;
            _exitFilter = ExitBall.GetComponent<MeshFilter>();
            _exitRenderer = ExitBall.GetComponent<MeshRenderer>();
            _exitRest = ExitBall.localPosition;
            ExitBall.gameObject.SetActive(false);
        }

        IEnumerator Start()
        {
            while (GameManager.I == null || !GameManager.I.Ready) yield return null;
            var gm = GameManager.I;
            Fill(gm.Upgrades.SlotRemaining, gm.BombsLeft);
            gm.Upgrades.Changed += OnUpgradeChanged;
        }

        void OnDestroy()
        {
            if (GameManager.I != null && GameManager.I.Upgrades != null) GameManager.I.Upgrades.Changed -= OnUpgradeChanged;
        }

        void OnUpgradeChanged(UpgradeData data) => _syncBalls = true;

        void SyncBalls()
        {
            _syncBalls = false;
            int extra = -GameManager.I.Upgrades.SlotRemaining;
            foreach (var b in _balls) if (!b.Bomb) extra++;
            for (; extra > 0; extra--) Drop(false);
        }

        void Update()
        {
            if (_syncBalls && !Busy) SyncBalls();
            if (_frozen || Time.time < _freezeAt) return;
            _frozen = true;
            foreach (var b in _balls) if (b.Body != null) b.Body.isKinematic = true;
        }

        void Fill(int prizes, int bombs)
        {
            if (BallRoot == null || BallMesh == null) return;
            int total = prizes + bombs;
            var kinds = new List<bool>(total);
            for (int i = 0; i < total; i++) kinds.Add(i < bombs);
            var rng = new System.Random(7);
            for (int i = total - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (kinds[i], kinds[j]) = (kinds[j], kinds[i]);
            }
            float step = BallRadius * 2.08f;
            int nx = Mathf.Max(1, Mathf.FloorToInt(PitSize.x / step));
            int nz = Mathf.Max(1, Mathf.FloorToInt(PitSize.z / step));
            for (int i = 0; i < total; i++)
            {
                int layer = i / (nx * nz), cell = i % (nx * nz);
                float shift = (layer & 1) * step * 0.25f;
                var local = new Vector3(
                    (cell % nx - (nx - 1) * 0.5f) * step + shift + (float)(rng.NextDouble() - 0.5) * 0.01f,
                    PitFloor + BallRadius * 1.1f + layer * step * 0.9f,
                    (cell / nx - (nz - 1) * 0.5f) * step - shift + (float)(rng.NextDouble() - 0.5) * 0.01f);
                var go = new GameObject("Ball");
                go.transform.SetParent(BallRoot, false);
                go.transform.localPosition = local;
                go.transform.localRotation = Quaternion.Euler(rng.Next(360), rng.Next(360), rng.Next(360));
                go.transform.localScale = Vector3.one * (BallRadius * 2f);
                go.AddComponent<MeshFilter>().sharedMesh = BallMesh;
                bool bomb = kinds[i];
                go.AddComponent<MeshRenderer>().sharedMaterial = bomb || PrizeMaterials.Length == 0 ? BombMaterial : PrizeMaterials[rng.Next(PrizeMaterials.Length)];
                var col = go.AddComponent<SphereCollider>();
                col.radius = 0.5f;
                col.sharedMaterial = BallPhysics;
                var body = go.AddComponent<Rigidbody>();
                body.mass = 0.05f;
                body.angularDamping = 0.6f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                _balls.Add(new Ball { Body = body, Bomb = bomb });
            }
            Wake();
        }

        void Wake()
        {
            _frozen = false;
            _freezeAt = Time.time + SettleTime;
            foreach (var b in _balls)
            {
                if (b.Body == null) continue;
                b.Body.isKinematic = false;
                b.Body.WakeUp();
            }
        }

        public void Dispense(UpgradeData reward, bool bomb)
        {
            if (Busy) return;
            Reward = reward;
            Bomb = bomb;
            Dispensing = true;
            StartCoroutine(DispenseRoutine());
        }

        IEnumerator DispenseRoutine()
        {
            var config = GameManager.I.Config;
            Vector3 pos = transform.position + Vector3.up;
            Sfx.Play(config.CapsuleCoinClip, pos);
            Rumble.Pulse(0.1f, 0.5f, 0.08f);
            LightBar.SlotSpin(1.6f);
            yield return new WaitForSeconds(0.35f);

            Sfx.Play(config.CapsuleCrankClip, pos);
            Material material = null;
            bool dropped = false;
            const float crank = 0.8f;
            for (float t = 0f; t < crank; t += Time.deltaTime)
            {
                float k = t / crank;
                if (Knob != null) Knob.localRotation = Quaternion.Euler(0f, 0f, -360f * k * k * (3f - 2f * k));
                if (!dropped && k >= 0.4f)
                {
                    dropped = true;
                    material = Drop(Bomb);
                    Sfx.Play(config.CapsuleRattleClip, pos);
                }
                yield return null;
            }
            if (Knob != null) Knob.localRotation = Quaternion.identity;
            if (!dropped) material = Drop(Bomb);

            if (ExitBall != null)
            {
                if (_exitRenderer != null && material != null) _exitRenderer.sharedMaterial = material;
                ExitBall.gameObject.SetActive(true);
                Sfx.Play(config.CapsuleDropClip, pos);
                const float roll = 0.45f;
                for (float t = 0f; t < roll; t += Time.deltaTime)
                {
                    float k = 1f - t / roll;
                    float ease = 1f - k * k * k;
                    ExitBall.localPosition = _exitRest - Vector3.forward * (ExitDepth * (1f - ease));
                    ExitBall.localRotation = Quaternion.Euler(-260f * (1f - ease), 0f, 0f);
                    yield return null;
                }
                ExitBall.localPosition = _exitRest;
                ExitBall.localRotation = Quaternion.identity;
            }
            Rumble.Pulse(0.8f, 0.25f, 0.22f);
            Dispensing = false;
            BallReady = true;
        }

        Material Drop(bool bomb)
        {
            int pick = -1;
            float lowest = float.MaxValue;
            for (int pass = 0; pass < 2 && pick < 0; pass++)
                for (int i = 0; i < _balls.Count; i++)
                {
                    var b = _balls[i];
                    if (b.Body == null || (pass == 0 && b.Bomb != bomb)) continue;
                    float y = b.Body.transform.localPosition.y;
                    if (y < lowest) { lowest = y; pick = i; }
                }
            if (pick < 0) return bomb ? BombMaterial : PrizeMaterials.Length > 0 ? PrizeMaterials[0] : null;
            var ball = _balls[pick];
            _balls.RemoveAt(pick);
            var material = ball.Body.GetComponent<MeshRenderer>().sharedMaterial;
            Destroy(ball.Body.gameObject);
            Wake();
            return material;
        }

        public void TakeBall()
        {
            if (ExitBall != null) ExitBall.gameObject.SetActive(false);
            BallReady = false;
            Reward = null;
            Bomb = false;
        }
    }
}
