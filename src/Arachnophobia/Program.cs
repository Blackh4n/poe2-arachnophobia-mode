using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;

using static Arachnophobia.Native;

namespace Arachnophobia;

static unsafe class Program
{
	const string Title = "PoE2 Arachnophobia Mode";
	const string ClassName = "ArachnophobiaWindow";
	const int CheckId = 1, HideId = 2, RestoreId = 3, CopyId = 4;
	const int Width = 640, Height = 520;

	static readonly uint BackgroundColor = Rgb(12, 11, 9), PanelColor = Rgb(20, 17, 14);
	static readonly uint TitleColor = Rgb(223, 196, 135), TextColor = Rgb(196, 184, 158), MutedColor = Rgb(133, 122, 102);
	static readonly uint DisabledColor = Rgb(90, 82, 70), OkColor = Rgb(230, 211, 163), ErrorColor = Rgb(224, 96, 78);

	static readonly ConcurrentQueue<Action> pending = new();
	static readonly StringBuilder logText = new();
	static readonly Lock logLock = new();
	static nint window, pathBox, folderLabel, statusLabel, infoLabel, logBox, checkButton, hideButton, restoreButton;
	static nint backgroundBrush, panelBrush, buttonBrush, primaryBrush, pressedBrush, borderBrush, goldBrush, edgeBrush;
	static nint textFont, statusFont, titleFont, buttonFont;
	static double scale = 1;
	static bool statusOk = true;
	static int busy;

	static string Version => typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "unknown";

	[STAThread]
	static int Main(string[] args) => args.Length > 0 ? RunCommandLine(args) : RunWindow();

	static int RunCommandLine(string[] args)
	{
		Patcher.Log = Console.WriteLine;
		Console.WriteLine($"{Title} {Version}");
		var folder = args.Length > 1 ? args[1] : Game.Detect() ?? "";
		Func<string, Outcome>? operation = args[0] switch
		{
			"--check" => Patcher.Check,
			"--hide" => Patcher.Hide,
			"--restore" => Patcher.Restore,
			_ => null,
		};
		if (operation is null)
		{
			Console.WriteLine("Usage: Arachnophobia.exe [--check | --hide | --restore] [game folder]");
			return 1;
		}
		var (status, error) = Execute(operation, folder);
		Console.WriteLine(status.Text);
		return error is null && status.Ok ? 0 : 1;
	}

	static (Outcome Status, string? Error) Execute(Func<string, Outcome> operation, string folder)
	{
		try
		{
			return (operation(folder), null);
		}
		catch (UserError e)
		{
			Patcher.Log($"ERROR: {e.Message}");
			if (e.InnerException is not null)
				Patcher.Log($"Details: {e.InnerException}");
			return (new($"Error: {e.Message}", false), e.Message);
		}
		catch (Exception e)
		{
			Patcher.Log($"UNEXPECTED ERROR: {e}");
			return (new("Unexpected error. Click 'Copy log' and report it.", false), $"An unexpected error happened:\n{e.Message}\n\nClick 'Copy log' and report the log.");
		}
	}

