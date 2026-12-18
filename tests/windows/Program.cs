using System.Drawing;
using OrAI;

var area = new Rectangle(-1920, 0, 1920, 1040);
var left = new Rectangle(-1920, 0, 960, 1040);
var right = new Rectangle(-960, 0, 960, 1040);

void Check(string name, bool expected, params Rectangle[] windows)
{
    if (Coverage.Covered(area, windows) != expected) throw new Exception(name);
    Console.WriteLine($"PASS {name}");
}
Check("Visible desktop", false);
Check("Maximized window excluding taskbar", true, area);
Check("Window on a different monitor", false, new Rectangle(0, 0, 1920, 1080));
Check("Two snapped windows", true, left, right);
Check("One pixel exposed", false, left, right with { X = -959 });
Check("Overlapping windows", false, left, left);
Check("Fullscreen across monitors", true, new Rectangle(-2000, -100, 4000, 1300));
Check("Four quadrants", true, left, right with { Height = 520 }, right with { Y = 520 }, left);

void Expect(bool ok, string description)
{
    if (!ok) throw new Exception(description);
    Console.WriteLine("PASS " + description);
}
using var key = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
string pub = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
byte[] data = [1,2,3];
string sha = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(data));
string Signed(string platform) {
    string message = $"orAI|{platform}|10|1.0.0-beta.10|3|{sha}";
    byte[] sig = key.SignData(System.Text.Encoding.UTF8.GetBytes(message),
        System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.DSASignatureFormat.Rfc3279DerSequence);
    return message + "\n" + Convert.ToBase64String(sig);
}
var record = Signed("windows");
var release = ReleaseInfo.Parse(record,pub);
Expect(release.Build == 10 && release.Download.EndsWith("v1.0.0-beta.10/orAI-Windows-x64.exe"), "Signed Windows release");
foreach (string bad in new[] { Signed("mac"),record.Replace("|10|","|11|") }) {
    try { ReleaseInfo.Parse(bad,pub); throw new Exception("Invalid release accepted"); }
    catch (InvalidDataException) { Console.WriteLine("PASS rejected invalid update"); }
}
var dir = Directory.CreateTempSubdirectory("orai-test");
try {
    string current=Path.Combine(dir.FullName,"old"), staged=Path.Combine(dir.FullName,"new");
    File.WriteAllText(current,"previous");
    try { await release.SaveChecked(new MemoryStream([1,2,4]),staged,default); throw new Exception("Bad hash accepted"); }
    catch (InvalidDataException) { Console.WriteLine("PASS rejected invalid download"); }
    File.Delete(staged);
    await release.SaveChecked(new MemoryStream(data),staged,default);
    try { ReleaseInfo.Replace(current,staged,()=>throw new IOException()); }
    catch (IOException) {}
    Expect(File.ReadAllText(current)=="previous","Rollback after launch failure");
    ReleaseInfo.Replace(current,staged,()=>{});
    Expect(File.ReadAllBytes(current).SequenceEqual(data),"Replace after download");
} finally { dir.Delete(true); }
