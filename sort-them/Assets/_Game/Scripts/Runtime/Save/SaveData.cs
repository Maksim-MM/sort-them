using System;
using System.IO;
using UnityEngine;

namespace SortThem
{
    public enum SaveStatus { Ok, Newer, Broken }

    public struct CarRecord
    {
        public CarState State;
        public ushort Shelf;
        public byte Slot;
        public short X, Y, Z;
        public sbyte Qx, Qy, Qz, Qw;
    }

    public class SaveData
    {
        public const int Magic = 0x53545331;
        public const int Version = 2;
        public const byte LayoutRev = 3;
        const float PosScale = 200f;

#if UNITY_WEBGL
        public const bool HasGifts = true;
#else
        public const bool HasGifts = false;
#endif

        public float Balance;
        public long CollectiblesMask;
        public int Crates;
        public byte[] SpecialLevels = Array.Empty<byte>();
        public (byte kind, byte level)[] Upgrades = Array.Empty<(byte, byte)>();
        public ushort[] Inventory = Array.Empty<ushort>();
        public byte ActiveIndex;
        public CarRecord[] Cars = Array.Empty<CarRecord>();
        public byte Flags;
        public byte Bombs;
        public int BlueprintsMask;
        public ushort[] Gifts = Array.Empty<ushort>();
        public byte BombsDrawn;
        public byte Layout = LayoutRev;

        public byte[] Write(bool gifts = HasGifts)
        {
            using var ms = new MemoryStream(Cars.Length * 12 + 256);
            using var w = new BinaryWriter(ms);
            w.Write(Magic);
            w.Write(Version);
            w.Write(Balance);
            w.Write(CollectiblesMask);
            w.Write(Crates);
            w.Write((byte)SpecialLevels.Length);
            w.Write(SpecialLevels);
            w.Write((byte)Upgrades.Length);
            foreach (var (kind, level) in Upgrades)
            {
                w.Write(kind);
                w.Write(level);
            }
            w.Write((byte)Inventory.Length);
            foreach (ushort id in Inventory) w.Write(id);
            w.Write(ActiveIndex);
            w.Write(Cars.Length);
            foreach (var car in Cars)
            {
                w.Write((byte)car.State);
                switch (car.State)
                {
                    case CarState.Placed:
                        w.Write(car.Shelf);
                        w.Write(car.Slot);
                        break;
                    case CarState.Loose:
                        w.Write(car.X);
                        w.Write(car.Y);
                        w.Write(car.Z);
                        w.Write(car.Qx);
                        w.Write(car.Qy);
                        w.Write(car.Qz);
                        w.Write(car.Qw);
                        break;
                }
            }
            w.Write(Flags);
            w.Write(Bombs);
            w.Write(BlueprintsMask);
            if (gifts)
            {
                w.Write((ushort)Gifts.Length);
                foreach (ushort id in Gifts) w.Write(id);
            }
            w.Write(BombsDrawn);
            w.Write(Layout);
            w.Flush();
            return ms.ToArray();
        }

