using System;
using System.Diagnostics;
using CitosIALib;
using CitosIALib.Base;

public class Program
{
	static void Main(string[] args)
	{
		Simulation simulation;

		simulation = new Simulation(12345);
		simulation.Init();

		Stopwatch stopwatch;
		stopwatch = new Stopwatch();
		stopwatch.Start();

		float lastTime;
		lastTime = (float)stopwatch.Elapsed.TotalSeconds;

		while (true)
		{
			float currentTime;
			currentTime = (float)stopwatch.Elapsed.TotalSeconds;

			float deltaTime;
			deltaTime = currentTime - lastTime;
			lastTime = currentTime;

			simulation.Update(deltaTime);
		}
	}
}