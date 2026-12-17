namespace MGroup.MSolve.Discretization.Meshes.Unstructured
{
	using System.Collections.Generic;

	/// <summary>
	/// An <see cref="UnstructuredMesh"/> together with the groups defined on it. A group without a name is named by its tag.
	/// </summary>
	public sealed class GroupedUnstructuredMesh
	{
		public GroupedUnstructuredMesh(UnstructuredMesh mesh, IReadOnlyList<MeshGroup> groups)
		{
			Mesh = mesh;
			Groups = groups;
		}

		public UnstructuredMesh Mesh { get; }

		public IReadOnlyList<MeshGroup> Groups { get; }
	}
}
