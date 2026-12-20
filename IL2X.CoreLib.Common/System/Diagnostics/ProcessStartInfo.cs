using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace System.Diagnostics
{
	/// <summary>How the window of a process started through the shell is shown.</summary>
	public enum ProcessWindowStyle
	{
		Normal,
		Hidden,
		Minimized,
		Maximized
	}

	/// <summary>
	/// What <see cref="Process.Start(ProcessStartInfo)"/> starts and how.
	///
	/// Deviations from .NET: the standard input and output of the process are those of this program; the
	/// members that redirect them (RedirectStandardOutput and the others) are missing, and so are those for
	/// the environment, the user and the error dialog of the shell. The process gets the environment of
	/// this program.
	/// </summary>
	public sealed class ProcessStartInfo
	{
		private string? fileName;
		private string? arguments;
		private string? workingDirectory;
		private string? verb;
		private Collection<string>? argumentList;
		private ProcessWindowStyle windowStyle;

		public ProcessStartInfo()
		{
		}

		public ProcessStartInfo(string fileName)
		{
			this.fileName = fileName;
		}

		public ProcessStartInfo(string fileName, string? arguments)
		{
			this.fileName = fileName;
			this.arguments = arguments;
		}

		public ProcessStartInfo(string fileName, IEnumerable<string> arguments)
		{
			if (fileName == null) throw new ArgumentNullException("fileName");
			if (arguments == null) throw new ArgumentNullException("arguments");

			this.fileName = fileName;
			argumentList = new Collection<string>();
			foreach (string argument in arguments) argumentList.Add(argument);
		}

		/// <summary>The program, or with <see cref="UseShellExecute"/> anything the shell can open: a document, a link.</summary>
		public string FileName
		{
			get => fileName ?? "";
			set => fileName = value;
		}

		/// <summary>The arguments as one text, written like on a command line. Not together with <see cref="ArgumentList"/>.</summary>
		public string Arguments
		{
			get => arguments ?? "";
			set => arguments = value;
		}

		/// <summary>The arguments one by one, each as the process gets it. Not together with <see cref="Arguments"/>.</summary>
		public Collection<string> ArgumentList => argumentList ??= new Collection<string>();

		internal bool HasArgumentList => argumentList != null && argumentList.Count > 0;

		/// <summary>No console window for a console program (Windows, without <see cref="UseShellExecute"/>).</summary>
		public bool CreateNoWindow { get; set; }

		/// <summary>
		/// Let the shell of the system start it. Then <see cref="FileName"/> may be a document or a link, which
		/// the program for it opens. False unless set, like in .NET.
		/// </summary>
		public bool UseShellExecute { get; set; }

		/// <summary>The directory the process starts in; the one of this program when empty.</summary>
		public string WorkingDirectory
		{
			get => workingDirectory ?? "";
			set => workingDirectory = value;
		}

		/// <summary>What the shell does with the file ("open", "print", ...); its default when empty. Windows, with <see cref="UseShellExecute"/>.</summary>
		public string Verb
		{
			get => verb ?? "";
			set => verb = value;
		}

		/// <summary>How the window is shown. Windows, with <see cref="UseShellExecute"/>.</summary>
		public ProcessWindowStyle WindowStyle
		{
			get => windowStyle;
			set
			{
				// .NET throws InvalidEnumArgumentException, which is an ArgumentException
				if (value < ProcessWindowStyle.Normal || value > ProcessWindowStyle.Maximized) throw new ArgumentException("The value of argument 'value' (" + ((int)value).ToString() + ") is invalid for Enum type 'ProcessWindowStyle'.", "value");
				windowStyle = value;
			}
		}

		// ---- the forms the systems want the arguments in ----

		/// <summary>
		/// The arguments as the one text Windows passes to a process: <see cref="Arguments"/> as it is, or the
		/// elements of <see cref="ArgumentList"/> written so that the C runtime of the process reads them back.
		/// </summary>
		internal void AppendArgumentsTo(StringBuilder builder)
		{
			if (HasArgumentList)
			{
				foreach (string argument in argumentList!) AppendArgument(builder, argument);
			}
			else if (!string.IsNullOrEmpty(arguments))
			{
				if (builder.Length > 0) builder.Append(' ');
				builder.Append(arguments);
			}
		}

		// The rules of the C runtime of Windows: a backslash stands for itself unless quotes follow; 2n
		// backslashes and a quote are n backslashes and the end of the quoted part; 2n + 1 backslashes and a
		// quote are n backslashes and a quote.
		private static void AppendArgument(StringBuilder builder, string argument)
		{
			if (builder.Length != 0) builder.Append(' ');

			bool plain = argument.Length != 0;
			for (int i = 0; i < argument.Length && plain; i++)
			{
				if (char.IsWhiteSpace(argument[i]) || argument[i] == '"') plain = false;
			}

			if (plain)
			{
				builder.Append(argument);
				return;
			}

			builder.Append('"');
			int index = 0;
			while (index < argument.Length)
			{
				char c = argument[index++];
				if (c == '\\')
				{
					int backslashes = 1;
					while (index < argument.Length && argument[index] == '\\')
					{
						index++;
						backslashes++;
					}

					if (index == argument.Length)
					{
						// before the closing quote: all of them doubled
						builder.Append('\\', backslashes * 2);
					}
					else if (argument[index] == '"')
					{
						builder.Append('\\', backslashes * 2 + 1);
						builder.Append('"');
						index++;
					}
					else
					{
						builder.Append('\\', backslashes);
					}
				}
				else if (c == '"')
				{
					builder.Append('\\');
					builder.Append('"');
				}
				else
				{
					builder.Append(c);
				}
			}
			builder.Append('"');
		}

		/// <summary>
		/// The arguments one by one, as POSIX passes them: the elements of <see cref="ArgumentList"/>, or
		/// <see cref="Arguments"/> taken apart by the rules Windows programs read a command line with, like .NET.
		/// </summary>
		internal void AddArgumentsTo(List<string> list)
		{
			if (HasArgumentList)
			{
				foreach (string argument in argumentList!) list.Add(argument);
				return;
			}

			string text = arguments ?? "";
			var current = new StringBuilder();
			int i = 0;
			while (i < text.Length)
			{
				while (i < text.Length && (text[i] == ' ' || text[i] == '\t')) i++;
				if (i == text.Length) break;

				current.Clear();
				bool inQuotes = false;
				while (i < text.Length)
				{
					char c = text[i];
					if (!inQuotes && (c == ' ' || c == '\t')) break;

					if (c == '\\')
					{
						int backslashes = 0;
						while (i < text.Length && text[i] == '\\')
						{
							i++;
							backslashes++;
						}

						if (i < text.Length && text[i] == '"')
						{
							current.Append('\\', backslashes / 2);
							if (backslashes % 2 == 1)
							{
								// a quote that is part of the argument
								current.Append('"');
								i++;
							}
						}
						else
						{
							current.Append('\\', backslashes);
						}
					}
					else if (c == '"')
					{
						// two quotes inside a quoted part are one quote
						if (inQuotes && i + 1 < text.Length && text[i + 1] == '"')
						{
							current.Append('"');
							i++;
						}
						else
						{
							inQuotes = !inQuotes;
						}
						i++;
					}
					else
					{
						current.Append(c);
						i++;
					}
				}

				list.Add(current.ToString());
			}
		}
	}
}