        public static SaveStatus Read(byte[] data, int carCount, out SaveData save, bool gifts = HasGifts)
        {
            save = null;
            if (data == null) return SaveStatus.Broken;
            try
            {
                using var ms = new MemoryStream(data);
                using var r = new BinaryReader(ms);
                if (r.ReadInt32() != Magic) return SaveStatus.Broken;
                int version = r.ReadInt32();
                if (version > Version) return SaveStatus.Newer;
                if (version < Version) return SaveStatus.Broken;
                var s = new SaveData
                {
                    Balance = r.ReadSingle(),
                    CollectiblesMask = r.ReadInt64(),
                    Crates = r.ReadInt32(),
                };
                s.SpecialLevels = new byte[r.ReadByte()];
                for (int i = 0; i < s.SpecialLevels.Length; i++) s.SpecialLevels[i] = r.ReadByte();
                s.Upgrades = new (byte, byte)[r.ReadByte()];
                for (int i = 0; i < s.Upgrades.Length; i++) s.Upgrades[i] = (r.ReadByte(), r.ReadByte());
                s.Inventory = new ushort[r.ReadByte()];
                for (int i = 0; i < s.Inventory.Length; i++) s.Inventory[i] = r.ReadUInt16();
                s.ActiveIndex = r.ReadByte();
                if (r.ReadInt32() != carCount) return SaveStatus.Broken;
                s.Cars = new CarRecord[carCount];
                for (int i = 0; i < carCount; i++)
                {
                    var car = new CarRecord { State = (CarState)r.ReadByte() };
                    switch (car.State)
                    {
                        case CarState.Placed:
                            car.Shelf = r.ReadUInt16();
                            car.Slot = r.ReadByte();
                            break;
                        case CarState.Loose:
                            car.X = r.ReadInt16();
                            car.Y = r.ReadInt16();
                            car.Z = r.ReadInt16();
                            car.Qx = r.ReadSByte();
                            car.Qy = r.ReadSByte();
                            car.Qz = r.ReadSByte();
                            car.Qw = r.ReadSByte();
                            break;
                        case CarState.Held:
                            break;
                        default:
                            return SaveStatus.Broken;
                    }
                    s.Cars[i] = car;
                }
                long Left() => ms.Length - ms.Position;
                s.Flags = Left() > 0 ? r.ReadByte() : (byte)0;
                s.Bombs = Left() > 0 ? r.ReadByte() : (byte)0;
                s.BlueprintsMask = Left() >= 4 ? r.ReadInt32() : 0;
                if (gifts)
                {
                    int count = Left() >= 2 ? r.ReadUInt16() : 0;
                    s.Gifts = new ushort[Math.Min(count, (int)(Left() / 2))];
                    for (int i = 0; i < s.Gifts.Length; i++) s.Gifts[i] = r.ReadUInt16();
                }
                s.BombsDrawn = Left() > 0 ? r.ReadByte() : (byte)0;
                s.Layout = Left() > 0 ? r.ReadByte() : (byte)0;
                if (s.Layout > LayoutRev) return SaveStatus.Newer;
                save = s;
                return SaveStatus.Ok;
            }
            catch (Exception e)
            {
                Debug.LogWarning("SortThem: save is unreadable: " + e.Message);
                return SaveStatus.Broken;
            }
        }

        public static SaveStatus Choose(ISaveStorage storage, int carCount, out SaveData save)
        {
            bool found = storage.TryLoad(out var data);
            var status = Read(data, carCount, out save);
            if (status == SaveStatus.Newer) return status;
            if (status == SaveStatus.Ok)
            {
                if (save.Layout < LayoutRev) storage.StageBackup(data);
                return status;
            }
            if (storage.TryLoadBackup(out var backup))
            {
                var old = Read(backup, carCount, out save);
                if (old != SaveStatus.Broken) return old;
            }
            if (found) storage.StageBackup(data);
            return SaveStatus.Broken;
        }

        public static CarRecord Loose(Vector3 p, Quaternion q) => new CarRecord
        {
            State = CarState.Loose,
            X = Q16(p.x), Y = Q16(p.y), Z = Q16(p.z),
            Qx = Q8(q.x), Qy = Q8(q.y), Qz = Q8(q.z), Qw = Q8(q.w),
        };

        public static Vector3 Position(in CarRecord car) => new Vector3(car.X / PosScale, car.Y / PosScale, car.Z / PosScale);

        public static Quaternion Rotation(in CarRecord car)
        {
            var q = new Quaternion(car.Qx / 127f, car.Qy / 127f, car.Qz / 127f, car.Qw / 127f);
            if (q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f) return Quaternion.identity;
            q.Normalize();
            return q;
        }

        static short Q16(float v) => (short)Mathf.Clamp(Mathf.RoundToInt(v * PosScale), short.MinValue, short.MaxValue);
        static sbyte Q8(float v) => (sbyte)Mathf.Clamp(Mathf.RoundToInt(v * 127f), -127, 127);
    }
}
