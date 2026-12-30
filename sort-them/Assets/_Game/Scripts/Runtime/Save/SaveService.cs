using System;
using UnityEngine;

namespace SortThem
{
    public class SaveService
    {
        const int RefundDoneFlag = 4;

        readonly GameManager _gm;
        readonly ISaveStorage _storage;
        float _timer;
        float _lastCommit = float.NegativeInfinity;
        bool _pending;
        byte[] _staged;
        string _requested;

        public event Action<string> Saved;
        public DateTime LastSaveTime { get; private set; }
        public bool NewerSave { get; private set; }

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
            if (!_gm.Ready || _gm.Shuffling || NewerSave) return;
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
            if (NewerSave) return;
            _storage.Clear();
            _staged = null;
            _requested = null;
            _pending = false;
        }

        public bool Load()
        {
            try
            {
                var status = SaveData.Choose(_storage, _gm.Cars.Count, out var save);
                NewerSave = status == SaveStatus.Newer;
                if (NewerSave) Debug.LogWarning("SortThem: save was written by a newer build, saving is off");
                if (status != SaveStatus.Ok) return false;
                Apply(save);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("SortThem: load failed: " + e);
                if (_storage.TryLoad(out var data)) _storage.StageBackup(data);
                return false;
            }
        }

        byte[] Serialize()
        {
            var save = new SaveData
            {
                Balance = _gm.Economy.Balance,
                CollectiblesMask = _gm.CollectiblesMask,
                Crates = _gm.Crates,
                Flags = (byte)((_gm.RegisterPaid ? 1 : 0) | (_gm.TutorialDone ? 2 : 0) | (_gm.RefundSpins > 0 ? 0 : RefundDoneFlag)),
                Bombs = (byte)Mathf.Min(255, _gm.PendingBombs),
                BlueprintsMask = _gm.BlueprintsMask,
                BombsDrawn = (byte)Mathf.Min(255, _gm.BombsDrawn),
            };
            var specials = _gm.Catalog != null ? _gm.Catalog.Specials : null;
            if (specials != null)
            {
                save.SpecialLevels = new byte[specials.Length];
                for (int i = 0; i < specials.Length; i++) save.SpecialLevels[i] = (byte)Mathf.Clamp(_gm.SpecialLevel(specials[i] != null ? specials[i].Car : null), 0, 255);
            }

            var upgrades = _gm.Upgrades.All;
            save.Upgrades = new (byte, byte)[upgrades.Count];
            for (int i = 0; i < upgrades.Count; i++) save.Upgrades[i] = ((byte)upgrades[i].Kind, (byte)_gm.Upgrades.Level(upgrades[i]));

            var inv = _gm.Inventory;
            if (inv != null)
            {
                save.Inventory = new ushort[inv.Items.Count];
                for (int i = 0; i < inv.Items.Count; i++) save.Inventory[i] = (ushort)inv.Items[i].InstanceId;
                save.ActiveIndex = (byte)inv.ActiveIndex;
            }

            save.Cars = new CarRecord[_gm.Cars.Count];
            for (int i = 0; i < save.Cars.Length; i++)
            {
                var car = _gm.Cars[i];
                save.Cars[i] = car.State == CarState.Loose
                    ? SaveData.Loose(car.transform.position, car.transform.rotation)
                    : new CarRecord { State = car.State, Shelf = (ushort)(car.Shelf != null ? car.Shelf.ShelfId : 0), Slot = (byte)car.SlotIndex };
            }

            save.Gifts = new ushort[_gm.GiftClaimed.Count];
            int g = 0;
            foreach (int id in _gm.GiftClaimed) save.Gifts[g++] = (ushort)id;
            return save.Write();
        }

        void Apply(SaveData save)
        {
            var specials = _gm.Catalog != null ? _gm.Catalog.Specials : null;
            for (int i = 0; i < save.SpecialLevels.Length; i++)
                if (specials != null && i < specials.Length && specials[i] != null) _gm.SetSpecialLevel(specials[i].Car, save.SpecialLevels[i]);
            foreach (var (kind, level) in save.Upgrades) _gm.Upgrades.SetLevel((UpgradeKind)kind, level);

            var shelves = _gm.Shelves;
            for (int i = 0; i < save.Cars.Length; i++)
            {
                var car = _gm.Cars[i];
                var record = save.Cars[i];
                if (record.State == CarState.Held) car.SetHeld();
                if (record.State != CarState.Placed) continue;
                if (record.Shelf < shelves.Count)
                {
                    var shelf = shelves[record.Shelf];
                    if (shelf.TryPlace(car, record.Slot, false)) continue;
                    int free = shelf.Accepts(car.Data) ? shelf.FirstFreeSlot() : -1;
                    if (free < 0 || !shelf.TryPlace(car, free, false)) Unstick(car);
                }
                else Unstick(car);
            }

            _gm.ApplyBlueprintsMask(save.BlueprintsMask);
            _gm.GiftClaimed.Clear();
            foreach (ushort id in save.Gifts) _gm.GiftClaimed.Add(id);
            _gm.BombsDrawn = save.BombsDrawn;

            bool map = HallMove.NeedsMap(save);
            for (int i = 0; i < save.Cars.Length; i++)
            {
                if (save.Cars[i].State != CarState.Loose) continue;
                var p = SaveData.Position(save.Cars[i]);
                var q = SaveData.Rotation(save.Cars[i]);
                if (save.Layout < 1 && (q * Vector3.up).y < 0f) q *= Quaternion.Euler(0f, 0f, 180f);
                _gm.Cars[i].SetLoose(map ? HallMove.Map(p) : p, q, true);
            }
            _gm.MovePending = save.Layout < SaveData.LayoutRev;

            var inv = _gm.Inventory;
            if (inv != null)
            {
                inv.Items.Clear();
                foreach (ushort id in save.Inventory)
                {
                    if (id >= _gm.Cars.Count) continue;
                    var car = _gm.Cars[id];
                    if (inv.Items.Count < inv.Capacity)
                    {
                        car.SetHeld();
                        inv.Items.Add(car);
                    }
                    else Unstick(car);
                }
                inv.ActiveIndex = Mathf.Clamp(save.ActiveIndex, 0, Mathf.Max(0, inv.Items.Count - 1));
                inv.NotifyChanged();
            }
            foreach (var car in _gm.Cars)
                if (car.State == CarState.Held && (inv == null || !inv.Items.Contains(car))) Unstick(car);

            _gm.Economy.SetBalance(save.Balance);
            _gm.ApplyCollectiblesMask(save.CollectiblesMask);
            _gm.SetCrates(save.Crates);
            _gm.RegisterPaid = (save.Flags & 1) != 0;
            _gm.TutorialDone = (save.Flags & 2) != 0;
            _gm.RefundSpins = (save.Flags & RefundDoneFlag) != 0 ? 0 : PriceRefund.Spins(_gm.Upgrades.SlotPrizesWon, _gm.BombsDrawn);
            _gm.SpawnBombs(save.Bombs);
            _gm.UnstuckCars();
        }

        void Unstick(CarInstance car)
        {
            var c = _gm.Config.UnstuckCenter;
            car.SetLoose(c + UnityEngine.Random.insideUnitSphere, UnityEngine.Random.rotation, false);
        }
    }
}
