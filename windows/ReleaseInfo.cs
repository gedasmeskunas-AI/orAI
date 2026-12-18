using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace OrAI;

internal sealed record ReleaseInfo(int Build, string Version, int Size, string Digest)
{
    internal const string Feed = "https://raw.githubusercontent.com/gedasmeskunas-AI/orAI/main/updates/windows.txt";
    internal const string Key = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEBiG8kyXdVW4L6t9yCyx1JWmUc3P1x5DNjzso87CPB4LOIErmMJjPRviXlN3okx7VZ+fQSDVOlP9wVwLgT4ehSg==";
    internal string Download => $"https://github.com/gedasmeskunas-AI/orAI/releases/download/v{Version}/orAI-Windows-x64.exe";

    internal static ReleaseInfo Parse(string text, string key = Key)
    {
        string[] lines = text.TrimEnd('\n').Split('\n');
        if (lines.Length != 2 || text.Length > 1024) throw new InvalidDataException();
        using var verifier = ECDsa.Create();
        verifier.ImportSubjectPublicKeyInfo(Convert.FromBase64String(key), out _);
        if (!verifier.VerifyData(Encoding.UTF8.GetBytes(lines[0]), Convert.FromBase64String(lines[1]),
            HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence)) throw new InvalidDataException();
        string[] fields = lines[0].Split('|');
        if (fields.Length != 6 || fields[0] != "orAI" || fields[1] != "windows" ||
            !Regex.IsMatch(fields[2], @"^[1-9][0-9]{0,8}$") ||
            !Regex.IsMatch(fields[3], @"^[0-9]+\.[0-9]+\.[0-9]+(-beta\.[0-9]+)?$") ||
            !int.TryParse(fields[4], out int size) || size is < 1 or > 200000000 ||
            !Regex.IsMatch(fields[5], "^[0-9a-f]{64}$")) throw new InvalidDataException();
        return new(int.Parse(fields[2]), fields[3], size, fields[5]);
    }

    internal async Task SaveChecked(Stream input, string path, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        byte[] buffer = new byte[81920];
        int n;
        while ((n = await input.ReadAsync(buffer, token)) > 0)
        {
            if (file.Position + n > Size) throw new InvalidDataException();
            hash.AppendData(buffer, 0, n);
            await file.WriteAsync(buffer.AsMemory(0,n), token);
        }
        if (file.Length != Size || Convert.ToHexStringLower(hash.GetHashAndReset()) != Digest)
            throw new InvalidDataException();
    }

    // Only the installed executable and its verified sibling are moved.
    internal static void Replace(string current, string staged, Action launch)
    {
        string previous = current + "." + Guid.NewGuid().ToString("N") + ".old";
        File.Move(current, previous);
        try {
            File.Move(staged, current);
            try { launch(); }
            catch { File.Move(current, staged); throw; }
        }
        catch { File.Move(previous, current); throw; }
        try { File.Delete(previous); } catch (IOException) {} catch (UnauthorizedAccessException) {}
    }
}
