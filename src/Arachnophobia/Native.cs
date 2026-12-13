using System.Runtime.InteropServices;

namespace Arachnophobia;

static unsafe partial class Native
{
	public const uint WS_OVERLAPPED = 0x00000000, WS_CAPTION = 0x00C00000, WS_SYSMENU = 0x00080000, WS_MINIMIZEBOX = 0x00020000;
	public const uint WS_CHILD = 0x40000000, WS_VISIBLE = 0x10000000, WS_TABSTOP = 0x00010000, WS_VSCROLL = 0x00200000;
	public const uint ES_MULTILINE = 0x0004, ES_AUTOVSCROLL = 0x0040, ES_AUTOHSCROLL = 0x0080, ES_READONLY = 0x0800;
	public const uint BS_OWNERDRAW = 0x000B, EC_LEFTMARGIN = 1, EC_RIGHTMARGIN = 2;
	public const uint WM_DESTROY = 0x0002, WM_PAINT = 0x000F, WM_SETFONT = 0x0030, WM_DRAWITEM = 0x002B, WM_COMMAND = 0x0111;
	public const uint WM_CTLCOLOREDIT = 0x0133, WM_CTLCOLORSTATIC = 0x0138, WM_APP = 0x8000;
	public const uint EM_SETSEL = 0x00B1, EM_REPLACESEL = 0x00C2, EM_SETLIMITTEXT = 0x00C5, EM_SETMARGINS = 0x00D3;
	public const uint MB_ICONWARNING = 0x30, MB_ICONINFORMATION = 0x40;
	public const uint CF_UNICODETEXT = 13, GMEM_MOVEABLE = 0x0002;
	public const uint ODS_SELECTED = 0x0001, ODS_DISABLED = 0x0004, ODS_FOCUS = 0x0010;
	public const uint DT_CENTER = 0x0001, DT_VCENTER = 0x0004, DT_SINGLELINE = 0x0020;
	public const int CW_USEDEFAULT = unchecked((int)0x80000000), SW_SHOW = 5, IDC_ARROW = 32512, TRANSPARENT = 1;
	public const uint TH32CS_SNAPPROCESS = 0x00000002;
	public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20, DWMWA_CAPTION_COLOR = 35, DWMWA_TEXT_COLOR = 36;

