using A_Finner.Core.Storage;
using Android.Content;
using Android.Database.Sqlite;

namespace A_Finner.Droid;

/// <summary>Stores opaque encrypted payloads in app-private SQLite.</summary>
public sealed class SqliteRecordStore() : SQLiteOpenHelper(Android.App.Application.Context, "vault.db", null, 1), IRecordStore
{
    public override void OnCreate(SQLiteDatabase? db) => db!.ExecSQL(
        "CREATE TABLE records(collection TEXT NOT NULL, id TEXT NOT NULL, updated_at INTEGER NOT NULL, " +
        "payload BLOB NOT NULL, PRIMARY KEY(collection, id))");

    // Add step-by-step migrations here when the version above is raised. Never drop user data.
    public override void OnUpgrade(SQLiteDatabase? db, int oldVersion, int newVersion) { }

    public void Save(IReadOnlyList<StoredRecord> records) => Apply(records, []);

    public void Apply(IReadOnlyList<StoredRecord> records, IReadOnlyList<RecordKey> delete)
    {
        var db = WritableDatabase!;
        db.BeginTransaction();
        try
        {
            foreach (var k in delete)
                db.Delete("records", "collection = ? AND id = ?", [k.Collection, k.Id]);
            foreach (var r in records)
            {
                using var values = new ContentValues();
                values.Put("collection", r.Collection);
                values.Put("id", r.Id);
                values.Put("updated_at", r.UpdatedAt);
                values.Put("payload", r.Payload);
                if (db.Update("records", values, "collection = ? AND id = ?", [r.Collection, r.Id]) == 0)
                    db.InsertOrThrow("records", null, values);
            }
            db.SetTransactionSuccessful();
        }
        finally { db.EndTransaction(); }
    }

    public IReadOnlyList<StoredRecord> Load(string collection)
    {
        using var cursor = ReadableDatabase!.RawQuery(
            "SELECT id, updated_at, payload FROM records WHERE collection = ? ORDER BY rowid", [collection])!;
        var list = new List<StoredRecord>();
        while (cursor.MoveToNext())
            list.Add(new StoredRecord(collection, cursor.GetString(0)!, cursor.GetLong(1), cursor.GetBlob(2)!));
        return list;
    }

    public void Clear() => WritableDatabase!.Delete("records", null, null);
}
