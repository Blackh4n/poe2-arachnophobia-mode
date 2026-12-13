using System.Text;

using LibBundle3;
using LibBundle3.Records;

if (args.Length < 3) {
	Console.Error.WriteLine("usage: SpiderScan <Bundles2 dir> list <substring>...");
	Console.Error.WriteLine("       SpiderScan <Bundles2 dir> extract <outDir> <path>...");
	Console.Error.WriteLine("       SpiderScan <Bundles2 dir> grep <pathPrefix> <extension> <text>");
	return 1;
}

var dir = Path.GetFullPath(args[0]);
var command = args[1];
using var index = new LibBundle3.Index(File.Open(Path.Combine(dir, "_.index.bin"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite), false, false, new ReadOnlyBundleFactory(dir));
var unparsed = index.ParsePaths();
Console.Error.WriteLine($"files: {index.Files.Count}, unparsed paths: {unparsed}");

switch (command) {
	case "list":
		var patterns = args[2..];
		foreach (var f in index.Files.Values)
			if (f.Path is { } p && patterns.Any(s => p.Contains(s, StringComparison.OrdinalIgnoreCase)))
				Console.WriteLine($"{p}\t{f.Size}");
		break;
	case "extract":
		var outDir = args[2];
		foreach (var p in args[3..]) {
			if (!index.TryGetFile(p, out var f)) {
				Console.Error.WriteLine($"missing: {p}");
				continue;
			}
			var dest = Path.Combine(outDir, p);
			Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
			File.WriteAllBytes(dest, f.Read().ToArray());
			Console.WriteLine($"ok: {p}");
		}
		break;
	case "grep" when args.Length >= 5:
		var (prefix, ext, needle) = (args[2], args[3], args[4]);
		var targets = index.Files.Values.Where(f => f.Path is { } p
			&& p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && p.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
		LibBundle3.Index.Extract(targets, (f, content) => {
			if (content is { } c)
				foreach (var line in Encoding.Unicode.GetString(c.Span).Split('\n'))
					if (line.Contains(needle, StringComparison.OrdinalIgnoreCase))
						Console.WriteLine($"{f.Path}: {line.Trim()}");
			return false;
		});
		break;
	default:
		Console.Error.WriteLine($"unknown command or missing arguments: {command}");
		return 1;
}
return 0;

class ReadOnlyBundleFactory(string dir) : DriveBundleFactory(dir) {
	public override Bundle GetBundle(BundleRecord record) =>
		new(File.Open(BaseDirectory + record.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), false, record);
	public override Stream CreateBundle(string bundlePath) => throw new InvalidOperationException("read-only mode");
	public override bool DeleteBundle(string bundlePath) => throw new InvalidOperationException("read-only mode");
}