	[StructLayout(LayoutKind.Sequential)]
	public struct WNDCLASSEXW
	{
		public uint cbSize;
		public uint style;
		public delegate* unmanaged<nint, uint, nint, nint, nint> lpfnWndProc;
		public int cbClsExtra;
		public int cbWndExtra;
		public nint hInstance;
		public nint hIcon;
		public nint hCursor;
		public nint hbrBackground;
		public char* lpszMenuName;
		public char* lpszClassName;
		public nint hIconSm;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct MSG
	{
		public nint hwnd;
		public uint message;
		public nint wParam;
		public nint lParam;
		public uint time;
		public int x;
		public int y;
		public uint lPrivate;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct RECT
	{
		public int left;
		public int top;
		public int right;
		public int bottom;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct PAINTSTRUCT
	{
		public nint hdc;
		public int fErase;
		public RECT rcPaint;
		public int fRestore;
		public int fIncUpdate;
		public fixed byte rgbReserved[32];
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct DRAWITEMSTRUCT
	{
		public uint CtlType;
		public uint CtlID;
		public uint itemID;
		public uint itemAction;
		public uint itemState;
		public nint hwndItem;
		public nint hDC;
		public RECT rcItem;
		public nuint itemData;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct PROCESSENTRY32W
	{
		public uint dwSize;
		public uint cntUsage;
		public uint th32ProcessID;
		public nuint th32DefaultHeapID;
		public uint th32ModuleID;
		public uint cntThreads;
		public uint th32ParentProcessID;
		public int pcPriClassBase;
		public uint dwFlags;
		public fixed char szExeFile[260];
	}

	public static uint Rgb(byte r, byte g, byte b) => r | ((uint)g << 8) | ((uint)b << 16);

	[LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW")]
	public static partial nint GetModuleHandle(nint name);

	[LibraryImport("kernel32.dll", SetLastError = true)]
	public static partial nint CreateToolhelp32Snapshot(uint flags, uint processId);

	[LibraryImport("kernel32.dll", EntryPoint = "Process32FirstW")]
	public static partial int Process32First(nint snapshot, ref PROCESSENTRY32W entry);

	[LibraryImport("kernel32.dll", EntryPoint = "Process32NextW")]
	public static partial int Process32Next(nint snapshot, ref PROCESSENTRY32W entry);

	[LibraryImport("kernel32.dll")]
	public static partial int CloseHandle(nint handle);

	[LibraryImport("kernel32.dll")]
	public static partial nint GlobalAlloc(uint flags, nuint bytes);

	[LibraryImport("kernel32.dll")]
	public static partial nint GlobalLock(nint memory);

	[LibraryImport("kernel32.dll")]
	public static partial int GlobalUnlock(nint memory);

	[LibraryImport("kernel32.dll")]
	public static partial nint GlobalFree(nint memory);

	[LibraryImport("user32.dll", EntryPoint = "RegisterClassExW")]
	public static partial ushort RegisterClassEx(in WNDCLASSEXW windowClass);

	[LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
	public static partial nint CreateWindowEx(uint exStyle, string className, string? windowName, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

	[LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")]
	public static partial nint DefWindowProc(nint window, uint message, nint wParam, nint lParam);

	[LibraryImport("user32.dll", EntryPoint = "GetMessageW")]
	public static partial int GetMessage(out MSG message, nint window, uint min, uint max);

	[LibraryImport("user32.dll", EntryPoint = "IsDialogMessageW")]
	public static partial int IsDialogMessage(nint window, in MSG message);

	[LibraryImport("user32.dll")]
	public static partial int TranslateMessage(in MSG message);

	[LibraryImport("user32.dll", EntryPoint = "DispatchMessageW")]
	public static partial nint DispatchMessage(in MSG message);

	[LibraryImport("user32.dll")]
	public static partial void PostQuitMessage(int exitCode);

	[LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
	public static partial int PostMessage(nint window, uint message, nint wParam, nint lParam);

	[LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
	public static partial nint SendMessage(nint window, uint message, nint wParam, nint lParam);

	[LibraryImport("user32.dll", EntryPoint = "SetWindowTextW", StringMarshalling = StringMarshalling.Utf16)]
	public static partial int SetWindowText(nint window, string text);

	[LibraryImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
	public static partial int GetWindowTextLength(nint window);

	[LibraryImport("user32.dll", EntryPoint = "GetWindowTextW")]
	public static partial int GetWindowText(nint window, char* buffer, int maxCount);

	[LibraryImport("user32.dll")]
	public static partial int EnableWindow(nint window, int enable);

	[LibraryImport("user32.dll")]
	public static partial int ShowWindow(nint window, int command);

	[LibraryImport("user32.dll")]
	public static partial int InvalidateRect(nint window, nint rect, int erase);

	[LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
	public static partial int MessageBox(nint window, string text, string caption, uint type);

	[LibraryImport("user32.dll", EntryPoint = "LoadCursorW")]
	public static partial nint LoadCursor(nint instance, nint name);

	[LibraryImport("user32.dll")]
	public static partial uint GetDpiForSystem();

	[LibraryImport("user32.dll", EntryPoint = "AdjustWindowRectEx")]
	public static partial int AdjustWindowRectEx(ref RECT rect, uint style, int menu, uint exStyle);

	[LibraryImport("user32.dll")]
	public static partial nint BeginPaint(nint window, out PAINTSTRUCT paint);

	[LibraryImport("user32.dll")]
	public static partial int EndPaint(nint window, in PAINTSTRUCT paint);

	[LibraryImport("user32.dll")]
	public static partial int FillRect(nint dc, in RECT rect, nint brush);

	[LibraryImport("user32.dll")]
	public static partial int FrameRect(nint dc, in RECT rect, nint brush);

	[LibraryImport("user32.dll", EntryPoint = "DrawTextW", StringMarshalling = StringMarshalling.Utf16)]
	public static partial int DrawText(nint dc, string text, int length, ref RECT rect, uint format);

	[LibraryImport("user32.dll")]
	public static partial int OpenClipboard(nint window);

	[LibraryImport("user32.dll")]
	public static partial int EmptyClipboard();

	[LibraryImport("user32.dll")]
	public static partial nint SetClipboardData(uint format, nint memory);

	[LibraryImport("user32.dll")]
	public static partial int CloseClipboard();

	[LibraryImport("gdi32.dll", EntryPoint = "CreateFontW", StringMarshalling = StringMarshalling.Utf16)]
	public static partial nint CreateFont(int height, int width, int escapement, int orientation, int weight, uint italic, uint underline, uint strikeOut,
		uint charSet, uint outPrecision, uint clipPrecision, uint quality, uint pitchAndFamily, string faceName);

	[LibraryImport("gdi32.dll")]
	public static partial nint CreateSolidBrush(uint color);

	[LibraryImport("gdi32.dll")]
	public static partial uint SetTextColor(nint dc, uint color);

	[LibraryImport("gdi32.dll")]
	public static partial uint SetBkColor(nint dc, uint color);

	[LibraryImport("gdi32.dll")]
	public static partial int SetBkMode(nint dc, int mode);

	[LibraryImport("gdi32.dll")]
	public static partial nint SelectObject(nint dc, nint gdiObject);

	[LibraryImport("uxtheme.dll", StringMarshalling = StringMarshalling.Utf16)]
	public static partial int SetWindowTheme(nint window, string? subAppName, string? subIdList);

	[LibraryImport("dwmapi.dll")]
	public static partial int DwmSetWindowAttribute(nint window, int attribute, void* value, int size);
}
