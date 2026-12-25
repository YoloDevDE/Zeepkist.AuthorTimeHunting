using System;
using BepInEx.Logging;

namespace AuthorTimeHunting.Util;

/// <summary>
///     Static front for the plugin's BepInEx log source. Warnings and errors are always written, the rest only with
///     Debug Logs on.
/// </summary>
public static class Logger
{
	private static ManualLogSource _logSource;

	private static bool Verbose => Plugin.Instance?.MyConfig?.DebugLogs.Value == true;

	public static void Initialize(ManualLogSource logSource)
	{
		_logSource = logSource;
	}

	public static void LogDebug(string message)
	{
		if (!Verbose)
		{
			return;
		}

		_logSource?.LogDebug(message);
	}

	public static void LogInfo(string message)
	{
		if (!Verbose)
		{
			return;
		}

		_logSource?.LogInfo(message);
	}

	public static void LogWarning(string message)
	{
		_logSource?.LogWarning(message);
	}

	public static void LogError(string message)
	{
		_logSource?.LogError(message);
	}

	public static void LogError(Exception ex, string context = "")
	{
		if (string.IsNullOrEmpty(context))
		{
			_logSource?.LogError($"Exception: {ex.Message}\n{ex.StackTrace}");

			return;
		}

		_logSource?.LogError($"Exception in {context}: {ex.Message}\n{ex.StackTrace}");
	}
}
