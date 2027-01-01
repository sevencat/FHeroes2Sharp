using System.Buffers.Binary;
using System.Text;

namespace FHeroes2.Assets.Agg;

/// <summary>One entry of an AGG archive: its payload position and size.</summary>
public readonly record struct AssetEntry(string Name, uint Offset, uint Size);

/// <summary>
/// Reader for the game's <c>*.agg</c> archives. It is a one to one port of
/// <c>fheroes2::AGGFile</c> in fheroes2 <c>src/engine/agg_file.cpp</c>.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>fheroes2::AGGFile::open</c> (agg_file.cpp:30), <c>fheroes2::AGGFile::read</c>
/// (agg_file.cpp:72) and the layout constants in <c>src/engine/agg_file.h</c>:
/// <c>_maxFilenameSize = 15</c> (line 48), <c>open</c> (line 53), <c>read</c> (line 56).
/// </para>
/// <para>
/// Layout of an archive:
/// <code>
/// uint16                     entry count
/// count x { uint32 hash, uint32 offset, uint32 size }
/// payload ...
/// EOF - count * 15           count x 15 byte name table (ASCII, zero padded)
/// </code>
/// </para>
/// <para>
/// Opening validates every name hash, refuses archives whose header records would not fit and
/// rejects duplicate names (the reference clears its map and fails in that case). Names are kept in
/// their original case for lookups, while the hash itself is case insensitive.
/// </para>
/// </remarks>
public sealed class AssetArchive : IDisposable
{
    /// <summary>
    /// Size of one name in the trailing name table: 8.3 name plus zero padding.
    /// <c>AGGFile::_maxFilenameSize</c> (agg_file.h:48).
    /// </summary>
    public const int MaxFileNameSize = 15;

    /// <summary>Size of one file record: three <c>uint32_t</c>, <c>fileRecordSize</c> at agg_file.cpp:38.</summary>
    private const int FileRecordSize = 12;

    // std::map<std::string, ..., std::less<>> orders the entries lexicographically; keep the
    // same order so that the enumeration matches the reference implementation.
    private readonly SortedDictionary<string, AssetEntry> _entries = new(StringComparer.Ordinal);

    private Stream? _stream;
    private bool _disposed;

    private AssetArchive(string path, Stream stream)
    {
        Path = path;
        _stream = stream;
    }

    /// <summary>Full path of the archive file.</summary>
    public string Path { get; }

    /// <summary>Number of entries that passed the validation when the archive was opened.</summary>
    public int Count => _entries.Count;

    /// <summary>Entries in <c>std::map</c> order (lexicographic by name).</summary>
    public IEnumerable<AssetEntry> Entries => _entries.Values;

    /// <summary>
    /// Opens <paramref name="path"/> and validates all name hashes. Returns <see langword="null"/>
    /// and logs the reason when the archive is missing or corrupted.
    /// </summary>
    /// <remarks>
    /// <c>fheroes2::AGGFile::open</c> (agg_file.cpp:30-70):
    /// <list type="number">
    /// <item>open the stream, <c>_stream.open( fileName, "rb" )</c> (line 32);</item>
    /// <item>read the size and the <c>uint16</c> entry count (lines 35-36);</item>
    /// <item>refuse when <c>count * (12 + 15) &gt;= size</c> (line 40);</item>
    /// <item>read <c>count * 12</c> bytes of file records (line 44);</item>
    /// <item>seek to <c>size - 15 * count</c> and read the name table (lines 45-47);</item>
    /// <item>for every entry read the 15 byte name, compare the stored hash with
    /// <c>calculateAggFilenameHash( name )</c> (line 53) and remember offset and size
    /// (lines 58-59), <c>_files.try_emplace</c> (line 61);</item>
    /// <item>reject when the entry count does not match the map size (line 64) and return
    /// <c>!_stream.fail()</c> (line 69).</item>
    /// </list>
    /// </remarks>
    public static AssetArchive? Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        FileStream stream;
        try
        {
            // agg_file.cpp:32: _stream.open( fileName, "rb" )
            stream = File.OpenRead(path);
        }
        catch (IOException exception)
        {
            Core.Diagnostics.GameLog.Error($"Error opening AGG file '{path}'", exception);
            return null;
        }
        catch (UnauthorizedAccessException exception)
        {
            Core.Diagnostics.GameLog.Error($"Error opening AGG file '{path}'", exception);
            return null;
        }

        AssetArchive archive = new(System.IO.Path.GetFullPath(path), stream);

        // agg_file.cpp:33-67: everything between the open and the final !_stream.fail() check.
        if (!archive.ParseHeader())
        {
            archive.Dispose();
            return null;
        }

