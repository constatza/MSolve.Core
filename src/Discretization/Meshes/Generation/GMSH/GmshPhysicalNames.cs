namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System.Collections.Generic;
	using System.IO;

	/// <summary>The <c>$PhysicalNames</c> section, which is the same in every version.</summary>
	internal static class GmshPhysicalNames
	{
		private const char Quote = '"';

		public static IReadOnlyDictionary<(int dimension, int tag), string> Read(
			IReadOnlyDictionary<string, GmshSection> sections)
		{
			var names = new SortedDictionary<(int, int), string>();
			if (!sections.ContainsKey("PhysicalNames"))
			{
				return names;
			}

			GmshSection section = sections.Required("PhysicalNames");
			for (int i = section.NextLine().Size(0); i > 0; --i)
			{
				GmshLine line = section.NextLine();
				int start = line.Text.IndexOf(Quote) + 1;
				int end = line.Text.LastIndexOf(Quote);
				if (start == 0 || end < start)
				{
					throw new InvalidDataException($"Physical name without quotes: '{line.Text}'.");
				}

				names[(line.Int(0), line.Int(1))] = line.Text.Substring(start, end - start);
			}

			section.ExpectEnd();
			return names;
		}
	}
}
