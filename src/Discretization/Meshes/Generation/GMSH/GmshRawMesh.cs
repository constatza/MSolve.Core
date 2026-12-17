namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System.Collections.Generic;

	/// <summary>
	/// What a version-specific parser extracts from a file, still using the file's tags and node order.
	/// </summary>
	internal sealed class GmshRawMesh
	{
		public List<GmshRawNode> Nodes { get; } = new List<GmshRawNode>();

		public List<GmshRawCell> Cells { get; } = new List<GmshRawCell>();
	}

	internal sealed class GmshRawNode
	{
		public GmshRawNode(int tag, double x, double y, double z)
		{
			Tag = tag;
			X = x;
			Y = y;
			Z = z;
		}

		public int Tag { get; }

		public double X { get; }

		public double Y { get; }

		public double Z { get; }
	}

	internal sealed class GmshRawCell
	{
		public GmshRawCell(int typeCode, IReadOnlyList<int> physicalTags, int[] nodeTags)
		{
			TypeCode = typeCode;
			PhysicalTags = physicalTags;
			NodeTags = nodeTags;
		}

		public int TypeCode { get; }

		public IReadOnlyList<int> PhysicalTags { get; }

		public int[] NodeTags { get; }
	}
}
