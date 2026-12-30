namespace SortThem
{
    public interface ISaveStorage
    {
        bool TryLoad(out byte[] data);
        void Stage(byte[] data);
        void Commit();
        void Clear();
        bool TryLoadBackup(out byte[] data);
        void StageBackup(byte[] data);
    }
}
