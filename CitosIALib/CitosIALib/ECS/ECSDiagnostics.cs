using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using CitosIALib.Tools;

namespace CitosIALib.ECS
{
	public sealed class ECSDiagnostics
	{
		private readonly ConcurrentQueue<ProfileEntry> frameProfile;

		private const double SlowFrameThresholdMs = 450.0;
		private const double SlowSystemThresholdMs = 10;
		
		private Stopwatch frameWatch;

		public ECSDiagnostics()
		{
			frameProfile = new ConcurrentQueue<ProfileEntry>();
		}
		
		public void StartFrame()
		{
			frameWatch = Stopwatch.StartNew();
		}

		public void BeginFrame()
		{
			while (frameProfile.TryDequeue(out _))
			{
			}
		}

		public void ProfileSystem(string systemName, string phase, Action action)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();

			action();

			stopwatch.Stop();

			if (stopwatch.Elapsed.TotalMilliseconds >= SlowSystemThresholdMs)
			{
				frameProfile.Enqueue(new ProfileEntry()
				{
					Name = $"{systemName}.{phase}",
					TimeMs = stopwatch.Elapsed.TotalMilliseconds
				});
			}
		}

		public void EndFrame()
		{
			if (frameWatch == null)
			{
				return;
			}

			frameWatch.Stop();

			double frameTimeMs = frameWatch.Elapsed.TotalMilliseconds;

			if (frameTimeMs < SlowFrameThresholdMs)
			{
				return;
			}

			List<ProfileEntry> entries = new List<ProfileEntry>();

			while (frameProfile.TryDequeue(out ProfileEntry entry))
			{
				entries.Add(entry);
			}

			entries.Sort((a, b) => b.TimeMs.CompareTo(a.TimeMs));

			//Log.LogMessage("========== Slow Frame ==========");
			//Log.LogMessage($"Frame Time: {frameTimeMs:F2} ms");

			//for (int i = 0; i < entries.Count; i++)
			//{
			//	Log.LogMessage($"{entries[i].Name,-45} {entries[i].TimeMs:F3} ms");
			//}

			//Log.LogMessage("================================");
		}

		public sealed class ProfileEntry
		{
			public string Name;
			public double TimeMs;
		}
	}
}