	static int RunWindow()
	{
		Patcher.Log = Log;
		scale = GetDpiForSystem() / 96.0;
		CreateResources();
		var instance = GetModuleHandle(0);
		fixed (char* className = ClassName)
		{
			var windowClass = new WNDCLASSEXW
			{
				cbSize = (uint)sizeof(WNDCLASSEXW),
				lpfnWndProc = &WindowProc,
				hInstance = instance,
				hCursor = LoadCursor(0, IDC_ARROW),
				hbrBackground = backgroundBrush,
				lpszClassName = className,
			};
			if (RegisterClassEx(windowClass) == 0)
				return 1;
		}

		const uint style = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX;
		var rect = new RECT { right = Scale(Width), bottom = Scale(Height) };
		AdjustWindowRectEx(ref rect, style, 0, 0);
		window = CreateWindowEx(0, ClassName, $"{Title} {Version}", style, CW_USEDEFAULT, CW_USEDEFAULT, rect.right - rect.left, rect.bottom - rect.top, 0, 0, instance, 0);
		StyleCaption();

		var mono = CreateFont(-Scale(12), 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, "Consolas");
		folderLabel = AddControl("STATIC", "GAME FOLDER", 0, 12, 84, 300, 16, textFont);
		pathBox = AddControl("EDIT", Game.Detect() ?? "", WS_TABSTOP | ES_AUTOHSCROLL, 20, 108, 504, 18, textFont);
		checkButton = AddControl("BUTTON", "Check", WS_TABSTOP | BS_OWNERDRAW, 540, 102, 88, 28, buttonFont, CheckId);
		statusLabel = AddControl("STATIC", "", 0, 12, 140, 616, 20, statusFont);
		infoLabel = AddControl("STATIC", "Only monsters the game itself tags as 'spider' are changed, and only their legs, fangs and hair are hidden. Nothing else in the game files is modified. 'Restore original' or Steam 'Verify integrity of game files' undoes it.", 0, 12, 162, 616, 36, textFont);
		hideButton = AddControl("BUTTON", "Hide spiders", WS_TABSTOP | BS_OWNERDRAW, 12, 206, 200, 36, buttonFont, HideId);
		restoreButton = AddControl("BUTTON", "Restore original", WS_TABSTOP | BS_OWNERDRAW, 220, 206, 200, 36, buttonFont, RestoreId);
		AddControl("BUTTON", "Copy log", WS_TABSTOP | BS_OWNERDRAW, 478, 206, 150, 36, buttonFont, CopyId);
		logBox = AddControl("EDIT", "", WS_TABSTOP | WS_VSCROLL | ES_MULTILINE | ES_AUTOVSCROLL | ES_READONLY, 14, 256, 612, 250, mono);
		SendMessage(logBox, EM_SETLIMITTEXT, 0, 0);
		SendMessage(logBox, EM_SETMARGINS, (nint)(EC_LEFTMARGIN | EC_RIGHTMARGIN), Scale(6) | (Scale(6) << 16));
		SetWindowTheme(logBox, "DarkMode_Explorer", null);
		ShowWindow(window, SW_SHOW);

		Log($"{Title} {Version}");
		if (GetText(pathBox).Length == 0)
		{
			Log("The Steam version of Path of Exile 2 was not found automatically. Paste the game folder into the box, then click 'Check'.");
			SetStatus(new("Game folder not found. Paste it into the box and click 'Check'.", false));
		}
		else
			Start("Check", Patcher.Check);

		while (GetMessage(out var message, 0, 0, 0) > 0)
		{
			if (IsDialogMessage(window, message) == 0)
			{
				TranslateMessage(message);
				DispatchMessage(message);
			}
		}
		return 0;
	}

