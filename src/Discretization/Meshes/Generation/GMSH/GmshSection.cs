namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System;
	using System.Collections.Generic;
	using System.Globalization;
	using System.IO;

	/// <summary>The lines between <c>$Name</c> and <c>$EndName</c>, read one after the other.</summary>
	internal sealed class GmshSection
	{
		private readonly string name;
		private readonly IReadOnlyList<string> lines;
		private int next;

		public GmshSection(string name, IReadOnlyList<string> lines)
		{
			this.name = name;
			this.lines = lines;
		}

		/// <summary>Returns a fresh reader positioned at the first line.</summary>
		public GmshSection Rewound() => new GmshSection(name, lines);

		public GmshLine NextLine()
		{
			if (next >= lines.Count)
			{
				throw new InvalidDataException($"Section ${name} ends too early.");
			}

			return new GmshLine(name, lines[next++]);
		}

		/// <summary>
		/// Throws if lines are left over, which means a count in the section is too small and data would be lost.
		/// </summary>
		public void ExpectEnd()
		{
			while (next < lines.Count)
			{
				if (!string.IsNullOrWhiteSpace(lines[next++]))
				{
					throw new InvalidDataException($"Section ${name} has more lines than its counts declare.");
				}
			}
		}
	}

	/// <summary>One line of a section, split into fields.</summary>
	internal sealed class GmshLine
	{
		private readonly string section;
		private readonly string[] fields;

		public GmshLine(string section, string text)
		{
			this.section = section;
			Text = text;
			fields = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
		}

		public string Text { get; }

		public string Word(int index) => index < fields.Length ? fields[index] : throw Malformed();

		public int Int(int index)
			=> int.TryParse(Word(index), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
				? value : throw Malformed();

		/// <summary>An integer that says how many things follow, so it cannot be negative.</summary>
		public int Size(int index)
		{
			int size = Int(index);
			return size >= 0 ? size : throw Malformed();
		}

		/// <summary>A finite real number.</summary>
		public double Double(int index)
			=> double.TryParse(Word(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
				&& double.IsFinite(value) ? value : throw Malformed();

		/// <summary>All integers from <paramref name="start"/> to the end of the line.</summary>
		public int[] Ints(int start) => Ints(start, fields.Length - start);

		public int[] Ints(int start, int count)
		{
			if (count < 0 || count > fields.Length - start)
			{
				throw Malformed();
			}

			var values = new int[count];
			for (var i = 0; i < count; ++i)
			{
				values[i] = Int(start + i);
			}

			return values;
		}

		private InvalidDataException Malformed() => new InvalidDataException($"Malformed line in ${section}: '{Text}'.");
	}
}
