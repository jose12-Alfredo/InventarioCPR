using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace InventarioCPR.Operations;

/// <summary>
/// Encrypted files with the cryptography included in .NET. One password opens the whole backup folder:
/// PBKDF2-SHA256 turns it into a master key, HKDF derives a different key for every file, and AES-256-GCM detects any change.
/// Layout: "ICPR1" · iterations (4) · password salt (16) · file salt (32) · tag (16) · content. Everything before the tag is authenticated.
/// </summary>
public sealed class Vault
{
    public const int MinimumPassword = 16;
    private const int Iterations = 600_000, Header = 5 + 4 + 16 + 32, Tag = 16;
    private static readonly byte[] Magic = "ICPR1"u8.ToArray();
    private readonly string password;
    private readonly byte[] salt;
    private readonly Dictionary<string, byte[]> masters = [];

    /// <param name="existing">A file already in the backup folder. Its salt is reused so the slow derivation runs once.</param>
    public Vault(string password, string? existing = null)
    {
        if (password.Length < MinimumPassword) throw new OperationsException($"La contraseña de los respaldos necesita al menos {MinimumPassword} caracteres.");
        this.password = password;
        salt = existing is null ? RandomNumberGenerator.GetBytes(16) : ReadHeader(File.ReadAllBytes(existing)).Salt;
    }

    public void Write(string path, string purpose, ReadOnlySpan<byte> content)
    {
        var file = new byte[Header + Tag + content.Length];
        Magic.CopyTo(file, 0);
        BinaryPrimitives.WriteInt32BigEndian(file.AsSpan(5), Iterations);
        salt.CopyTo(file, 9);
        RandomNumberGenerator.Fill(file.AsSpan(25, 32));
        using var cipher = new AesGcm(Key(salt, Iterations, file.AsSpan(25, 32), purpose), Tag);
        // The key is unique to this file, so a fixed nonce is never used twice with it.
        cipher.Encrypt(new byte[12], content, file.AsSpan(Header + Tag), file.AsSpan(Header, Tag), file.AsSpan(0, Header));
        var partial = path + ".tmp";
        using (var stream = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None)) { stream.Write(file); stream.Flush(flushToDisk: true); }
        File.Move(partial, path, overwrite: false);
    }

    public byte[] Read(string path, string purpose)
    {
        var file = File.ReadAllBytes(path);
        var header = ReadHeader(file);
        var content = new byte[file.Length - Header - Tag];
        using var cipher = new AesGcm(Key(header.Salt, header.Iterations, file.AsSpan(25, 32), purpose), Tag);
        try { cipher.Decrypt(new byte[12], file.AsSpan(Header + Tag), file.AsSpan(Header, Tag), content, file.AsSpan(0, Header)); }
        catch (AuthenticationTagMismatchException) { throw new OperationsException($"No se pudo abrir «{Path.GetFileName(path)}»: la contraseña no corresponde o el archivo está dañado."); }
        return content;
    }

    private byte[] Key(ReadOnlySpan<byte> salt, int iterations, ReadOnlySpan<byte> fileSalt, string purpose)
    {
        var id = Convert.ToHexString(salt) + iterations;
        if (!masters.TryGetValue(id, out var master))
            masters[id] = master = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
        var key = new byte[32];
        HKDF.DeriveKey(HashAlgorithmName.SHA256, master, key, fileSalt, Encoding.UTF8.GetBytes(purpose));
        return key;
    }

    private static (int Iterations, byte[] Salt) ReadHeader(byte[] file)
    {
        if (file.Length < Header + Tag || !file.AsSpan(0, 5).SequenceEqual(Magic)) throw new OperationsException("El archivo no es un respaldo de InventarioCPR o está incompleto.");
        var iterations = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(5));
        if (iterations is < 100_000 or > 10_000_000) throw new OperationsException("El encabezado del respaldo está dañado.");
        return (iterations, file[9..25]);
    }
}

/// <summary>A problem the person can act on. Its message is shown as is and never contains connection data.</summary>
public sealed class OperationsException(string message) : Exception(message);