	static void CreateResources()
	{
		backgroundBrush = CreateSolidBrush(BackgroundColor);
		panelBrush = CreateSolidBrush(PanelColor);
		buttonBrush = CreateSolidBrush(Rgb(34, 28, 21));
		primaryBrush = CreateSolidBrush(Rgb(56, 38, 20));
		pressedBrush = CreateSolidBrush(Rgb(18, 15, 12));
		borderBrush = CreateSolidBrush(Rgb(110, 90, 58));
		goldBrush = CreateSolidBrush(Rgb(175, 140, 80));
		edgeBrush = CreateSolidBrush(Rgb(46, 38, 28));
		textFont = CreateFont(-Scale(12), 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");
		statusFont = CreateFont(-Scale(13), 0, 0, 0, 600, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");
		titleFont = CreateFont(-Scale(26), 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 5, 0, "Palatino Linotype");
		buttonFont = CreateFont(-Scale(15), 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 5, 0, "Palatino Linotype");
	}

	static void StyleCaption()
	{
		int dark = 1;
		uint caption = BackgroundColor, text = TitleColor;
		DwmSetWindowAttribute(window, DWMWA_USE_IMMERSIVE_DARK_MODE, &dark, sizeof(int));
		DwmSetWindowAttribute(window, DWMWA_CAPTION_COLOR, &caption, sizeof(uint));
		DwmSetWindowAttribute(window, DWMWA_TEXT_COLOR, &text, sizeof(uint));
	}

	[UnmanagedCallersOnly]
	static nint WindowProc(nint handle, uint message, nint wParam, nint lParam)
	{
		try
		{
			switch (message)
			{
				case WM_COMMAND when ((wParam >> 16) & 0xFFFF) == 0:
					switch ((int)(wParam & 0xFFFF))
					{
						case CheckId:
							Start("Check", Patcher.Check);
							return 0;
						case HideId:
							Start("Hide spiders", Patcher.Hide);
							return 0;
						case RestoreId:
							Start("Restore original", Patcher.Restore);
							return 0;
						case CopyId:
							CopyLog();
							return 0;
					}
					break;
				case WM_PAINT:
					Paint(handle);
					return 0;
				case WM_DRAWITEM:
					DrawButton((DRAWITEMSTRUCT*)lParam);
					return 1;
				case WM_CTLCOLOREDIT:
				case WM_CTLCOLORSTATIC:
					return ColorControl(wParam, lParam);
				case WM_APP:
					while (pending.TryDequeue(out var action))
						action();
					return 0;
				case WM_DESTROY:
					PostQuitMessage(0);
					return 0;
			}
		}
		catch (Exception e)
		{
			Log($"UNEXPECTED ERROR: {e}");
		}
		return DefWindowProc(handle, message, wParam, lParam);
	}

	static void Paint(nint handle)
	{
		var dc = BeginPaint(handle, out var paint);
		SetBkMode(dc, TRANSPARENT);
		DrawLabel(dc, "ARACHNOPHOBIA MODE", titleFont, TitleColor, 12, Width, 34);
		DrawLabel(dc, $"for Path of Exile 2  -  version {Version}", textFont, MutedColor, 46, Width, 18);
		FillRect(dc, Box(80, 72, Width - 160, 1), borderBrush);
		DrawPanel(dc, Box(12, 102, 520, 28));
		DrawPanel(dc, Box(12, 254, 616, 254));
		EndPaint(handle, paint);
	}

	static void DrawLabel(nint dc, string text, nint font, uint color, int y, int width, int height)
	{
		var rect = Box(0, y, width, height);
		SelectObject(dc, font);
		SetTextColor(dc, color);
		DrawText(dc, text, -1, ref rect, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
	}

	static void DrawPanel(nint dc, RECT rect)
	{
		FillRect(dc, rect, panelBrush);
		FrameRect(dc, rect, borderBrush);
	}

	static void DrawButton(DRAWITEMSTRUCT* item)
	{
		var state = item->itemState;
		var disabled = (state & ODS_DISABLED) != 0;
		var primary = item->CtlID == HideId;
		var rect = item->rcItem;
		var inner = new RECT { left = rect.left + 2, top = rect.top + 2, right = rect.right - 2, bottom = rect.bottom - 2 };
		FillRect(item->hDC, rect, (state & ODS_SELECTED) != 0 ? pressedBrush : primary ? primaryBrush : buttonBrush);
		FrameRect(item->hDC, rect, disabled ? edgeBrush : primary ? goldBrush : borderBrush);
		FrameRect(item->hDC, inner, (state & ODS_FOCUS) != 0 && !disabled ? borderBrush : edgeBrush);
		SetBkMode(item->hDC, TRANSPARENT);
		SetTextColor(item->hDC, disabled ? DisabledColor : primary ? TitleColor : TextColor);
		SelectObject(item->hDC, buttonFont);
		DrawText(item->hDC, GetText(item->hwndItem), -1, ref rect, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
	}

	static nint ColorControl(nint dc, nint control)
	{
		var input = control == pathBox || control == logBox;
		SetTextColor(dc, control == statusLabel ? (statusOk ? OkColor : ErrorColor) : control == folderLabel || control == infoLabel ? MutedColor : TextColor);
		SetBkColor(dc, input ? PanelColor : BackgroundColor);
		return input ? panelBrush : backgroundBrush;
	}

	static void Start(string title, Func<string, Outcome> operation)
	{
		if (Interlocked.Exchange(ref busy, 1) == 1)
			return;
		SetEnabled(false);
		SetStatus(new("Working...", true));
		var folder = GetText(pathBox);
		Task.Run(() =>
		{
			Log("");
			Log($"=== {title} ({DateTime.Now:yyyy-MM-dd HH:mm:ss}) ===");
			var (status, error) = Execute(operation, folder);
			OnUiThread(() =>
			{
				SetStatus(status);
				SetEnabled(true);
				Volatile.Write(ref busy, 0);
				if (error is not null)
					MessageBox(window, error, Title, MB_ICONWARNING);
			});
		});
	}

	static void Log(string line)
	{
		lock (logLock)
			logText.Append(line).Append("\r\n");
		OnUiThread(() =>
		{
			var length = GetWindowTextLength(logBox);
			SendMessage(logBox, EM_SETSEL, length, length);
			fixed (char* text = line + "\r\n")
				SendMessage(logBox, EM_REPLACESEL, 0, (nint)text);
		});
	}

	static void OnUiThread(Action action)
	{
		pending.Enqueue(action);
		PostMessage(window, WM_APP, 0, 0);
	}

	static void CopyLog()
	{
		string report;
		lock (logLock)
			report = $"{Title} {Version}\r\nWindows: {Environment.OSVersion.VersionString}\r\nGame folder: {GetText(pathBox)}\r\n\r\n{logText}";
		if (SetClipboard(report))
			MessageBox(window, "The log was copied to the clipboard. Paste it into your bug report.", Title, MB_ICONINFORMATION);
		else
			MessageBox(window, "The clipboard could not be opened. Select the log text and press Ctrl+C instead.", Title, MB_ICONWARNING);
	}

	static bool SetClipboard(string text)
	{
		if (OpenClipboard(window) == 0)
			return false;
		try
		{
			EmptyClipboard();
			var memory = GlobalAlloc(GMEM_MOVEABLE, (nuint)((text.Length + 1) * sizeof(char)));
			if (memory == 0)
				return false;
			var target = (char*)GlobalLock(memory);
			text.CopyTo(new Span<char>(target, text.Length));
			target[text.Length] = '\0';
			GlobalUnlock(memory);
			if (SetClipboardData(CF_UNICODETEXT, memory) != 0)
				return true;
			GlobalFree(memory);
			return false;
		}
		finally
		{
			CloseClipboard();
		}
	}

	static nint AddControl(string className, string text, uint style, int x, int y, int width, int height, nint font, int id = 0)
	{
		var control = CreateWindowEx(0, className, text, WS_CHILD | WS_VISIBLE | style, Scale(x), Scale(y), Scale(width), Scale(height), window, id, GetModuleHandle(0), 0);
		SendMessage(control, WM_SETFONT, font, 1);
		return control;
	}

	static string GetText(nint control)
	{
		var length = GetWindowTextLength(control);
		var buffer = new char[length + 1];
		fixed (char* text = buffer)
			GetWindowText(control, text, buffer.Length);
		return new string(buffer, 0, length);
	}

	static void SetStatus(Outcome status)
	{
		statusOk = status.Ok;
		SetWindowText(statusLabel, status.Text);
		InvalidateRect(statusLabel, 0, 1);
	}

	static void SetEnabled(bool enabled)
	{
		foreach (var control in new[] { pathBox, checkButton, hideButton, restoreButton })
			EnableWindow(control, enabled ? 1 : 0);
	}

	static RECT Box(int x, int y, int width, int height) => new() { left = Scale(x), top = Scale(y), right = Scale(x + width), bottom = Scale(y + height) };

	static int Scale(int value) => (int)Math.Round(value * scale);
}
