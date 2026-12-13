using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

using LibBundle3;
using LibBundle3.Records;

namespace Arachnophobia;

sealed class UserError(string message, Exception? inner = null) : Exception(message, inner);

readonly record struct Outcome(string Text, bool Ok);

sealed class Plan(Target target)
{
	public Target Target { get; } = target;
	public FileRecord? Record { get; set; }
	public string Text { get; set; } = "";
	public Match? Skin { get; set; }
	public Match? HideLine { get; set; }
	public List<string> Hidden { get; set; } = [];
	public string? Error { get; set; }

	public int HiddenCount => Target.Segments.Count(Hidden.Contains);
	public bool IsApplied => Error is null && HiddenCount == Target.Segments.Length;
	public bool IsOriginal => Error is null && HiddenCount == 0;

	public string Describe()
	{
		var state = Error is not null ? "FAILED  " : IsApplied ? "hidden  " : IsOriginal ? "original" : $"partial {HiddenCount}/{Target.Segments.Length}";
		return Error is null
			? $"[{state}] {Target.Name}"
			: $"[{state}] {Target.Name}{Environment.NewLine}    file: {Target.AoPath}{Environment.NewLine}    reason: {Error}";
	}
}

static partial class Patcher
{
	public static Action<string> Log { get; set; } = _ => { };

	public static Outcome Check(string input)
	{
		var bundles = Game.ResolveBundles(input);
		using var index = Open(bundles, false);
		return Summarize(Analyze(index));
	}

	public static Outcome Hide(string input) => Change(input, true);

	public static Outcome Restore(string input) => Change(input, false);

	static Outcome Change(string input, bool hide)
	{
		var bundles = Game.ResolveBundles(input);
		Game.EnsureNotRunning();
		using var index = Open(bundles, true);
		var plans = Analyze(index);
		var changes = plans
			.Where(p => p.Error is null && (hide ? !p.IsApplied : !p.IsOriginal))
			.Select(p => (Plan: p, Content: Encoding.Unicode.GetBytes(hide ? AddSegments(p) : RemoveSegments(p))))
			.ToList();

		if (changes.Count == 0)
		{
			Log(hide ? "Nothing to write: every file that could be processed already hides the spider parts." : "Nothing to write: every file that could be processed is already original.");
			return Summarize(plans);
		}

		Log($"Writing {changes.Count} file(s) to the game index...");
		try
		{
			foreach (var (plan, content) in changes)
				plan.Record!.Write(content);
			index.Save();
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			throw new UserError($"Writing the game files failed: {e.Message} Make sure the game is closed and Steam is not updating it. If the game does not start afterwards, use Steam > Path of Exile 2 > Properties > Installed Files > Verify integrity of game files.", e);
		}

		foreach (var (plan, content) in changes)
			if (!plan.Record!.Read().Span.SequenceEqual(content))
				throw new UserError($"Verification failed: '{plan.Target.AoPath}' does not contain what was written. Use Steam 'Verify integrity of game files' to repair the game, then report this log.");
		Log($"Saved and verified {changes.Count} file(s).");
		return Summarize(Analyze(index));
	}

