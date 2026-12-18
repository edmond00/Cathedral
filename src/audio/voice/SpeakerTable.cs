using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Cathedral.Audio.Voice;

/// <summary>A speaker written into the model's table: its row, the row's 512 numbers, and the real speaker it was made from.</summary>
/// <param name="Row">The row of the table it is written into, which a <see cref="VoiceProfile.Speaker"/> then names.</param>
/// <param name="Embedding">What is written there.</param>
/// <param name="Base">The model's own speaker it was moved from: who reads in its place when the table cannot be written.</param>
public readonly record struct DesignedSpeaker(int Row, float[] Embedding, int Base);

/// <summary>
/// The model's table of speakers: 904 rows of 512 numbers (<c>emb_g.weight</c>), the one thing the
/// model reads a speaker id by (a lookup, nothing else). A row of it is a voice, and a new row is a new
/// voice: the game writes one for every mind (<c>MindVoiceDesign</c>) into rows no mind is read by.
///
/// <para>The sherpa-onnx runtime takes a model by its path, so the table is written into a copy of the
/// model, kept beside the game's other caches (<see cref="CacheFolder"/>) and named by what was written:
/// made once, read on every later launch, and made again only when the voices change. The rows are
/// found by reading the file's structure (an ONNX model is a protocol buffer), not by a fixed offset,
/// so a model with the same table at another place still works.</para>
/// </summary>
internal static class SpeakerTable
{
    public const string Name = "emb_g.weight";

    /// <summary>Where in a model file the table's numbers are, and its shape.</summary>
    public readonly record struct Place(long Offset, int Rows, int Width);

    /// <summary>The table's place in <paramref name="model"/>; null when it has no such table, or not as plain floats.</summary>
    public static Place? Find(string model)
    {
        using var f = new BufferedStream(File.OpenRead(model), 1 << 16);
        long end = f.Length;
        // ModelProto: the graph is field 7. GraphProto: an initializer is field 5. TensorProto: dims 1,
        // data_type 2 (1 = float), name 8, raw_data 9.
        while (f.Position < end)
        {
            var (field, wire) = Tag(f);
            if (field == 7 && wire == 2)
            {
                long len = (long)Varint(f), stop = f.Position + len;
                while (f.Position < stop)
                {
                    var (gf, gw) = Tag(f);
                    if (gf == 5 && gw == 2)
                    {
                        long tl = (long)Varint(f), tstop = f.Position + tl;
                        var t = Tensor(f, tstop);
                        if (t is { } place) return place;
                        f.Position = tstop;
                    }
                    else Skip(f, gw);
                }
                return null;
            }
            Skip(f, wire);
        }
        return null;
    }

    /// <summary>Where the model's espeak voice is named in its metadata ("en-us"): its bytes' place and the name.</summary>
    public readonly record struct VoiceName(long Offset, int Length, string Value);

    /// <summary>
    /// The name of the espeak voice <paramref name="model"/> sounds its words with (its metadata's
    /// <c>voice</c>), and where its bytes are; null when it names none.
    /// </summary>
    public static VoiceName? FindVoice(string model)
    {
        using var f = new BufferedStream(File.OpenRead(model), 1 << 16);
        long end = f.Length;
        // ModelProto: a metadata entry is field 14, a StringStringEntryProto: key 1, value 2.
        while (f.Position < end)
        {
            var (field, wire) = Tag(f);
            if (field == 14 && wire == 2)
            {
                long len = (long)Varint(f), stop = f.Position + len;
                string? key = null, value = null;
                long at = -1;
                while (f.Position < stop)
                {
                    var (ef, ew) = Tag(f);
                    if (ew == 2 && ef is 1 or 2)
                    {
                        int l = (int)Varint(f);
                        long here = f.Position;
                        var b = new byte[l];
                        f.ReadExactly(b);
                        if (ef == 1) key = System.Text.Encoding.UTF8.GetString(b);
                        else { value = System.Text.Encoding.UTF8.GetString(b); at = here; }
                    }
                    else Skip(f, ew);
                }
                if (key == "voice" && value != null) return new VoiceName(at, System.Text.Encoding.UTF8.GetByteCount(value), value);
            }
            else Skip(f, wire);
        }
        return null;
    }

    private static Place? Tensor(Stream f, long stop)
    {
        var dims = new List<long>();
        int type = 0;
        string? name = null;
        long raw = -1, rawLen = 0;
        while (f.Position < stop)
        {
            var (field, wire) = Tag(f);
            if (field == 1 && wire == 0) dims.Add((long)Varint(f));
            else if (field == 1 && wire == 2)
            {
                long l = (long)Varint(f), s = f.Position + l;
                while (f.Position < s) dims.Add((long)Varint(f));
            }
            else if (field == 2 && wire == 0) type = (int)Varint(f);
            else if (field == 8 && wire == 2)
            {
                int l = (int)Varint(f);
                var b = new byte[l];
                f.ReadExactly(b);
                name = System.Text.Encoding.UTF8.GetString(b);
                if (name != Name) return null;
            }
            else if (field == 9 && wire == 2)
            {
                rawLen = (long)Varint(f);
                raw = f.Position;
                f.Position += rawLen;
            }
            else Skip(f, wire);
        }
        if (name != Name || type != 1 || raw < 0 || dims.Count != 2) return null;
        if (dims[0] * dims[1] * 4 != rawLen) return null;
        return new Place(raw, (int)dims[0], (int)dims[1]);
    }

