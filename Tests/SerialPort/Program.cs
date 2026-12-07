using System;
using System.IO;
using System.IO.Ports;
using System.Text;

// Serial ports without needing a device: defaults, property validation, GetPortNames shape,
// and opening a port that does not exist. Nothing that differs from machine to machine is printed
// (no real port names or counts).
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal static class Program
{
	private static void Main()
	{
		Defaults();
		Validation();
		PortNames();
		OpenMissing();
		Console.WriteLine("done");
	}

	private static void Defaults()
	{
		Console.WriteLine("-- defaults");
		using var port = new SerialPort();
		Console.WriteLine("PortName=" + port.PortName);
		Console.WriteLine("BaudRate=" + port.BaudRate);
		Console.WriteLine("DataBits=" + port.DataBits);
		Console.WriteLine("Parity=" + port.Parity);
		Console.WriteLine("StopBits=" + port.StopBits);
		Console.WriteLine("Handshake=" + port.Handshake);
		Console.WriteLine("ReadTimeout=" + port.ReadTimeout);
		Console.WriteLine("WriteTimeout=" + port.WriteTimeout);
		Console.WriteLine("ReadBufferSize=" + port.ReadBufferSize);
		Console.WriteLine("WriteBufferSize=" + port.WriteBufferSize);
		Console.WriteLine("DtrEnable=" + port.DtrEnable);
		Console.WriteLine("RtsEnable=" + port.RtsEnable);
		Console.WriteLine("DiscardNull=" + port.DiscardNull);
		Console.WriteLine("ParityReplace=" + port.ParityReplace);
		Console.WriteLine("NewLine=" + port.NewLine.Replace("\n", "\\n").Replace("\r", "\\r"));
		Console.WriteLine("IsOpen=" + port.IsOpen);
		Console.WriteLine("Encoding=" + port.Encoding.WebName);
	}

	private static void Validation()
	{
		Console.WriteLine("-- validation");
		using var port = new SerialPort();
		Report("Baud0", () => port.BaudRate = 0);
		Report("Data3", () => port.DataBits = 3);
		Report("Data9", () => port.DataBits = 9);
		Report("StopNone", () => port.StopBits = StopBits.None);
		Report("ReadTo", () => port.ReadTimeout = -2);
		Report("EmptyName", () => port.PortName = "");
		Report("NullName", () => port.PortName = null!);
		Report("BytesToReadClosed", () => { int n = port.BytesToRead; Console.WriteLine(n); });
		Report("BaseStreamClosed", () => { Stream s = port.BaseStream; Console.WriteLine(s != null); });
		Report("WriteClosed", () => port.Write("x"));

		port.BaudRate = 115200;
		port.PortName = "COM2";
		Console.WriteLine("setWhileClosed BaudRate=" + port.BaudRate + " PortName=" + port.PortName);
	}

	private static void PortNames()
	{
		Console.WriteLine("-- port names");
		string[] names = SerialPort.GetPortNames();
		bool ok = names != null;
		bool allGood = ok;
		if (ok)
		{
			for (int i = 0; i != names!.Length; ++i)
			{
				if (names[i] == null || names[i].Length == 0)
				{
					allGood = false;
					break;
				}
				for (int j = 0; j != i; ++j)
				{
					if (names[j] == names[i])
					{
						allGood = false;
						break;
					}
				}
				if (!allGood) break;
			}
		}
		Console.WriteLine("GetPortNames ok=" + ok + " allNonEmptyUnique=" + allGood);
	}

	private static void OpenMissing()
	{
		Console.WriteLine("-- open missing");
		Report("OpenBad", () =>
		{
			using var port = new SerialPort("IL2X_NO_SUCH_PORT");
			port.Open();
		});
		Report("OpenCOM199", () =>
		{
			using var port = new SerialPort("COM199");
			port.Open();
		});
	}

	private static void Report(string label, Action action)
	{
		Console.Write(label);
		Console.Write("=");
		try
		{
			action();
			Console.WriteLine("ok");
		}
		catch (Exception error)
		{
			Console.WriteLine(error.GetType().Name);
		}
	}
}