	static LibBundle3.Index Open(string bundles, bool writable)
	{
		if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "oo2core.dll")))
			throw new UserError("oo2core.dll is missing. Put oo2core.dll (from the LibGGPK3 release: https://github.com/aianlinb/LibGGPK3/releases) in the same folder as this program.");

		Log(Game.Describe(bundles));
		var path = Path.Combine(bundles, "_.index.bin");
		FileStream stream;
		try
		{
			stream = writable
				? File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)
				: File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		}
		catch (UnauthorizedAccessException e)
		{
			throw new UserError($"Windows denied access to '{path}'. Try running this program as administrator.", e);
		}
		catch (IOException e)
		{
			throw new UserError($"'{path}' is in use: {e.Message} Close the game and wait until Steam finishes updating it.", e);
		}

		try
		{
			return new LibBundle3.Index(stream, false, false, writable ? new DriveBundleFactory(bundles) : new ReadOnlyBundleFactory(bundles));
		}
		catch (Exception e)
		{
			stream.Dispose();
			throw new UserError($"The game index could not be read ({e.GetType().Name}: {e.Message}). A game update may have changed the file format. Please report this log.", e);
		}
	}

	static List<Plan> Analyze(LibBundle3.Index index)
	{
		var meshes = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
		var plans = new List<Plan>();
		foreach (var target in Targets.All)
		{
			var plan = new Plan(target);
			try
			{
				Inspect(index, plan, meshes);
			}
			catch (Exception e)
			{
				plan.Error = $"{e.GetType().Name}: {e.Message}";
			}
			plans.Add(plan);
			Log(plan.Describe());
		}
		return plans;
	}

	static void Inspect(LibBundle3.Index index, Plan plan, Dictionary<string, HashSet<string>> meshes)
	{
		if (!index.TryGetFile(plan.Target.AoPath, out var record))
		{
			plan.Error = "the file is not in the game index (renamed or removed by a game update?)";
			return;
		}
		plan.Record = record;
		plan.Text = Encoding.Unicode.GetString(record.Read().Span);

		var skins = SkinLine().Matches(plan.Text);
		if (skins.Count != 1)
		{
			plan.Error = $"expected exactly one 'skin = \"...\"' line followed by a line break, found {skins.Count} (the file format may have changed)";
			return;
		}
		plan.Skin = skins[0];

		var blockStart = plan.Skin.Index + plan.Skin.Length;
		var blockEnd = BlockEnd().Match(plan.Text, blockStart);
		if (!blockEnd.Success)
		{
			plan.Error = "the 'SkinMesh' block has no closing '}' (the file format may have changed)";
			return;
		}
		var hideLines = HideLine().Matches(plan.Text, blockStart).Where(m => m.Index < blockEnd.Index).ToArray();
		if (hideLines.Length > 1)
		{
			plan.Error = $"the 'SkinMesh' block has {hideLines.Length} 'hide_segments' lines, expected at most one (the file format may have changed)";
			return;
		}
		plan.HideLine = hideLines.FirstOrDefault();

		var mesh = plan.Skin.Groups["path"].Value;
		if (!meshes.TryGetValue(mesh, out var segments))
			meshes[mesh] = segments = MeshSegments(index, mesh);
		var missing = plan.Target.Segments.Where(s => !segments.Contains(s)).ToArray();
		if (missing.Length > 0)
		{
			plan.Error = $"segment(s) {string.Join(", ", missing)} not found in mesh '{mesh}'. Segments in this mesh: {string.Join(", ", segments)}";
			return;
		}

		plan.Hidden = plan.HideLine is { } line
			? [.. line.Groups["hide"].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)]
			: [];
	}

	static HashSet<string> MeshSegments(LibBundle3.Index index, string meshPath)
	{
		if (!index.TryGetFile(meshPath, out var mesh))
			throw new UserError($"mesh '{meshPath}' is not in the game index");
		var meshText = Encoding.Unicode.GetString(mesh.Read().Span);
		var segments = new HashSet<string>(StringComparer.Ordinal);
		foreach (Match data in SkinnedMeshData().Matches(meshText))
		{
			var headerPath = data.Groups[1].Value + ".header";
			if (!index.TryGetFile(headerPath, out var header))
				throw new UserError($"mesh data header '{headerPath}' is not in the game index");
			segments.UnionWith(SegmentNames(header.Read().Span));
		}
		if (segments.Count == 0)
			throw new UserError($"no mesh segments found for '{meshPath}' (the mesh format may have changed)");
		return segments;
	}

	static HashSet<string> SegmentNames(ReadOnlySpan<byte> header)
	{
		var names = new HashSet<string>(StringComparer.Ordinal);
		for (var i = 0; i + 8 <= header.Length; i++)
		{
			var length = BinaryPrimitives.ReadInt32LittleEndian(header[i..]);
			if (length is < 3 or > 64 || BinaryPrimitives.ReadInt32LittleEndian(header[(i + 4)..]) != 0 || i + 8 + length > header.Length)
				continue;
			var name = header.Slice(i + 8, length);
			if (!name.ContainsAnyExceptInRange((byte)33, (byte)126))
				names.Add(Encoding.ASCII.GetString(name));
		}
		return names;
	}

	static string AddSegments(Plan plan)
	{
		var names = plan.Hidden.Concat(plan.Target.Segments.Where(s => !plan.Hidden.Contains(s)));
		var joined = string.Join(", ", names);
		if (plan.HideLine is { } line)
			return ReplaceGroup(plan.Text, line.Groups["hide"], joined);

		var skin = plan.Skin!;
		var newline = skin.Groups["newline"];
		var inserted = $"{newline.Value}{skin.Groups["indent"].Value}\thide_segments = \"{joined}\"";
		return plan.Text[..newline.Index] + inserted + plan.Text[newline.Index..];
	}

	static string RemoveSegments(Plan plan)
	{
		var line = plan.HideLine!;
		var remaining = plan.Hidden.Where(s => !plan.Target.Segments.Contains(s)).ToList();
		if (remaining.Count > 0)
			return ReplaceGroup(plan.Text, line.Groups["hide"], string.Join(", ", remaining));

		var start = line.Index - (line.Index >= 2 && plan.Text[line.Index - 2] == '\r' ? 2 : 1);
		return plan.Text[..start] + plan.Text[(line.Index + line.Length)..];
	}

	static string ReplaceGroup(string text, Group group, string value) =>
		text[..group.Index] + value + text[(group.Index + group.Length)..];

	static Outcome Summarize(List<Plan> plans)
	{
		var total = plans.Count;
		var failed = plans.Count(p => p.Error is not null);
		var applied = plans.Count(p => p.IsApplied);
		var original = plans.Count(p => p.IsOriginal);
		Log($"Summary: {applied} hidden, {original} original, {total - failed - applied - original} partial, {failed} failed (of {total} monster files).");

		if (failed > 0)
			return new($"{failed} of {total} monster files could not be processed (probably a game update). Spiders hidden in {applied} files. Click 'Copy log' and report it.", false);
		if (applied == total)
			return new($"Spiders are hidden ({total} monster files).", true);
		if (original == total)
			return new("Original game files: spiders are visible.", true);
		return new($"Partially applied ({applied} of {total}). Click 'Hide spiders' to finish.", true);
	}

	[GeneratedRegex("^(?<indent>[ \\t]*)skin = \"(?<path>[^\"]+)\"(?<newline>\\r?\\n)", RegexOptions.Multiline)]
	private static partial Regex SkinLine();

	[GeneratedRegex("^[ \\t]*hide_segments = \"(?<hide>[^\"]*)\"", RegexOptions.Multiline)]
	private static partial Regex HideLine();

	[GeneratedRegex("^[ \\t]*\\}", RegexOptions.Multiline)]
	private static partial Regex BlockEnd();

	[GeneratedRegex("SkinnedMeshData \"([^\"]+)\"")]
	private static partial Regex SkinnedMeshData();
}

sealed class ReadOnlyBundleFactory(string directory) : DriveBundleFactory(directory)
{
	public override Bundle GetBundle(BundleRecord record) =>
		new(File.Open(BaseDirectory + record.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), false, record);

	public override Stream CreateBundle(string bundlePath) => throw new InvalidOperationException("The game files were opened read-only.");

	public override bool DeleteBundle(string bundlePath) => throw new InvalidOperationException("The game files were opened read-only.");
}
