using System;
using System.IO;

namespace CitosIALib.Tools
{
	public static class Log
	{
		public delegate void LogHandler(string message, ConsoleColor color = ConsoleColor.White);

		private static StreamWriter writer;

		static Log()
		{
			Directory.CreateDirectory("Logs");

			string fileName = $"{DateTime.UtcNow:yyyy-MM-dd_HH-mm-ss}.log";
			string path = Path.Combine("Logs", fileName);

			writer = new StreamWriter(path);
			writer.AutoFlush = true;
		}

		public static LogHandler LogMessage = (message, color) =>
		{
			ConsoleColor originalColor = Console.ForegroundColor;
			Console.ForegroundColor = color;
			string format = $"{DateTime.UtcNow.TimeOfDay}: {message}";
			Console.WriteLine(format);
			writer.WriteLine(format);
			Console.ForegroundColor = originalColor;
			OnLog?.Invoke(message, color);
		};

		public static event LogHandler OnLog;

		public static void Shutdown()
		{
			writer?.Close();
			writer?.Dispose();
		}
	}
}