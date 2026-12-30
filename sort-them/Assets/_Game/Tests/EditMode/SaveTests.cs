using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SortThem.Tests
{
    public class SaveTests
    {
        const string Dir = "Assets/_Game/Tests/EditMode/Saves";
        const string LayoutPath = "Assets/_Game/Data/LevelLayout.asset";
        const int Cars = 3005;

        class FakeStorage : ISaveStorage
        {
            public byte[] Main, Backup;
            public bool TryLoad(out byte[] data) { data = Main; return data != null; }
            public void Stage(byte[] data) => Main = data;
            public void Commit() { }
            public void Clear() => Main = Backup = null;
            public bool TryLoadBackup(out byte[] data) { data = Backup; return data != null; }
            public void StageBackup(byte[] data) => Backup = data;
        }

        static IEnumerable<string> All() => Directory.GetFiles(Dir, "*.bytes").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n);
        static bool Web(string name) => name.StartsWith("web");
        static byte[] Bytes(string name) => File.ReadAllBytes(Dir + "/" + name + ".bytes");

        static SaveData Open(string name)
        {
            Assert.AreEqual(SaveStatus.Ok, SaveData.Read(Bytes(name), Cars, out var save, Web(name)), name);
            return save;
        }

        static byte[] Current(int balance)
        {
            var save = Open("web_build25");
            save.Balance = balance;
            return save.Write();
        }

        static List<Vector3> Pile(SaveData save, bool map) => save.Cars.Where(c => c.State == CarState.Loose)
            .Select(c => map ? HallMove.Map(SaveData.Position(c)) : SaveData.Position(c)).ToList();

        [Test]
        public void Archive_IsNotEmpty() => Assert.GreaterOrEqual(All().Count(), 8);

        [TestCaseSource(nameof(All))]
        public void OldSave_IsReadable(string name)
        {
            var save = Open(name);
            Assert.AreEqual(Cars, save.Cars.Length);
            Assert.LessOrEqual(save.Cars.Count(c => c.State == CarState.Held), 20);
        }

        [TestCaseSource(nameof(All))]
        public void Rewrite_KeepsEveryByte(string name)
        {
            var source = Bytes(name);
            var written = Open(name).Write(Web(name));
            Assert.GreaterOrEqual(written.Length, source.Length);
            CollectionAssert.AreEqual(source, written.Take(source.Length).ToArray());
            Assert.IsTrue(written.Skip(source.Length).All(b => b == 0));
        }

        [TestCaseSource(nameof(All))]
        public void OldSave_LandsInsideTheHall(string name)
        {
            if (name == "web_build25_twice") return;
            var save = Open(name);
            var outside = Pile(save, HallMove.NeedsMap(save)).Count(p => !HallMove.Inside(p));
            Assert.Less(outside, 5, name);
        }

        [TestCase("plain_2026-11-18", true)]
        [TestCase("web_2026-12-25", true)]
        [TestCase("web_build25", false)]
        [TestCase("web_build25_then_21", false)]
        public void PileIsMovedOnlyOnce(string name, bool expected) => Assert.AreEqual(expected, HallMove.NeedsMap(Open(name)));

        [Test]
        public void CarsBehindTheWalls_AreDetected()
        {
            Assert.Greater(Pile(Open("web_build25_twice"), false).Count(p => !HallMove.Inside(p)), 100);
        }

        [Test]
        public void BakedPile_IsInsideTheHall()
        {
            var layout = AssetDatabase.LoadAssetAtPath<LevelLayoutData>(LayoutPath);
            Assert.AreEqual(0, layout.Instances.Count(e => !HallMove.Inside(e.Position)));
        }

        [Test]
        public void NewerVersion_IsRefused()
        {
            var data = Current(1);
            data[4] = SaveData.Version + 1;
            Assert.AreEqual(SaveStatus.Newer, SaveData.Read(data, Cars, out _));
        }

        [Test]
        public void NewerLayout_IsRefused_AndNothingIsTouched()
        {
            var data = Current(1);
            data[data.Length - 1] = SaveData.LayoutRev + 1;
            var backup = Current(2);
            var storage = new FakeStorage { Main = data, Backup = backup };
            Assert.AreEqual(SaveStatus.Newer, SaveData.Choose(storage, Cars, out _));
            Assert.AreSame(data, storage.Main);
            Assert.AreSame(backup, storage.Backup);
        }

        [Test]
        public void OldLayout_IsCopiedBeforeTheMove()
        {
            var save = Open("web_build25");
            save.Layout = 0;
            var data = save.Write();
            var storage = new FakeStorage { Main = data };
            Assert.AreEqual(SaveStatus.Ok, SaveData.Choose(storage, Cars, out _));
            CollectionAssert.AreEqual(data, storage.Backup);
        }

        [Test]
        public void CurrentLayout_KeepsTheOldCopy()
        {
            var backup = Current(2);
            var storage = new FakeStorage { Main = Current(1), Backup = backup };
            Assert.AreEqual(SaveStatus.Ok, SaveData.Choose(storage, Cars, out var save));
            Assert.AreEqual(1f, save.Balance);
            Assert.AreSame(backup, storage.Backup);
        }

        [Test]
        public void BrokenSave_IsReplacedByTheCopy()
        {
            var broken = Current(1).Take(5000).ToArray();
            var storage = new FakeStorage { Main = broken, Backup = Current(2) };
            Assert.AreEqual(SaveStatus.Ok, SaveData.Choose(storage, Cars, out var save));
            Assert.AreEqual(2f, save.Balance);
        }

        [Test]
        public void BrokenSave_WithoutCopy_IsKeptAside()
        {
            var broken = Current(1).Take(5000).ToArray();
            var storage = new FakeStorage { Main = broken };
            Assert.AreEqual(SaveStatus.Broken, SaveData.Choose(storage, Cars, out _));
            Assert.AreSame(broken, storage.Backup);
        }

        [Test]
        public void NoSave_IsANewGame()
        {
            var storage = new FakeStorage();
            Assert.AreEqual(SaveStatus.Broken, SaveData.Choose(storage, Cars, out _));
            Assert.IsNull(storage.Backup);
        }

        [Test]
        public void Garbage_IsBroken()
        {
            Assert.AreEqual(SaveStatus.Broken, SaveData.Read(Array.Empty<byte>(), Cars, out _));
            Assert.AreEqual(SaveStatus.Broken, SaveData.Read(new byte[64], Cars, out _));
        }
    }
}
