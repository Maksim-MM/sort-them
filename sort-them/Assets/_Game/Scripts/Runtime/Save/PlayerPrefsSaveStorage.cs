using System;
using UnityEngine;

namespace SortThem
{
    public class PlayerPrefsSaveStorage : ISaveStorage
    {
        const string Key = "sortthem.save";
        const string BackupKey = "sortthem.save.backup";

        public bool TryLoad(out byte[] data) => TryLoad(Key, out data);

        public bool TryLoadBackup(out byte[] data) => TryLoad(BackupKey, out data);

        static bool TryLoad(string key, out byte[] data)
        {
            data = null;
            var s = PlayerPrefs.GetString(key, null);
            if (string.IsNullOrEmpty(s)) return false;
            try
            {
                data = Convert.FromBase64String(s);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void Stage(byte[] data)
        {
            PlayerPrefs.SetString(Key, Convert.ToBase64String(data));
        }

        public void StageBackup(byte[] data)
        {
            PlayerPrefs.SetString(BackupKey, Convert.ToBase64String(data));
        }

        public void Commit()
        {
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }
    }
}
