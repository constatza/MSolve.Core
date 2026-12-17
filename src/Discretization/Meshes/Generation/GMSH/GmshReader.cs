namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System;
	using System.Collections.Generic;
	using System.IO;

	using MGroup.MSolve.Discretization.Meshes.Unstructured;

	/// <summary>
	/// Creates meshes by reading ASCII GMSH output files (.msh) of format 2.2 or 4.1. Elements are the 2D cells;
	/// point and line cells are only used by physical groups. Other cells, such as volumes, are rejected. A physical
	/// group without a name is named by its tag. The cells of a mesh that lies in a plane parallel to x-y are made
	/// counterclockwise; a surface in space keeps the orientation of the file.
	/// <para>
	/// The formats differ for a negated physical group, such as <c>Physical Curve("c") = {-2}</c>. Gmsh writes its cells
	/// reversed in format 2.2, but in format 4.1 leaves them oriented as the geometry. The reader follows the file, so
	/// edge direction and the normal of a surface in space depend on the format for such a group.
	/// </para>
	/// </summary>
	public class GmshReader : IDisposable
	{
		private readonly int dimension;
		private readonly StreamReader reader;
		private GroupedUnstructuredMesh result;

		/// <summary>
		/// Opens the .msh file but doesn't read it.
		/// </summary>
		/// <param name="dimension">2 to keep only x and y of each node, 3 to keep x, y and z.</param>
		/// <param name="mshFilePath">
		/// The absolute path of the .msh file where GMSH has written the mesh data. The .msh file will not be modified.
		/// </param>
		/// <exception cref="ArgumentOutOfRangeException">The dimension is neither 2 nor 3.</exception>
		public GmshReader(int dimension, string mshFilePath)
		{
			if (dimension != 2 && dimension != 3)
			{
				throw new ArgumentOutOfRangeException(nameof(dimension), dimension, "A mesh has 2 or 3 coordinates.");
			}

			reader = new StreamReader(mshFilePath);
			this.dimension = dimension;
		}

		/// <summary>
		/// Reads the whole .msh file and converts it to MSolve mesh data.
		/// </summary>
		public UnstructuredMesh CreateMesh() => ReadGroupedMesh().Mesh;

		/// <summary>
		/// Reads the whole .msh file and converts it to MSolve mesh data, keeping its named physical groups.
		/// </summary>
		/// <exception cref="InvalidDataException">The file is malformed.</exception>
		/// <exception cref="NotSupportedException">The file uses a format or cell type that cannot be read.</exception>
		public GroupedUnstructuredMesh ReadGroupedMesh() => result ?? (result = Parse());

		public void Dispose() => reader.Dispose();

		private GroupedUnstructuredMesh Parse()
		{
			var lines = new List<string>();
			for (string line = reader.ReadLine(); line != null; line = reader.ReadLine())
			{
				lines.Add(line);
			}

			IReadOnlyDictionary<string, GmshSection> sections = GmshSectionSplitter.Split(lines);
			GmshRawMesh raw = GmshParsers.For(sections).Parse(sections);
			return GmshMeshConverter.Convert(raw, GmshPhysicalNames.Read(sections), dimension);
		}
	}
}
