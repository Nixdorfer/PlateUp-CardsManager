using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KitchenCardsManager;

internal static class BrowserHintsDisplay
{
	private struct ClientRect
	{
		internal int Left;

		internal int Top;

		internal int Right;

		internal int Bottom;
	}

	private static bool WindowsDpiAvailable = Environment.OSVersion.Platform == PlatformID.Win32NT;

	private static readonly uint ProcessId = (uint)Process.GetCurrentProcess().Id;

	private static IntPtr Window;

	private static float PixelScale = 1f;

	private static float NextRead;

	private static int RenderHeight;

	internal static float ReadPixelScale(float now, int renderHeight)
	{
		if (!WindowsDpiAvailable || (now < NextRead && renderHeight == RenderHeight))
		{
			return PixelScale;
		}
		NextRead = now + 0.5f;
		RenderHeight = renderHeight;
		try
		{
			IntPtr activeWindow = GetActiveWindow();
			if (activeWindow != IntPtr.Zero)
			{
				Window = activeWindow;
			}
			else
			{
				activeWindow = GetForegroundWindow();
				GetWindowThreadProcessId(activeWindow, out var processId);
				if (processId == ProcessId)
				{
					Window = activeWindow;
				}
			}
			if (Window != IntPtr.Zero)
			{
				uint dpiForWindow = GetDpiForWindow(Window);
				if (dpiForWindow != 0 && renderHeight > 0 && GetClientRect(Window, out var rect) && rect.Bottom > rect.Top)
				{
					PixelScale = ToRenderScale(dpiForWindow, renderHeight, rect.Bottom - rect.Top);
				}
			}
		}
		catch (DllNotFoundException)
		{
			WindowsDpiAvailable = false;
		}
		catch (EntryPointNotFoundException)
		{
			WindowsDpiAvailable = false;
		}
		return PixelScale;
	}

	internal static float ToRenderScale(float dpi, int renderHeight, int clientHeight)
	{
		if (float.IsNaN(dpi) || float.IsInfinity(dpi) || dpi <= 0f || renderHeight <= 0 || clientHeight <= 0)
		{
			return 1f;
		}
		return Math.Max(0.25f, Math.Min(8f, dpi / 96f * (float)renderHeight / (float)clientHeight));
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetActiveWindow();

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

	[DllImport("user32.dll")]
	private static extern uint GetDpiForWindow(IntPtr window);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetClientRect(IntPtr window, out ClientRect rect);
}
