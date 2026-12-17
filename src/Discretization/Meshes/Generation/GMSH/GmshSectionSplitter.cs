namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System.Collections.Generic;
	using System.IO;

	/// <summary>Splits the text of an MSH file into its sections. This part is the same in every version.</summary>
	internal static class GmshSectionSplitter
	{
		private const string SectionStart = "$";
		private const string SectionEnd = "$End";

		// Sections that are read, so a second one would be silently lost. Post-processing sections may repeat.
		private static readonly HashSet<string> uniqueSections =
			new HashSet<string> { "PhysicalNames", "Entities", "Nodes", "Elements" };

		public static IReadOnlyDictionary<string, GmshSection> Split(IReadOnlyList<string> lines)
		{
			var sections = new Dictionary<string, GmshSection>();
			for (var i = 0; i < lines.Count; ++i)
			{
				string header = lines[i].Trim();
				if (!header.StartsWith(SectionStart))
				{
					continue;
				}

				string name = header.Substring(SectionStart.Length);
				var body = new List<string>();
				for (++i; i < lines.Count && lines[i].Trim() != SectionEnd + name; ++i)
				{
					body.Add(lines[i]);
				}

				if (i == lines.Count)
				{
					throw new InvalidDataException($"Section ${name} has no $End{name}.");
				}

				if (sections.ContainsKey(name) && uniqueSections.Contains(name))
				{
					throw new InvalidDataException($"The file has two ${name} sections.");
				}

				sections[name] = new GmshSection(name, body);
			}

			return sections;
		}
	}
}
