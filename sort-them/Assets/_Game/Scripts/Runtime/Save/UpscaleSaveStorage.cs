using System;
using UnityEngine;
using UpscaleSDK.Core.Saves;

namespace SortThem
{
    public class UpscaleSaveStorage : ISaveStorage
    {
        const string Key = "sortthem.save";
        const string BackupKey = "sortthem.save.backup";
        readonly PlayerPrefsSaveStorage _legacy = new PlayerPrefsSaveStorage();

        public bool TryLoad(out byte[] data)
        {
            var prefs = SavesReady.Prefs;
            if (prefs == null) return _legacy.TryLoad(out data);
            if (!TryRead(prefs, Key, out string s, out data)) return false;
            if (!string.IsNullOrEmpty(s)) return true;
            if (!_legacy.TryLoad(out data)) return false;
            prefs.SetString(Key, Convert.ToBase64String(data));
            prefs.TrySave();
            Debug.Log("SortThem: save imported from PlayerPrefs into SDK storage");
            return true;
        }

        public bool TryLoadBackup(out byte[] data)
        {
            var prefs = SavesReady.Prefs;
            if (prefs == null) return _legacy.TryLoadBackup(out data);
            return TryRead(prefs, BackupKey, out string s, out data) && !string.IsNullOrEmpty(s);
        }

        static bool TryRead(UPSPlayerPrefs prefs, string key, out string s, out byte[] data)
        {
            s = null;
            data = null;
            try
            {
                s = prefs.GetString(key, null);
                if (!string.IsNullOrEmpty(s)) data = Convert.FromBase64String(s);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("SortThem: stored save is damaged: " + e.Message);
                return false;
            }
        }

        public void StageBackup(byte[] data)
        {
            var prefs = SavesReady.Prefs;
            if (prefs == null) { _legacy.StageBackup(data); return; }
            prefs.SetString(BackupKey, Convert.ToBase64String(data));
        }

        public void Stage(byte[] data)
        {
            var prefs = SavesReady.Prefs;
            if (prefs == null) { _legacy.Stage(data); return; }
            prefs.SetString(Key, Convert.ToBase64String(data));
        }

        public void Commit()
        {
            var prefs = SavesReady.Prefs;
            if (prefs == null) { _legacy.Commit(); return; }
            prefs.TrySave();
        }

        public void Clear()
        {
            var prefs = SavesReady.Prefs;
            _legacy.Clear();
            if (prefs == null) return;
            prefs.DeleteKey(Key);
            prefs.DeleteKey(BackupKey);
            prefs.TrySave();
        }
    }
}
