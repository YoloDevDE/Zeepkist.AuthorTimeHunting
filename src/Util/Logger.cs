using System;
using AuthorTimeHunting.Enums;
using BepInEx.Logging;

namespace AuthorTimeHunting.Util;

/// <summary>Static front for the plugin's BepInEx log source. The Log Level setting decides what is written.</summary>
public static class Logger
{
	private static ManualLogSource _logSource;

	/// <summary>Info until the settings are read.</summary>
	private static AthLogLevel Level => Plugin.Instance?.MyConfig?.LogLevel.Value ?? AthLogLevel.Info;

	public static void Initialize(ManualLogSource logSource)
	{
		_logSource = logSource;
	}

	/// <summary>Written as info: BepInEx leaves its own debug level out of the log file by default.</summary>
	public static void LogDebug(string message)
	{
		Write(AthLogLevel.Debug, LogLevel.Info, $"[Debug] {message}");
	}

	public static void LogInfo(string message)
	{
		Write(AthLogLevel.Info, LogLevel.Info, message);
	}

	public static void LogWarning(string message)
	{
		Write(AthLogLevel.Warning, LogLevel.Warning, message);
	}

	public static void LogError(string message)
	{
		Write(AthLogLevel.Error, LogLevel.Error, message);
	}

	public static void LogError(Exception ex, string context = "")
	{
		if (string.IsNullOrEmpty(context))
		{
			LogError($"Exception: {ex.Message}\n{ex.StackTrace}");

			return;
		}

		LogError($"Exception in {context}: {ex.Message}\n{ex.StackTrace}");
	}

	/// <summary>For what ends a hunt or keeps it from starting.</summary>
	public static void LogFatal(string message)
	{
		Write(AthLogLevel.Fatal, LogLevel.Fatal, message);
	}

	private static void Write(AthLogLevel level, LogLevel written, string message)
	{
		if (level < Level)
		{
			return;
		}

		_logSource?.Log(written, message);
	}
}
