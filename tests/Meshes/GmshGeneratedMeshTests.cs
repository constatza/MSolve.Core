namespace MGroup.MSolve.Core.Tests.Meshes
{
	using System;
	using System.IO;
	using System.Linq;

	using MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH;
	using MGroup.MSolve.Discretization;
	using MGroup.MSolve.Discretization.Meshes.Unstructured;
	using MGroup.MSolve.Numerics.Interpolation;

	using Xunit;

	/// <summary>Reads files written by Gmsh itself; see Data/generate.sh.</summary>
	public class GmshGeneratedMeshTests
	{
		private const int Dimension = 3;

		[Theory]
		[InlineData("quad4-msh22", 4)]
		[InlineData("quad4-msh41", 4)]
		[InlineData("quad9-msh22", 9)]
		[InlineData("quad9-msh41", 9)]
		public void ReadsOverlappingGroups(string variant, int nodesPerCell)
		{
			GroupedUnstructuredMesh result = Read($"twoSquares-{variant}.msh");

			Assert.Equal(2, result.Mesh.Elements.Count);
			Assert.All(result.Mesh.Elements, element => Assert.Equal(nodesPerCell, element.nodes.Length));
			Assert.Equal(new[] { 0, 1 }, Group<ElementGroup>(result, "plate").ElementIds.OrderBy(id => id));
			Assert.Single(Group<ElementGroup>(result, "first").ElementIds);
			Assert.NotEqual(Group<ElementGroup>(result, "first").ElementIds, Group<ElementGroup>(result, "second").ElementIds);
			AssertEdgeAt(result, "left side", 0.0);
			AssertEdgeAt(result, "right side", 2.0);
			double[] origin = result.Mesh.Nodes[Assert.Single(Group<NodeGroup>(result, "origin").NodeIds)];
			Assert.Equal(new[] { 0.0, 0.0, 0.0 }, origin);
		}

		// Format 2.2 repeats the cells of the negated groups with their nodes reversed.
		[Fact]
		public void ReadsACellOfANegativelyOrientedGroupOnlyOnce()
		{
			GroupedUnstructuredMesh result = Read("negated-msh22.msh");

			Assert.Equal(new[] { 0, 1, 2, 3 }, Assert.Single(result.Mesh.Elements).nodes);
			Assert.Equal(new[] { 0 }, Group<ElementGroup>(result, "plate").ElementIds);
			Assert.Equal(new[] { 0 }, Group<ElementGroup>(result, "plate reversed").ElementIds);
			Assert.Equal(new[] { 1, 2 }, Assert.Single(Group<EdgeGroup>(result, "right").Edges).NodeIds);
			Assert.Equal(new[] { 1, 2 }, Assert.Single(Group<EdgeGroup>(result, "right reversed").Edges).NodeIds);
		}

		// Gmsh writes the reversal of a negated group into the cells in format 2.2 only.
		[Theory]
		[InlineData("msh22", new[] { 0, 3, 2, 1 }, new[] { 2, 1 })]
		[InlineData("msh41", new[] { 0, 1, 2, 3 }, new[] { 1, 2 })]
		public void FollowsEachFormatForANegatedGroup(string format, int[] element, int[] edge)
		{
			GroupedUnstructuredMesh result = Read($"reversed-{format}.msh");

			Assert.Equal(element, Assert.Single(result.Mesh.Elements).nodes);
			Assert.Equal(new[] { 0 }, Group<ElementGroup>(result, "plate").ElementIds);
			Assert.Equal(edge, Assert.Single(Group<EdgeGroup>(result, "right").Edges).NodeIds);
		}

		[Fact]
		public void RejectsBinaryOutput()
		{
			var error = Assert.Throws<NotSupportedException>(() => Read("rejected-binary.msh"));

			Assert.Contains("binary", error.Message, StringComparison.Ordinal);
		}

		/// <summary>
		/// Checks the node numbering against MSolve's interpolation functions: on straight-sided cells, node i must lie
		/// where the corners map the natural coordinates that MSolve assigns to node i. The corners must also be
		/// counterclockwise, although one of the two surfaces is drawn clockwise.
		/// </summary>
		/// <param name="cell">The cell name in the file names of the meshes.</param>
		/// <param name="cellType">The MSolve type the cells must be read as.</param>
		[Theory]
		[InlineData("tri3", CellType.Tri3)]
		[InlineData("tri6", CellType.Tri6)]
		[InlineData("quad4", CellType.Quad4)]
		[InlineData("quad8", CellType.Quad8)]
		[InlineData("quad9", CellType.Quad9)]
		public void NumbersNodesAsMSolveInterpolationExpects(string cell, CellType cellType)
		{
			bool triangle = cellType == CellType.Tri3 || cellType == CellType.Tri6;
			IsoparametricInterpolation2DBase corners = triangle
				? InterpolationTri3.UniqueInstance
				: (IsoparametricInterpolation2DBase)InterpolationQuad4.UniqueInstance;

			foreach (string format in new[] { "msh22", "msh41" })
			{
				UnstructuredMesh mesh = Read($"skewed-{cell}-{format}.msh").Mesh;

				Assert.NotEmpty(mesh.Elements);
				Assert.All(mesh.Elements, element =>
				{
					Assert.Equal(cellType, element.cellType);
					Assert.True(TwiceSignedArea(mesh, element.nodes.Take(triangle ? 3 : 4).ToArray()) > 0);
					var natural = Interpolation(cellType).NodalNaturalCoordinates;
					Assert.Equal(natural.Count, element.nodes.Length);
					for (var i = 0; i < element.nodes.Length; ++i)
					{
						double[] shape = corners.EvaluateFunctionsAt(natural[i]);
						for (var axis = 0; axis < 2; ++axis)
						{
							double expected = shape.Select((n, c) => n * mesh.Nodes[element.nodes[c]][axis]).Sum();
							Assert.Equal(expected, mesh.Nodes[element.nodes[i]][axis], 9);
						}
					}
				});
			}
		}

		private static double TwiceSignedArea(UnstructuredMesh mesh, int[] corners)
			=> corners
				.Select((id, i) => (a: mesh.Nodes[id], b: mesh.Nodes[corners[(i + 1) % corners.Length]]))
				.Sum(side => (side.a[0] * side.b[1]) - (side.b[0] * side.a[1]));

		private static IsoparametricInterpolation2DBase Interpolation(CellType cellType) => cellType switch
		{
			CellType.Tri3 => InterpolationTri3.UniqueInstance,
			CellType.Tri6 => InterpolationTri6.UniqueInstance,
			CellType.Quad4 => InterpolationQuad4.UniqueInstance,
			CellType.Quad8 => InterpolationQuad8.UniqueInstance,
			CellType.Quad9 => InterpolationQuad9.UniqueInstance,
			_ => throw new ArgumentOutOfRangeException(nameof(cellType)),
		};

		private static void AssertEdgeAt(GroupedUnstructuredMesh result, string name, double x)
		{
			MeshEdge edge = Assert.Single(Group<EdgeGroup>(result, name).Edges);
			double[] y = edge.NodeIds.Select(id => result.Mesh.Nodes[id][1]).ToArray();

			Assert.All(edge.NodeIds, id => Assert.Equal(x, result.Mesh.Nodes[id][0], 9));

			// A quadratic edge has its middle node second.
			Assert.Equal(y.Length == 3 ? CellType.Line3 : CellType.Line2, edge.CellType);
			if (y.Length == 3)
			{
				Assert.Equal((y[0] + y[2]) / 2, y[1], 9);
			}
		}

		private static T Group<T>(GroupedUnstructuredMesh mesh, string name)
			where T : MeshGroup
			=> Assert.IsType<T>(mesh.Groups.Single(group => group.Name == name));

		private static GroupedUnstructuredMesh Read(string file)
		{
			using var reader = new GmshReader(Dimension, Path.Combine(AppContext.BaseDirectory, "Meshes", "Data", file));
			return reader.ReadGroupedMesh();
		}
	}
}
