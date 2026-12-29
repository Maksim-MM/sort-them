using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SortThem
{
    public class SaveService
    {
        const int Magic = 0x53545331;
        const int Version = 2;
        const byte LayoutRev = 3;
        const int RefundDoneFlag = 4;
        const float PosScale = 200f;

        readonly GameManager _gm;
        readonly ISaveStorage _storage;
        float _timer;
        float _lastCommit = float.NegativeInfinity;
        bool _pending;
        byte[] _staged;
        string _requested;

        public event Action<string> Saved;
        public DateTime LastSaveTime { get; private set; }

        public SaveService(GameManager gm, ISaveStorage storage)
        {
            _gm = gm;
            _storage = storage;
        }

        float MinCommitInterval
        {
            get
            {
#if UNITY_SWITCH
                return _gm.Config.SaveMinIntervalSwitch;
#elif UNITY_PS4 || UNITY_PS5 || UNITY_GAMECORE || UNITY_XBOXONE
                return _gm.Config.SaveMinIntervalConsole;
#elif UNITY_WEBGL
                return _gm.Config.SaveMinIntervalWeb;
#else
                return 0f;
#endif
            }
        }

        public void Tick(float dt)
        {
            _timer += dt;
            if (_timer >= _gm.Config.AutosaveInterval)
            {
                _timer = 0f;
                SaveNow("autosave");
            }
            if (_requested != null && !_gm.Shuffling)
            {
                string reason = _requested;
                _requested = null;
                Write(reason, false);
            }
            if (_pending && Time.unscaledTime - _lastCommit >= MinCommitInterval) Commit();
        }

        public void MarkDirty() => _pending = true;

        public void SaveNow(string reason) => SaveNow(reason, false);

        public void SaveNow(string reason, bool force)
        {
            if (!_gm.Ready) return;
            if (!force)
            {
                _requested = reason;
                return;
            }
            _requested = null;
            Write(reason, true);
        }

        void Write(string reason, bool force)
        {
            if (!_gm.Ready || _gm.Shuffling) return;
            try
            {
                var data = Serialize();
                if (!SameBytes(data, _staged))
                {
                    _storage.Stage(data);
                    _staged = data;
                    _pending = true;
                }
                if (_pending && (force || Time.unscaledTime - _lastCommit >= MinCommitInterval)) Commit();
                _timer = 0f;
                LastSaveTime = DateTime.Now;
                Saved?.Invoke(reason);
            }
            catch (Exception e)
            {
                Debug.LogError("SortThem: save failed: " + e);
            }
        }

        void Commit()
        {
            try
            {
                _storage.Commit();
                _lastCommit = Time.unscaledTime;
                _pending = false;
            }
            catch (Exception e)
            {
                Debug.LogError("SortThem: save commit failed: " + e);
            }
        }

        static bool SameBytes(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        public void ClearSave()
        {
            _storage.Clear();
            _staged = null;
            _requested = null;
            _pending = false;
        }

        public bool Load()
        {
            if (!_storage.TryLoad(out var data)) return false;
            try
            {
                return Deserialize(data);
            }
            catch (Exception e)
            {
                Debug.LogError("SortThem: load failed: " + e);
                return false;
            }
        }

        byte[] Serialize()
        {
            using var ms = new MemoryStream(_gm.Cars.Count * 12 + 256);
            using var w = new BinaryWriter(ms);
            w.Write(Magic);
            w.Write(Version);
            w.Write(_gm.Economy.Balance);
            w.Write(_gm.CollectiblesMask);
            w.Write(_gm.Crates);
            var specials = _gm.Catalog != null ? _gm.Catalog.Specials : null;
            w.Write((byte)(specials != null ? specials.Length : 0));
            if (specials != null) foreach (var sp in specials) w.Write((byte)Mathf.Clamp(_gm.SpecialLevel(sp != null ? sp.Car : null), 0, 255));

            var upgrades = _gm.Upgrades.All;
            w.Write((byte)upgrades.Count);
            foreach (var u in upgrades)
            {
                w.Write((byte)u.Kind);
                w.Write((byte)_gm.Upgrades.Level(u));
            }

            var inv = _gm.Inventory;
            w.Write((byte)(inv != null ? inv.Items.Count : 0));
            if (inv != null) foreach (var car in inv.Items) w.Write((ushort)car.InstanceId);
            w.Write((byte)(inv != null ? inv.ActiveIndex : 0));

            w.Write(_gm.Cars.Count);
            foreach (var car in _gm.Cars)
            {
                w.Write((byte)car.State);
                switch (car.State)
                {
                    case CarState.Placed:
                        w.Write((ushort)(car.Shelf != null ? car.Shelf.ShelfId : 0));
                        w.Write((byte)car.SlotIndex);
                        break;
                    case CarState.Loose:
                        var p = car.transform.position;
                        var q = car.transform.rotation;
                        w.Write(Q16(p.x));
                        w.Write(Q16(p.y));
                        w.Write(Q16(p.z));
                        w.Write(Q8(q.x));
                        w.Write(Q8(q.y));
                        w.Write(Q8(q.z));
                        w.Write(Q8(q.w));
                        break;
                }
            }
            w.Write((byte)((_gm.RegisterPaid ? 1 : 0) | (_gm.TutorialDone ? 2 : 0) | (_gm.RefundSpins > 0 ? 0 : RefundDoneFlag)));
            w.Write((byte)Mathf.Min(255, _gm.PendingBombs));
            w.Write(_gm.BlueprintsMask);
#if UNITY_WEBGL
            w.Write((ushort)_gm.GiftClaimed.Count);
            foreach (int id in _gm.GiftClaimed) w.Write((ushort)id);
#endif
            w.Write((byte)Mathf.Min(255, _gm.BombsDrawn));
            w.Write(LayoutRev);
            w.Flush();
            return ms.ToArray();
        }

        bool Deserialize(byte[] data)
        {
            using var ms = new MemoryStream(data);
            using var r = new BinaryReader(ms);
            if (r.ReadInt32() != Magic) return false;
            int version = r.ReadInt32();
            if (version != Version) return false;
            float balance = r.ReadSingle();
            long collectiblesMask = r.ReadInt64();
            int crates = r.ReadInt32();
            int specialCount = r.ReadByte();
            var specials = _gm.Catalog != null ? _gm.Catalog.Specials : null;
            for (int i = 0; i < specialCount; i++)
            {
                int level = r.ReadByte();
                if (specials != null && i < specials.Length && specials[i] != null) _gm.SetSpecialLevel(specials[i].Car, level);
            }

            int upgradeCount = r.ReadByte();
            for (int i = 0; i < upgradeCount; i++)
            {
                var kind = (UpgradeKind)r.ReadByte();
                int level = r.ReadByte();
                _gm.Upgrades.SetLevel(kind, level);
            }

            int invCount = r.ReadByte();
            var invIds = new int[invCount];
            for (int i = 0; i < invCount; i++) invIds[i] = r.ReadUInt16();
            int activeIndex = r.ReadByte();

            int carCount = r.ReadInt32();
            if (carCount != _gm.Cars.Count)
            {
                Debug.LogWarning("SortThem: save car count mismatch, ignoring save");
                return false;
            }

            var shelves = _gm.Shelves;
            var loose = new List<(CarInstance car, Vector3 p, Quaternion q)>();
            for (int i = 0; i < carCount; i++)
            {
                var car = _gm.Cars[i];
                var state = (CarState)r.ReadByte();
                switch (state)
                {
                    case CarState.Placed:
                    {
                        int shelfId = r.ReadUInt16();
                        int slot = r.ReadByte();
                        if (shelfId >= 0 && shelfId < shelves.Count)
                        {
                            var shelf = shelves[shelfId];
                            if (!shelf.TryPlace(car, slot, false))
                            {
                                int free = shelf.Accepts(car.Data) ? shelf.FirstFreeSlot() : -1;
                                if (free < 0 || !shelf.TryPlace(car, free, false)) Unstick(car);
                            }
                        }
                        else Unstick(car);
                        break;
                    }
                    case CarState.Loose:
                    {
                        var p = new Vector3(D16(r.ReadInt16()), D16(r.ReadInt16()), D16(r.ReadInt16()));
                        var q = new Quaternion(D8(r.ReadSByte()), D8(r.ReadSByte()), D8(r.ReadSByte()), D8(r.ReadSByte()));
                        if (q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f) q = Quaternion.identity;
                        q.Normalize();
                        loose.Add((car, p, q));
                        break;
                    }
                    case CarState.Held:
                        car.SetHeld();
                        break;
                }
            }

            int flags = r.BaseStream.Position < r.BaseStream.Length ? r.ReadByte() : 0;
            int bombs = r.BaseStream.Position < r.BaseStream.Length ? r.ReadByte() : 0;
            _gm.ApplyBlueprintsMask(r.BaseStream.Position + 4 <= r.BaseStream.Length ? r.ReadInt32() : 0);
#if UNITY_WEBGL
            _gm.GiftClaimed.Clear();
            int gifts = r.BaseStream.Position + 2 <= r.BaseStream.Length ? r.ReadUInt16() : 0;
            for (int i = 0; i < gifts && r.BaseStream.Position + 2 <= r.BaseStream.Length; i++) _gm.GiftClaimed.Add(r.ReadUInt16());
#endif
            _gm.BombsDrawn = r.BaseStream.Position < r.BaseStream.Length ? r.ReadByte() : 0;
            int layoutRev = r.BaseStream.Position < r.BaseStream.Length ? r.ReadByte() : 0;
            foreach (var (car, p, q) in loose)
                car.SetLoose(layoutRev < 2 ? HallMove.Map(p) : p, layoutRev < 1 && (q * Vector3.up).y < 0f ? q * Quaternion.Euler(0f, 0f, 180f) : q, true);

            _gm.MovePending = layoutRev < LayoutRev;

            var inv = _gm.Inventory;
            if (inv != null)
            {
                inv.Items.Clear();
                foreach (var id in invIds)
                {
                    if (id < 0 || id >= _gm.Cars.Count) continue;
                    var car = _gm.Cars[id];
                    if (inv.Items.Count < inv.Capacity)
                    {
                        car.SetHeld();
                        inv.Items.Add(car);
                    }
                    else Unstick(car);
                }
                inv.ActiveIndex = Mathf.Clamp(activeIndex, 0, Mathf.Max(0, inv.Items.Count - 1));
                inv.NotifyChanged();
            }
            foreach (var car in _gm.Cars)
                if (car.State == CarState.Held && (inv == null || !inv.Items.Contains(car))) Unstick(car);

            _gm.Economy.SetBalance(balance);
            _gm.ApplyCollectiblesMask(collectiblesMask);
            _gm.SetCrates(crates);
            _gm.RegisterPaid = (flags & 1) != 0;
            _gm.TutorialDone = (flags & 2) != 0;
            _gm.RefundSpins = (flags & RefundDoneFlag) != 0 ? 0 : PriceRefund.Spins(_gm.Upgrades.SlotPrizesWon, _gm.BombsDrawn);
            _gm.SpawnBombs(bombs);
            _gm.UnstuckCars();
            return true;
        }

        void Unstick(CarInstance car)
        {
            var c = _gm.Config.UnstuckCenter;
            car.SetLoose(c + UnityEngine.Random.insideUnitSphere, UnityEngine.Random.rotation, false);
        }

        static short Q16(float v) => (short)Mathf.Clamp(Mathf.RoundToInt(v * PosScale), short.MinValue, short.MaxValue);
        static float D16(short v) => v / PosScale;
        static sbyte Q8(float v) => (sbyte)Mathf.Clamp(Mathf.RoundToInt(v * 127f), -127, 127);
        static float D8(sbyte v) => v / 127f;
    }
}
