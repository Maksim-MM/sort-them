using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SortThem
{
    public class PlayerAbilities : MonoBehaviour
    {
        public Inventory Inventory;
        public float StackDepth = 0.12f;
        public Material LevitateOutlineMaterial;

        GameAction[] _actions;
        public static bool InstantCooldown;
        readonly float[] _cooldown = new float[3];
        float _findUntil, _rackUntil, _collectUntil, _collectNextPull;
        bool _rackActive;
        CarItemData _collectModel;
        CarItemData _findModel;
        int _collectBudget;
        Camera _cam;
        HeldItemView _heldView;
        readonly List<CarInstance> _pulls = new List<CarInstance>();
        readonly List<Vector3> _pullFrom = new List<Vector3>();
        readonly List<float> _pullStart = new List<float>();
        readonly List<Quaternion> _pullRot = new List<Quaternion>();
        readonly List<float> _pullTime = new List<float>();
        readonly List<float> _pullSwing = new List<float>();
        readonly List<CarInstance> _levitating = new List<CarInstance>();
        readonly List<float> _levitateY = new List<float>();
        readonly List<float> _levitateBase = new List<float>();
        PlayerInteraction _interaction;
        readonly List<MeshGhost> _outlines = new List<MeshGhost>();

        static readonly UpgradeKind[] Kinds = { UpgradeKind.DuplicateHighlight, UpgradeKind.AutoCollect, UpgradeKind.ShelfHighlight };

        public float CooldownRemaining(int index) => index >= 0 && index < 3 ? Mathf.Max(0f, _cooldown[index]) : 0f;
        public bool IsUnlocked(int index) => GameManager.I != null && GameManager.I.Upgrades.Has(Kinds[index]);
        public float CooldownTotal(int index)
        {
            var gm = GameManager.I;
            var c = gm.Config;
            float baseValue = index == 0 ? c.FindCooldown : index == 1 ? c.AutoCollectCooldown : c.RackHighlightCooldown;
            return baseValue * gm.Upgrades.Value(UpgradeKind.AbilityCooldown, 1f);
        }
        public bool IsBoosted(int index)
        {
            var up = GameManager.I != null ? GameManager.I.Upgrades : null;
            if (up == null) return false;
            return up.Has(UpgradeKind.AbilityCooldown) || (index == 1 ? up.Has(UpgradeKind.AutoCollectRadius) : up.Has(UpgradeKind.AbilityDuration));
        }
        public float ActiveTotal(int index)
        {
            var c = GameManager.I.Config;
            float baseValue = index == 0 ? c.FindDuration : index == 1 ? c.AutoCollectDuration : c.RackHighlightDuration;
            return index == 1 ? baseValue : baseValue * GameManager.I.Upgrades.Value(UpgradeKind.AbilityDuration, 1f);
        }
        public float ActiveRemaining(int index)
        {
            float until = index == 0 ? _findUntil : index == 1 ? _collectUntil : _rackUntil;
            return Mathf.Max(0f, until - Time.time);
        }

        void Start()
        {
            _actions = GameInput.Player.Abilities;
            _cam = Camera.main;
            _heldView = FindFirstObjectByType<HeldItemView>();
            _interaction = GetComponent<PlayerInteraction>();
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || !gm.Ready || _actions == null) return;
            for (int i = 0; i < 3; i++)
            {
                if (InstantCooldown) _cooldown[i] = 0f;
                bool wasCooling = _cooldown[i] > 0f;
                _cooldown[i] -= Time.deltaTime;
                if (wasCooling && _cooldown[i] <= 0f && IsUnlocked(i))
                {
                    Sfx.PlayUi(gm.Config.AbilityReadyClip);
                    Rumble.AbilityReady();
                }
            }

            if (!gm.UiBlocking && !Tutorial.Running)
            {
                if (_actions[0].Pressed() || TouchInput.Consume(TouchButton.Ability1)) TryFindMatches(gm);
                if (_actions[1].Pressed() || TouchInput.Consume(TouchButton.Ability2)) TryAutoCollect(gm);
                if (_actions[2].Pressed() || TouchInput.Consume(TouchButton.Ability3)) TryRackHighlight(gm);
            }

            UpdateLevitation(gm);
            UpdateAutoCollect(gm);
            UpdateRackHighlight(gm);
        }

        static void NotReady()
        {
            Messages.Show(Loc.Get("msg.ability_not_ready", "Способность ещё не готова"));
            if (GameManager.I != null) Sfx.PlayUi(GameManager.I.Config.AbilityNotReadyClip);
        }
        static void NeedItem() => Messages.Show(Loc.Get("msg.need_item_in_hands", "Возьми что-нибудь в руки"));

        void TryFindMatches(GameManager gm)
        {
            if (!gm.Upgrades.Has(UpgradeKind.DuplicateHighlight)) return;
            if (gm.BombInHands || _cooldown[0] > 0f) { NotReady(); return; }
            var held = Inventory.Active;
            if (held == null) { NeedItem(); return; }
            _findUntil = Time.time + ActiveTotal(0);
            Sfx.PlayUi(Sfx.Pick(gm.Config.AbilityClips, gm.Config.AbilityClip));
            _cooldown[0] = CooldownTotal(0);
            LightBar.Ability(ActiveTotal(0));
            _findModel = held.Data;
            StartLevitation(gm, held.Data);
        }

        void StartLevitation(GameManager gm, CarItemData model)
        {
            EndLevitation();
            foreach (var car in gm.Cars)
            {
                if (car.State != CarState.Loose || car.Levitating || car.Data != model) continue;
                car.Levitating = true;
                car.Body.isKinematic = true;
                float y = car.transform.position.y + gm.Config.LevitateHeight;
                if (Physics.Raycast(car.transform.position, Vector3.up, out var hit, gm.Config.LevitateHeight + car.HalfExtents.y, Layers.InteractMask & ~(1 << Layers.LooseItems), QueryTriggerInteraction.Ignore))
                    y = Mathf.Max(car.transform.position.y, hit.point.y - car.HalfExtents.y - 0.05f);
                _levitating.Add(car);
                _levitateY.Add(y);
                _levitateBase.Add(car.transform.position.y);
            }
        }

        void UpdateLevitation(GameManager gm)
        {
            bool active = Time.time < _findUntil;
            if (!active)
            {
                if (_levitating.Count > 0 || _findModel != null) { EndLevitation(); _findModel = null; }
                return;
            }
            var model = Inventory.Active != null ? Inventory.Active.Data : null;
            if (model != _findModel)
            {
                _findModel = model;
                if (model != null) StartLevitation(gm, model); else EndLevitation();
            }
            if (_levitating.Count == 0) return;
            float step = gm.Config.LevitateSpeed * Time.deltaTime;
            int shown = 0;
            for (int i = _levitating.Count - 1; i >= 0; i--)
            {
                var car = _levitating[i];
                if (car == null || car.State != CarState.Loose)
                {
                    if (car != null) car.Levitating = false;
                    _levitating.RemoveAt(i);
                    _levitateY.RemoveAt(i);
                    _levitateBase.RemoveAt(i);
                    continue;
                }
                var t = car.transform;
                _levitateBase[i] = Mathf.MoveTowards(_levitateBase[i], _levitateY[i], step);
                var pos = t.position;
                float bob = Mathf.Sin(Time.time * gm.Config.LevitateBobSpeed + i * 1.3f) * gm.Config.LevitateBobAmplitude;
                pos.y = _levitateBase[i] + bob;
                t.position = pos;
                t.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
                if (_interaction != null && _interaction.HoverCar == car) continue;
                Outline(shown++).Show(car.Filter.sharedMesh, t.position, t.rotation, t.lossyScale);
            }
            for (int i = shown; i < _outlines.Count; i++) _outlines[i].Hide();
        }

        void EndLevitation()
        {
            foreach (var car in _levitating)
            {
                if (car == null) continue;
                car.Levitating = false;
                if (car.State == CarState.Loose) car.Unfreeze();
            }
            _levitating.Clear();
            _levitateY.Clear();
            _levitateBase.Clear();
            foreach (var o in _outlines) o.Hide();
        }

        MeshGhost Outline(int index)
        {
            while (_outlines.Count <= index)
            {
                var go = new GameObject("LevitateOutline");
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = LevitateOutlineMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var ghost = go.AddComponent<MeshGhost>();
                ghost.Filter = mf;
                ghost.Renderer = mr;
                go.SetActive(false);
                _outlines.Add(ghost);
            }
            return _outlines[index];
        }

        void TryAutoCollect(GameManager gm)
        {
            if (!gm.Upgrades.Has(UpgradeKind.AutoCollect)) return;
            if (gm.BombInHands || _cooldown[1] > 0f) { NotReady(); return; }
            var held = Inventory.Active;
            if (held == null) { NeedItem(); return; }
            if (Inventory.IsFull) return;
            _collectModel = held.Data;
            _collectBudget = Inventory.Capacity - Inventory.Items.Count;
            _collectUntil = Time.time + gm.Config.AutoCollectDuration;
            Sfx.PlayUi(Sfx.Pick(gm.Config.AbilityClips, gm.Config.AbilityClip));
            _collectNextPull = Time.time;
            _cooldown[1] = CooldownTotal(1);
            LightBar.Ability(gm.Config.AutoCollectDuration);
        }

        void StackTarget(out Vector3 position, out Quaternion rotation)
        {
            var c = _cam != null ? _cam.transform : transform;
            if (_heldView != null && _heldView.TryGetModelWorldPose(out var heldPos, out var heldRot))
            {
                var dir = heldPos - c.position;
                position = heldPos + (dir.sqrMagnitude > 0.0001f ? dir.normalized : c.forward) * StackDepth;
                rotation = heldRot;
                return;
            }
            position = c.position + c.forward * 0.5f + c.right * 0.25f - c.up * 0.2f;
            rotation = c.rotation;
        }

        void Polar(Vector3 world, Vector3 origin, out float angle, out float radius, out float height)
        {
            var d = world - origin;
            height = d.y;
            d.y = 0f;
            radius = d.magnitude;
            angle = radius > 1e-4f ? Mathf.Atan2(Vector3.Dot(d, transform.right), Vector3.Dot(d, transform.forward)) * Mathf.Rad2Deg : 0f;
        }

        Vector3 FromPolar(float angle, float radius, float height, Vector3 origin)
        {
            float a = angle * Mathf.Deg2Rad;
            return origin + (transform.forward * Mathf.Cos(a) + transform.right * Mathf.Sin(a)) * radius + Vector3.up * height;
        }

        void UpdateAutoCollect(GameManager gm)
        {
            StackTarget(out var hand, out var handRot);
            var origin = _cam != null ? _cam.transform.position : transform.position;
            Polar(hand, origin, out float handAngle, out float handRadius, out float handHeight);
            for (int i = _pulls.Count - 1; i >= 0; i--)
            {
                var car = _pulls[i];
                if (car == null || car.State != CarState.Loose)
                {
                    FinishPull(i, false);
                    continue;
                }
                float t = (Time.time - _pullStart[i]) / _pullTime[i];
                if (t >= 1f)
                {
                    FinishPull(i, true);
                    continue;
                }
                Polar(_pullFrom[i], origin, out float angle0, out float radius0, out float height0);
                float delta = Mathf.DeltaAngle(angle0, handAngle);
                if (delta * _pullSwing[i] < 0f) delta += _pullSwing[i] * 360f;
                float ta = 1f - (1f - t) * (1f - t) * (1f - t);
                float height = Mathf.Lerp(height0, handHeight, t) + Mathf.Sin(t * Mathf.PI) * 0.4f;
                car.transform.position = FromPolar(angle0 + delta * ta, Mathf.Lerp(radius0, handRadius, t * t), height, origin);
                car.transform.rotation = Quaternion.Slerp(_pullRot[i], handRot, t);
            }

            if (gm.BombInHands && Time.time < _collectUntil)
            {
                _collectUntil += Time.deltaTime;
                return;
            }
            if (Time.time >= _collectUntil || Time.time < _collectNextPull) return;
            if (_collectBudget <= 0 || Inventory.Capacity - Inventory.Items.Count - _pulls.Count <= 0) { _collectUntil = 0f; return; }

            float radius = gm.Config.AutoCollectRadius * gm.Upgrades.Value(UpgradeKind.AutoCollectRadius, 1f);
            float r2 = radius * radius;
            Vector3 p = transform.position;
            CarInstance best = null; float bestD = float.MaxValue;
            foreach (var car in gm.Cars)
            {
                if (car.State != CarState.Loose || car.Levitating || car.Data != _collectModel) continue;
                float d = (car.transform.position - p).sqrMagnitude;
                if (d <= r2 && d < bestD) { bestD = d; best = car; }
            }
            if (best == null) { _collectNextPull = Time.time + 0.5f; return; }
            best.Levitating = true;
            best.Body.isKinematic = true;
            if (best.Col != null) best.Col.enabled = false;
            Polar(best.transform.position, origin, out float startAngle, out _, out _);
            float swing = Mathf.DeltaAngle(startAngle, handAngle);
            _pulls.Add(best);
            _pullFrom.Add(best.transform.position);
            _pullRot.Add(best.transform.rotation);
            _pullStart.Add(Time.time);
            _pullTime.Add(Mathf.Max(0.05f, gm.Config.AutoCollectFlightTime + gm.Config.AutoCollectTurnTime * Mathf.Abs(swing) / 180f));
            _pullSwing.Add(Mathf.Abs(swing) > 120f ? Mathf.Sign(swing) : 0f);
            _collectBudget--;
            _collectNextPull = Time.time + gm.Config.AutoCollectInterval;
        }

        void FinishPull(int i, bool collect)
        {
            var car = _pulls[i];
            if (car != null)
            {
                car.Levitating = false;
                if (car.Col != null) car.Col.enabled = true;
                if (collect && !Inventory.Add(car, false)) car.Unfreeze();
            }
            RemovePull(i);
        }

        void RemovePull(int i)
        {
            _pulls.RemoveAt(i);
            _pullFrom.RemoveAt(i);
            _pullRot.RemoveAt(i);
            _pullStart.RemoveAt(i);
            _pullTime.RemoveAt(i);
            _pullSwing.RemoveAt(i);
        }

        void TryRackHighlight(GameManager gm)
        {
            if (!gm.Upgrades.Has(UpgradeKind.ShelfHighlight)) return;
            if (gm.BombInHands || _cooldown[2] > 0f) { NotReady(); return; }
            if (Inventory.Active == null) { NeedItem(); return; }
            _rackUntil = Time.time + ActiveTotal(2);
            Sfx.PlayUi(Sfx.Pick(gm.Config.AbilityClips, gm.Config.AbilityClip));
            _cooldown[2] = CooldownTotal(2);
            LightBar.Ability(ActiveTotal(2));
        }

        void UpdateRackHighlight(GameManager gm)
        {
            bool active = Time.time < _rackUntil;
            if (!active && !_rackActive) return;
            var held = Inventory.Active;
            foreach (var rack in gm.Racks)
                rack.SetHighlight(active && held != null && rack.Category == held.Data.Category);
            _rackActive = active;
        }
    }
}
