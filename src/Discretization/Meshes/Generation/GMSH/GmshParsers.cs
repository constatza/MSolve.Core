namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System;
	using System.Collections.Generic;
	using System.IO;

	/// <summary>Chooses the parser from the <c>$MeshFormat</c> section.</summary>
	internal static class GmshParsers
	{
		private const string AsciiFileType = "0";

		// Exact versions: minor versions can change the layout (4.1 is not compatible with 4.0).
		private static readonly IReadOnlyDictionary<string, IGmshParser> parsers =
			new Dictionary<string, IGmshParser>
			{
				{ "2.2", new Msh22Parser() },
				{ "4.1", new Msh41Parser() },
			};

		public static IGmshParser For(IReadOnlyDictionary<string, GmshSection> sections)
		{
			GmshLine format = sections.Required("MeshFormat").NextLine();
			string version = format.Word(0);
			if (format.Word(1) != AsciiFileType)
			{
				throw new NotSupportedException("The mesh file is binary. Only ASCII MSH files can be read.");
			}

			return parsers.TryGetValue(version, out IGmshParser parser)
				? parser
				: throw new NotSupportedException(
					$"MSH format {version} cannot be read. Supported versions: {string.Join(", ", parsers.Keys)}.");
		}

		/// <summary>Returns a fresh reader of a section that must exist.</summary>
		public static GmshSection Required(this IReadOnlyDictionary<string, GmshSection> sections, string name)
			=> sections.TryGetValue(name, out GmshSection section)
				? section.Rewound()
				: throw new InvalidDataException($"Missing ${name} section.");
	}
}