    /// <summary>The table's rows, as the model holds them.</summary>
    public static float[][] Read(string model, Place at)
    {
        using var f = File.OpenRead(model);
        f.Position = at.Offset;
        var bytes = new byte[at.Width * 4];
        var rows = new float[at.Rows][];
        for (int r = 0; r < at.Rows; r++)
        {
            f.ReadExactly(bytes);
            rows[r] = new float[at.Width];
            Buffer.BlockCopy(bytes, 0, rows[r], 0, bytes.Length);
        }
        return rows;
    }

    /// <summary>
    /// The folder the copy is kept in: the user's local application data, under the game's folder
    /// (<c>%LOCALAPPDATA%\ProscribedPalimpsest\cache\voice</c> on a player's machine).
    /// </summary>
    /// <remarks>Throws where the system names none: an empty path would put the copy wherever the game
    /// was started from.</remarks>
    public static string CacheFolder
    {
        get
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root) || !Path.IsPathRooted(root))
                throw new DirectoryNotFoundException("no local application data folder");
            return Path.Combine(root, Cathedral.AppData.FolderName, "cache", "voice");
        }
    }

    /// <summary>
    /// A copy of <paramref name="model"/> with <paramref name="rows"/> written into its table, and,
    /// given <paramref name="voice"/>, the espeak voice it names written over the shipped one (the same
    /// length: <see cref="EspeakVoice.Name"/>): made once (the name says what was written), the copies
    /// of earlier voices removed. Throws on failure.
    /// </summary>
    public static string WriteCopy(string model, Place at, IReadOnlyList<DesignedSpeaker> rows,
                                   (VoiceName Where, string Name)? voice = null)
    {
        if (voice is { } v && System.Text.Encoding.UTF8.GetByteCount(v.Name) != v.Where.Length)
            throw new ArgumentException($"the voice '{v.Name}' is not as long as the shipped '{v.Where.Value}'");
        // FNV-1a over the model's length, the table's place and every number written. The length is
        // the model's own where the path is a link to it: a link's is its own, and a model linked
        // into a second checkout made a different name, and a fresh copy at every start.
        var info = new FileInfo(model);
        if (info.LinkTarget != null && info.ResolveLinkTarget(true) is FileInfo real) info = real;
        long size = info.Length;
        ulong h = 14695981039346656037UL;
        void Mix(ReadOnlySpan<byte> b) { foreach (var x in b) { h ^= x; h *= 1099511628211UL; } }
        Mix(BitConverter.GetBytes(size));
        Mix(BitConverter.GetBytes(at.Offset));
        foreach (var r in rows.OrderBy(r => r.Row))
        {
            Mix(BitConverter.GetBytes(r.Row));
            Mix(System.Runtime.InteropServices.MemoryMarshal.AsBytes(r.Embedding.AsSpan()));
        }
        if (voice is { } vn) Mix(System.Text.Encoding.UTF8.GetBytes("voice:" + vn.Name));
        string dir = CacheFolder;
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"minds-{h:x16}.onnx");
        if (!(File.Exists(path) && new FileInfo(path).Length == size))
        {
            string tmp = path + $".{Environment.ProcessId}.tmp";
            using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            {
                // Copied through a stream, not File.Copy: a copy keeps the model's old time, and another
                // instance sweeping the cache at that moment took the half-made file for one a stopped
                // run had left, and deleted it under this one.
                using (var src = File.OpenRead(model)) src.CopyTo(f);
                foreach (var r in rows)
                {
                    if (r.Row < 0 || r.Row >= at.Rows || r.Embedding.Length != at.Width)
                        throw new ArgumentException($"row {r.Row} does not fit a table of {at.Rows}x{at.Width}");
                    f.Position = at.Offset + (long)r.Row * at.Width * 4;
                    f.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(r.Embedding.AsSpan()));
                }
                if (voice is { } w)
                {
                    f.Position = w.Where.Offset;
                    f.Write(System.Text.Encoding.UTF8.GetBytes(w.Name));
                }
            }
            try { File.Move(tmp, path, overwrite: true); }
            catch (IOException) when (File.Exists(path) && new FileInfo(path).Length == size)
            {
                // Another instance made the same copy first and has it open: theirs is ours.
                TryDelete(tmp);
            }
        }
        // The copies of earlier voices, and anything a stopped run left half made. One still open in a
        // running game is left for the next launch.
        foreach (var old in Directory.EnumerateFiles(dir, "minds-*"))
            if (!string.Equals(Path.GetFullPath(old), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)
                && (!old.EndsWith(".tmp", StringComparison.Ordinal) || File.GetLastWriteTimeUtc(old) < DateTime.UtcNow.AddHours(-1)))
                TryDelete(old);
        return path;
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static (int Field, int Wire) Tag(Stream f)
    {
        ulong t = Varint(f);
        return ((int)(t >> 3), (int)(t & 7));
    }

    private static ulong Varint(Stream f)
    {
        ulong v = 0;
        for (int shift = 0; shift < 64; shift += 7)
        {
            int b = f.ReadByte();
            if (b < 0) throw new EndOfStreamException();
            v |= (ulong)(b & 0x7f) << shift;
            if ((b & 0x80) == 0) return v;
        }
        throw new InvalidDataException("a varint longer than 64 bits");
    }

    private static void Skip(Stream f, int wire)
    {
        switch (wire)
        {
            case 0: Varint(f); break;
            case 1: f.Position += 8; break;
            case 2: { long l = (long)Varint(f); f.Position += l; break; }
            case 5: f.Position += 4; break;
            default: throw new InvalidDataException($"wire type {wire}");
        }
    }
}
