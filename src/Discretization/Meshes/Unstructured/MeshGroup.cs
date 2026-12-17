namespace MGroup.MSolve.Discretization.Meshes.Unstructured
{
	using System.Collections.Generic;

	/// <summary>
	/// A named part of a mesh. Node and element ids are those of the <see cref="UnstructuredMesh"/> it belongs to.
	/// </summary>
	public abstract class MeshGroup
	{
		private protected MeshGroup(string name)
		{
			Name = name;
		}

		public string Name { get; }
	}

	/// <summary>A group of single nodes.</summary>
	public sealed class NodeGroup : MeshGroup
	{
		public NodeGroup(string name, IReadOnlyList<int> nodeIds)
			: base(name)
		{
			NodeIds = nodeIds;
		}

		public IReadOnlyList<int> NodeIds { get; }
	}

	/// <summary>A group of element edges, e.g. a loaded boundary of a 2D mesh.</summary>
	public sealed class EdgeGroup : MeshGroup
	{
		public EdgeGroup(string name, IReadOnlyList<MeshEdge> edges)
			: base(name)
		{
			Edges = edges;
		}

		public IReadOnlyList<MeshEdge> Edges { get; }
	}

	/// <summary>A group of elements.</summary>
	public sealed class ElementGroup : MeshGroup
	{
		public ElementGroup(string name, IReadOnlyList<int> elementIds)
			: base(name)
		{
			ElementIds = elementIds;
		}

		public IReadOnlyList<int> ElementIds { get; }
	}

	/// <summary>An edge with its nodes in MSolve order: the middle node of a quadratic edge is second.</summary>
	public sealed class MeshEdge
	{
		public MeshEdge(CellType cellType, IReadOnlyList<int> nodeIds)
		{
			CellType = cellType;
			NodeIds = nodeIds;
		}

		public CellType CellType { get; }

		public IReadOnlyList<int> NodeIds { get; }
	}
}
