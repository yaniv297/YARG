using System.Collections.Generic;
using SQLite;

namespace BandCareer.Save
{
    /// <summary>
    /// <see cref="ISaveDb"/> over sqlite-net, the SQLite library YARG already ships (Scores/ScoreDatabase.cs).
    /// The Mac tests run this same class against the sqlite-net-pcl NuGet package; YARG's own copy of the
    /// library is only exercised on Windows.
    /// </summary>
    public sealed class SqliteNetSaveDb : ISaveDb
    {
        private readonly SQLiteConnection _db;

        public SqliteNetSaveDb(string path)
        {
            _db = new SQLiteConnection(path);
        }

        public string Path => _db.DatabasePath;

        public int Execute(string sql, params object[] args) => _db.Execute(sql, args);

        public List<T> Query<T>(string sql, params object[] args) where T : new() => _db.Query<T>(sql, args);

        public T Scalar<T>(string sql, params object[] args) => _db.ExecuteScalar<T>(sql, args);

        public void BeginTransaction() => _db.BeginTransaction();

        public void Commit() => _db.Commit();

        public void Rollback() => _db.Rollback();

        public void Dispose() => _db.Dispose();
    }
}
