using System;
using System.Collections.Generic;

namespace BandCareer.Save
{
    /// <summary>
    /// The little the save layer needs from a SQLite connection. In the game it's YARG's sqlite-net
    /// (<see cref="SqliteNetSaveDb"/>); the Mac tests use the same library from NuGet and wrap it to inject failures.
    /// Only plain column types cross it: long/int/double/string/bool and their nullables.
    /// </summary>
    public interface ISaveDb : IDisposable
    {
        /// <summary>Runs a statement that returns no rows. Returns the number of rows it changed.</summary>
        int Execute(string sql, params object[] args);

        /// <summary>Runs a query and maps each row to a new T by column name = property name.</summary>
        List<T> Query<T>(string sql, params object[] args) where T : new();

        /// <summary>The first column of the first row, or default when there is no row.</summary>
        T Scalar<T>(string sql, params object[] args);

        void BeginTransaction();
        void Commit();
        void Rollback();
    }
}
