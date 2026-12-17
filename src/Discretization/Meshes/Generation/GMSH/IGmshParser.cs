namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System.Collections.Generic;

	/// <summary>Reads the nodes and cells of one MSH format version.</summary>
	internal interface IGmshParser
	{
		GmshRawMesh Parse(IReadOnlyDictionary<string, GmshSection> sections);
	}
}
