namespace A_Finner.Core.Storage;

/// <summary>One encrypted row. New features add new collections; the table never changes.</summary>
public sealed record StoredRecord(string Collection, string Id, long UpdatedAt, byte[] Payload);

public readonly record struct RecordKey(string Collection, string Id);

public interface IRecordStore
{
    /// <summary>Writes all records in one transaction.</summary>
    void Save(IReadOnlyList<StoredRecord> records);
    IReadOnlyList<StoredRecord> Load(string collection);
    /// <summary>Saves and deletes in one transaction: both happen or neither.</summary>
    void Apply(IReadOnlyList<StoredRecord> save, IReadOnlyList<RecordKey> delete);
    void Clear();
}

public interface IKeyFile
{
    bool Exists { get; }
    byte[] Read();
    void Write(byte[] data);
    void Delete();
}

/// <summary>Binds data to this device (Android Keystore in production).</summary>
public interface IDeviceSealer
{
    byte[] Seal(byte[] plain);
    byte[] Open(byte[] sealedData);
}

public sealed class FileKeyFile(string path) : IKeyFile
{
    public bool Exists => File.Exists(path);
    public byte[] Read() => File.ReadAllBytes(path);
    public void Delete() => File.Delete(path);

    public void Write(byte[] data)
    {
        var temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write))
        {
            stream.Write(data);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temp, path, overwrite: true);
    }
}