        return archive;
    }

    /// <summary>
    /// Creates an archive from an in-memory image of the file (<paramref name="bytes"/>), the way
    /// the tests feed synthetic archives. The bytes are copied.
    /// </summary>
    /// <remarks>C#-only overload; the reference only reads real files (agg_file.cpp:30).</remarks>
    public static AssetArchive? Open(ReadOnlySpan<byte> bytes)
    {
        MemoryStream memory = new(bytes.ToArray(), writable: false);
        AssetArchive archive = new("<memory>", memory);
        if (!archive.ParseHeader())
        {
            archive.Dispose();
            return null;
        }

        return archive;
    }

    /// <summary>Returns the payload of <paramref name="name"/> or <see langword="null"/> when it is missing.</summary>
    /// <remarks>
    /// <c>fheroes2::AGGFile::read</c> (agg_file.cpp:72-86): look the name up in the map, return an
    /// empty vector when it is missing (line 76), otherwise seek to the offset and read the size
    /// (lines 81-82). An empty payload is also returned for a zero sized entry (line 84).
    /// </remarks>
    public byte[]? TryRead(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        // agg_file.cpp:74-77: _files.find( fileName ); return {} when not found.
        return _entries.TryGetValue(name, out AssetEntry entry) ? ReadBytes(entry) : null;
    }

    /// <summary>Returns the payload of <paramref name="name"/> or an empty array when it is missing.</summary>
    /// <remarks>agg_file.cpp:72-86: the reference always returns a vector, empty on failure.</remarks>
    public byte[] Read(string name) => TryRead(name) ?? [];

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stream?.Dispose();
        _stream = null;
    }

    private byte[] ReadBytes(AssetEntry entry)
    {
        // agg_file.cpp:80-85: if ( fileSize > 0 ) { _stream.seek( fileOffset ); return _stream.getRaw( fileSize ); }
        if (entry.Size == 0 || _stream is null || entry.Size > int.MaxValue)
        {
            return [];
        }

        byte[] buffer = new byte[entry.Size];
        try
        {
            _stream.Seek(entry.Offset, SeekOrigin.Begin);
            if (!ReadExactly(_stream, buffer))
            {
                // agg_file.cpp:81-82: seek + getRaw; fread != 1 -> setFail() and an empty vector.
                return [];
            }
        }
        catch (IOException)
        {
            return [];
        }

        return buffer;
    }

    /// <summary>The body of <c>fheroes2::AGGFile::open</c> (agg_file.cpp:30-70).</summary>
    private bool ParseHeader()
    {
        Stream stream = _stream ?? throw new InvalidOperationException("The archive stream is closed.");

        // agg_file.cpp:35-36: const size_t size = _stream.size(); const size_t count = _stream.getLE16();
        long fileSize = stream.Length;
        if (fileSize < 2)
        {
            return false;
        }

        Span<byte> header = stackalloc byte[2];
        if (stream.Read(header) != 2)
        {
            return false;
        }

        int count = BinaryPrimitives.ReadUInt16LittleEndian(header);

        // agg_file.cpp:40: if ( count * ( fileRecordSize + _maxFilenameSize ) >= size ) return false;
        if ((long)count * (FileRecordSize + MaxFileNameSize) >= fileSize)
        {
            return false;
        }

        // agg_file.cpp:44: ROStreamBuf fileEntries = _stream.getStreamBuf( count * fileRecordSize );
        byte[] records = new byte[count * FileRecordSize];
        if (!ReadExactly(stream, records))
        {
            return false;
        }

        // agg_file.cpp:45-47: _stream.seek( size - nameEntriesSize ); nameEntries = getStreamBuf( nameEntriesSize );
        byte[] names = new byte[count * MaxFileNameSize];
        long nameTableOffset = fileSize - names.Length;
        if (nameTableOffset < 0)
        {
            return false;
        }

        stream.Seek(nameTableOffset, SeekOrigin.Begin);
        if (!ReadExactly(stream, names))
        {
            return false;
        }

        // agg_file.cpp:51-62: read one name and its record per entry.
        for (int i = 0; i < count; ++i)
        {
            // agg_file.cpp:52: std::string name = nameEntries.getString( _maxFilenameSize );
            // getString stops at the first NUL byte (serialize.h:535).
            ReadOnlySpan<byte> nameSpan = names.AsSpan(i * MaxFileNameSize, MaxFileNameSize);
            int terminator = nameSpan.IndexOf((byte)0);
            if (terminator < 0)
            {
                terminator = MaxFileNameSize;
            }

            // agg_file.cpp:54-57: check the 32 bit filename hash, clear and fail on mismatch.
            uint fileHash = BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(i * FileRecordSize));
            uint expectedHash = AggFileNameHash.Compute(nameSpan[..terminator]);
            if (fileHash != expectedHash)
            {
                _entries.Clear();
                return false;
            }

            // agg_file.cpp:58-59: const uint32_t fileOffset = fileEntries.getLE32(); fileSize = getLE32();
            uint fileOffset = BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan((i * FileRecordSize) + 4));
            uint entrySize = BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan((i * FileRecordSize) + 8));

            // agg_file.cpp:61: _files.try_emplace( std::move( name ), std::make_pair( fileSize, fileOffset ) );
            string name = Encoding.ASCII.GetString(nameSpan[..terminator]);
            if (!_entries.TryAdd(name, new AssetEntry(name, fileOffset, entrySize)))
            {
                _entries.Clear();
                return false;
            }
        }

        // agg_file.cpp:64-69: if ( _files.size() != count ) { _files.clear(); return false; }
        return _entries.Count == count;
    }

    /// <summary>Reads exactly <paramref name="buffer"/>.Length bytes, the <c>fread</c> of <c>getRaw</c>.</summary>
    private static bool ReadExactly(Stream stream, byte[] buffer)
    {
        int total = 0;
        while (total < buffer.Length)
        {
            int read = stream.Read(buffer, total, buffer.Length - total);
            if (read <= 0)
            {
                return false;
            }

            total += read;
        }

        return true;
    }
}
