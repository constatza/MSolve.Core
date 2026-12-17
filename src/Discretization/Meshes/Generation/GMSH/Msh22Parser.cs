namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System;
	using System.Collections.Generic;

	/// <summary>
	/// Format 2.2: flat lists of nodes and cells, each cell carrying its own physical tag. See <see cref="Msh41Parser"/>
	/// for how format 4.1 differs.
	/// </summary>
	internal sealed class Msh22Parser : IGmshParser
	{
		private const int TypeField = 1;
		private const int TagCountField = 2;
		private const int FirstTagField = 3;

		public GmshRawMesh Parse(IReadOnlyDictionary<string, GmshSection> sections)
		{
			var mesh = new GmshRawMesh();

			GmshSection nodes = sections.Required("Nodes");
			for (int i = nodes.NextLine().Size(0); i > 0; --i)
			{
				GmshLine line = nodes.NextLine();
				mesh.Nodes.Add(new GmshRawNode(line.Int(0), line.Double(1), line.Double(2), line.Double(3)));
			}

			nodes.ExpectEnd();

			GmshSection cells = sections.Required("Elements");
			for (int i = cells.NextLine().Size(0); i > 0; --i)
			{
				GmshLine line = cells.NextLine();
				int tagCount = line.Size(TagCountField);
				int[] tags = line.Ints(FirstTagField, tagCount);

				// The first tag is the physical group; 0 means none.
				int[] physical = tagCount > 0 && tags[0] != 0 ? new[] { Math.Abs(tags[0]) } : Array.Empty<int>();
				mesh.Cells.Add(new GmshRawCell(line.Int(TypeField), physical, line.Ints(FirstTagField + tagCount)));
			}

			cells.ExpectEnd();
			return mesh;
		}
	}
}
