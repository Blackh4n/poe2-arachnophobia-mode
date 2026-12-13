using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

using Microsoft.Win32;

namespace Arachnophobia;

static partial class Game
{
	public const string SteamFolderName = "Path of Exile 2";

	public static string? Detect()
	{
		foreach (var library in SteamLibraries())
		{
			var folder = Path.Combine(library, "steamapps", "common", SteamFolderName);
			if (File.Exists(Path.Combine(folder, "Bundles2", "_.index.bin")))
				return folder;
		}
		return null;
	}

	public static string ResolveBundles(string input)
	{
		var folder = input.Trim().Trim('"');
		if (folder.Length == 0)
			throw new UserError("No game folder is set. Paste the Path of Exile 2 installation folder into the box, then click 'Check'.");
		if (File.Exists(Path.Combine(folder, "_.index.bin")))
			return Path.GetFullPath(folder);
		var bundles = Path.Combine(folder, "Bundles2");
		if (File.Exists(Path.Combine(bundles, "_.index.bin")))
			return Path.GetFullPath(bundles);
		if (File.Exists(Path.Combine(folder, "Content.ggpk")))
			throw new UserError($"'{folder}' looks like the standalone client (Content.ggpk). Only the Steam version (with a 'Bundles2' folder) is supported for now.");
		if (!Directory.Exists(folder))
			throw new UserError($"The folder '{folder}' does not exist.");
		throw new UserError($"Path of Exile 2 was not found in '{folder}'. Select the game installation folder, the one that contains the 'Bundles2' folder.");
	}

	public static unsafe void EnsureNotRunning()
	{
		var snapshot = Native.CreateToolhelp32Snapshot(Native.TH32CS_SNAPPROCESS, 0);
		if (snapshot == -1)
			throw new UserError($"Could not check whether Path of Exile is running (Windows error {Marshal.GetLastPInvokeError()}). Close the game completely, then try again.");
		var running = new List<string>();
		try
		{
			var entry = new Native.PROCESSENTRY32W { dwSize = (uint)sizeof(Native.PROCESSENTRY32W) };
			for (var found = Native.Process32First(snapshot, ref entry); found != 0; found = Native.Process32Next(snapshot, ref entry))
			{
				var name = new string(entry.szExeFile);
				if (name.StartsWith("PathOfExile", StringComparison.OrdinalIgnoreCase))
					running.Add(Path.GetFileNameWithoutExtension(name));
			}
		}
		finally
		{
			Native.CloseHandle(snapshot);
		}
		if (running.Count > 0)
			throw new UserError($"Path of Exile is running ({string.Join(", ", running)}). Close the game completely, then try again.");
	}

	public static string Describe(string bundles)
	{
		var index = new FileInfo(Path.Combine(bundles, "_.index.bin"));
		var exe = new FileInfo(Path.Combine(Path.GetDirectoryName(bundles) ?? bundles, "PathOfExileSteam.exe"));
		var exeText = exe.Exists ? $"{exe.Name} modified {exe.LastWriteTime:yyyy-MM-dd HH:mm}" : "PathOfExileSteam.exe not found";
		return $"Game index: {index.FullName} ({index.Length:N0} bytes, modified {index.LastWriteTime:yyyy-MM-dd HH:mm}); {exeText}";
	}

	static IEnumerable<string> SteamLibraries()
	{
		var roots = new List<string>();
		foreach (var (hive, key, value) in new[]
		{
			(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"),
			(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
			(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath"),
		})
		{
			try
			{
				if (hive.OpenSubKey(key)?.GetValue(value) is string path && Directory.Exists(path))
					roots.Add(Path.GetFullPath(path));
			}
			catch (Exception)
			{
			}
		}
		roots.Add(@"C:\Program Files (x86)\Steam");

		var libraries = new List<string>();
		foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
		{
			libraries.Add(root);
			var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
			if (!File.Exists(vdf))
				continue;
			try
			{
				foreach (Match m in LibraryPath().Matches(File.ReadAllText(vdf)))
					libraries.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
			}
			catch (Exception)
			{
			}
		}
		return libraries.Distinct(StringComparer.OrdinalIgnoreCase);
	}

	[GeneratedRegex("\"path\"\\s+\"([^\"]+)\"")]
	private static partial Regex LibraryPath();
}
