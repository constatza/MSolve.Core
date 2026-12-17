namespace MGroup.MSolve.Core.Tests.Meshes
{
	using System;
	using System.Collections.Generic;
	using System.Globalization;
	using System.IO;
	using System.Linq;

	using MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH;
	using MGroup.MSolve.Discretization;
	using MGroup.MSolve.Discretization.Meshes.Unstructured;

	using Xunit;

	public sealed class GmshReaderTests : IDisposable
	{
		private const int Dimension = 3;

		// A unit square with groups: point "corner", curve "left", curve "right", surface "body".
		private static readonly string[] Square22 =
		{
			"$MeshFormat", "2.2 0 8", "$EndMeshFormat",
			"$PhysicalNames", "4", "0 4 \"corner\"", "1 1 \"left\"", "1 2 \"right\"", "2 3 \"body\"", "$EndPhysicalNames",
			"$Nodes", "4", "1 0 0 0", "2 1.5 0 0", "3 1.5 1.5 0", "4 0 1.5 0", "$EndNodes",
			"$Elements", "4",
			"1 15 2 4 1 1",
			"2 1 2 1 1 4 1",
			"3 1 2 2 2 2 3",
			"4 3 2 3 1 1 2 3 4",
			"$EndElements",
		};

		// The same square in format 4.1, with sparse node tags and parametric coordinates on the curve block.
		private static readonly string[] Square41 =
		{
			"$MeshFormat", "4.1 0 8", "$EndMeshFormat",
			"$PhysicalNames", "4", "0 4 \"corner\"", "1 1 \"left\"", "1 2 \"right\"", "2 3 \"body\"", "$EndPhysicalNames",
			"$Entities", "1 2 1 0",
			"1 0 0 0 1 4",
			"1 0 0 0 0 1.5 0 1 1 0",
			"2 1.5 0 0 1.5 1.5 0 1 -2 0",
			"1 0 0 0 1.5 1.5 0 1 3 0",
			"$EndEntities",
			"$Nodes", "3 4 10 40",
			"0 1 0 1", "10", "0 0 0",
			"1 2 1 2", "20", "30", "1.5 0 0 0", "1.5 1.5 0 1",
			"2 1 0 1", "40", "0 1.5 0",
			"$EndNodes",
			"$Elements", "4 4 1 4",
			"0 1 15 1", "1 10",
			"1 1 1 1", "2 40 10",
			"1 2 1 1", "3 20 30",
			"2 1 3 1", "4 10 20 30 40",
			"$EndElements",
		};

		private static readonly string[] SquareNodes = { "1 0 0 0", "2 1 0 0", "3 1 1 0", "4 0 1 0" };

		private readonly string path = Path.GetTempFileName();

		public void Dispose() => File.Delete(path);

		[Theory]
		[InlineData("2.2")]
		[InlineData("4.1")]
		public void ReadsNodesElementsAndGroups(string version)
		{
			GroupedUnstructuredMesh result = Read(version == "2.2" ? Square22 : Square41);

			Assert.Equal(4, result.Mesh.Nodes.Count);
			Assert.Equal(new[] { 1.5, 1.5, 0.0 }, result.Mesh.Nodes[2]);
			var (cellType, nodes) = Assert.Single(result.Mesh.Elements);
			Assert.Equal(CellType.Quad4, cellType);
			Assert.Equal(new[] { 0, 1, 2, 3 }, nodes);
			Assert.Equal(new[] { 0 }, Group<NodeGroup>(result, "corner").NodeIds);
			Assert.Equal(new[] { 3, 0 }, Assert.Single(Group<EdgeGroup>(result, "left").Edges).NodeIds);
			Assert.Equal(new[] { 1, 2 }, Assert.Single(Group<EdgeGroup>(result, "right").Edges).NodeIds);
			Assert.Equal(new[] { 0 }, Group<ElementGroup>(result, "body").ElementIds);
		}

		[Fact]
		public void CreateMeshReturnsOnlyTheSurfaceCells()
		{
			File.WriteAllLines(path, Square41);
			using var reader = new GmshReader(Dimension, path);

			var (cellType, nodes) = Assert.Single(reader.CreateMesh().Elements);
			Assert.Equal(CellType.Quad4, cellType);
			Assert.Equal(new[] { 0, 1, 2, 3 }, nodes);
		}

		[Theory]
		[InlineData("4.1 0 8", "4.0 0 8", typeof(NotSupportedException), "2.2, 4.1")]
		[InlineData("2 1 3 1", "2 1 4 1", typeof(NotSupportedException), "element type 4")]
		[InlineData("4 10 20 30 40", "4 10 20 30", typeof(InvalidDataException), "4 nodes")]
		[InlineData("4 10 20 30 40", "4 10 20 30 99", typeof(InvalidDataException), "node 99")]
		[InlineData("4 10 20 30 40", "4 10 20 20 40", typeof(InvalidDataException), "twice")]
		[InlineData("1.5 1.5 0 1", "NaN 1.5 0 1", typeof(InvalidDataException), "NaN")]
		[InlineData("3 4 10 40", "2 4 10 40", typeof(InvalidDataException), "$Nodes")]
		[InlineData("4 4 1 4", "3 4 1 4", typeof(InvalidDataException), "$Elements")]
		[InlineData("1 2 1 0", "1 1 1 0", typeof(InvalidDataException), "$Entities")]
		[InlineData("2 1 3 1", "2 9 3 1", typeof(InvalidDataException), "entity 9")]
		[InlineData("4", "3", typeof(InvalidDataException), "$PhysicalNames")]
		public void RejectsWhatItCannotRead(string line, string replacement, Type exception, string expected)
		{
			string[] lines = Replace(Square41, line, replacement);

			Exception error = Assert.Throws(exception, () => Read(lines));

			Assert.Contains(expected, error.Message, StringComparison.Ordinal);
		}

		[Theory]
		[InlineData("$EndNodes", "5 2 2 0", "$Nodes")]
		[InlineData("$EndElements", "2 15 2 1 1 1", "$Elements")]
		public void RejectsALineBeyondTheCountInVersion22(string end, string extra, string section)
		{
			string[] lines = Replace(Mesh22(SquareNodes, "1 3 2 0 1 1 2 3 4"), end, extra, end);

			var error = Assert.Throws<InvalidDataException>(() => Read(lines));

			Assert.Contains(section, error.Message, StringComparison.Ordinal);
		}

		[Fact]
		public void RejectsAnEntityBeyondTheCounts()
		{
			string[] lines = Replace(Square41, "$EndEntities", "2 0 0 0 1 1 0 0 0", "$EndEntities");

			var error = Assert.Throws<InvalidDataException>(() => Read(lines));

			Assert.Contains("$Entities has more lines", error.Message, StringComparison.Ordinal);
		}

		[Fact]
		public void RejectsANegativeCountWithNothingAfterIt()
		{
			string[] lines = Mesh22(SquareNodes)
				.Concat(new[] { "$PhysicalNames", "-1", "$EndPhysicalNames" })
				.ToArray();

			var error = Assert.Throws<InvalidDataException>(() => Read(lines));

			Assert.Contains("$PhysicalNames", error.Message, StringComparison.Ordinal);
		}

		[Theory]
		[InlineData("Nodes")]
		[InlineData("Elements")]
		[InlineData("Entities")]
		[InlineData("PhysicalNames")]
		public void RejectsARepeatedSection(string section)
		{
			var lines = Square41.Concat(new[] { $"${section}", "0", $"$End{section}" });

			var error = Assert.Throws<InvalidDataException>(() => Read(lines));

			Assert.Contains(section, error.Message, StringComparison.Ordinal);
		}

		[Fact]
		public void IgnoresRepeatedPostProcessingSections()
		{
			var data = new[] { "$NodeData", "0", "$EndNodeData" };

			Assert.Single(Read(Square41.Concat(data).Concat(data)).Mesh.Elements);
		}

		[Fact]
		public void RejectsPartitionedMeshes()
		{
			var lines = Square41.Concat(new[] { "$PartitionedEntities", "$EndPartitionedEntities" });

			Assert.Throws<NotSupportedException>(() => Read(lines));
		}

		[Fact]
		public void RejectsATruncatedSection()
		{
			// Everything is there but the closing line of the last section.
			var error = Assert.Throws<InvalidDataException>(() => Read(Square41.Take(Square41.Length - 1)));

			Assert.Contains("$EndElements", error.Message, StringComparison.Ordinal);
		}

		[Fact]
		public void RejectsADuplicateNodeTag()
		{
			string[] lines = Mesh22(new[] { "1 0 0 0", "2 1 0 0", "2 1 1 0" }, "1 2 2 0 1 1 2 3");

			var error = Assert.Throws<InvalidDataException>(() => Read(lines));

			Assert.Contains("node 2 twice", error.Message, StringComparison.Ordinal);
		}

		[Fact]
		public void RejectsACellWithoutArea()
		{
			string[] lines = Mesh22(new[] { "1 0 0 0", "2 1 0 0", "3 2 0 0", "4 3 0 0" }, "1 3 2 0 1 1 2 3 4");

			var error = Assert.Throws<InvalidDataException>(() => Read(lines));

			Assert.Contains("no area", error.Message, StringComparison.Ordinal);
		}

		[Fact]
		public void NumbersNodesByTagWhateverTheirOrderInTheFile()
		{
			string[] lines = Mesh22(new[] { "30 1 1 0", "7 0 0 0", "41 0 1 0", "12 1 0 0" }, "1 3 2 0 1 7 12 30 41");

			UnstructuredMesh mesh = Read(lines).Mesh;

			Assert.Equal(new[] { 0.0, 1.0, 1.0, 0.0 }, mesh.Nodes.Select(n => n[0]));
			Assert.Equal(new[] { 0, 1, 2, 3 }, Assert.Single(mesh.Elements).nodes);
		}

		[Fact]
		public void NamesAGroupWithoutANameByItsTag()
		{
			string[] lines = Mesh22(SquareNodes, "1 1 2 8 2 2 3", "2 3 2 7 1 1 2 3 4");

			GroupedUnstructuredMesh result = Read(lines);

			Assert.Equal(new[] { 0 }, Group<ElementGroup>(result, "7").ElementIds);
			Assert.Equal(new[] { 1, 2 }, Assert.Single(Group<EdgeGroup>(result, "8").Edges).NodeIds);
		}

		[Fact]
		public void MakesNoGroupForCellsWithoutAPhysicalTag()
			=> Assert.Empty(Read(Mesh22(SquareNodes, "1 3 2 0 1 1 2 3 4")).Groups);

		[Fact]
		public void ListsARepeatedMemberOfAGroupOnce()
		{
			string[] lines = Mesh22(
				SquareNodes,
				"1 15 2 1 1 1",
				"2 15 2 1 1 1",
				"3 1 2 2 2 2 3",
				"4 1 2 2 2 3 2",
				"5 3 2 3 1 1 2 3 4",
				"6 3 2 3 1 2 3 4 1");

			GroupedUnstructuredMesh result = Read(lines);

			Assert.Single(Group<NodeGroup>(result, "1").NodeIds);
			Assert.Single(Group<EdgeGroup>(result, "2").Edges);
			Assert.Single(Group<ElementGroup>(result, "3").ElementIds);
			Assert.Single(result.Mesh.Elements);
		}

		[Fact]
		public void TurnsClockwiseCellsOfAPlaneAwayFromTheOriginCounterclockwise()
		{
			string[] lines = Mesh22(new[] { "1 0 0 5", "2 0 1 5", "3 1 1 5", "4 1 0 5" }, "1 3 2 0 1 1 2 3 4");

			Assert.Equal(new[] { 0, 3, 2, 1 }, Assert.Single(Read(lines).Mesh.Elements).nodes);
		}

		[Fact]
		public void KeepsTheOrientationOfASurfaceInSpace()
		{
			// A face looking down, beside a cell that leaves its plane.
			string[] lines = Mesh22(
				new[] { "1 0 0 0", "2 0 1 0", "3 1 1 0", "4 1 0 0", "5 0 0 1" },
				"1 3 2 0 1 1 2 3 4",
				"2 2 2 0 1 3 4 5");

			Assert.Equal(new[] { 0, 1, 2, 3 }, Read(lines).Mesh.Elements[0].nodes);
		}

		[Fact]
		public void KeepsOnlyXAndYInTwoDimensions()
		{
			File.WriteAllLines(path, Square22);
			using var reader = new GmshReader(2, path);

			Assert.Equal(new[] { 1.5, 1.5 }, reader.ReadGroupedMesh().Mesh.Nodes[2]);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(4)]
		public void RejectsADimensionOtherThanTwoOrThree(int dimension)
			=> Assert.Throws<ArgumentOutOfRangeException>(() => new GmshReader(dimension, path));

		[Fact]
		public void ReturnsTheSameMeshWhenReadTwice()
		{
			File.WriteAllLines(path, Square22);
			using var reader = new GmshReader(Dimension, path);

			Assert.Same(reader.ReadGroupedMesh(), reader.ReadGroupedMesh());
		}

		[Fact]
		public void ReadsNumbersTheSameInACommaDecimalCulture()
		{
			CultureInfo previous = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = new CultureInfo("de-DE");

				Assert.Equal(new[] { 1.5, 1.5, 0.0 }, Read(Square22).Mesh.Nodes[2]);
			}
			finally
			{
				CultureInfo.CurrentCulture = previous;
			}
		}

		private static string[] Mesh22(string[] nodes, params string[] cells)
			=> new[] { "$MeshFormat", "2.2 0 8", "$EndMeshFormat", "$Nodes", nodes.Length.ToString(CultureInfo.InvariantCulture) }
				.Concat(nodes)
				.Concat(new[] { "$EndNodes", "$Elements", cells.Length.ToString(CultureInfo.InvariantCulture) })
				.Concat(cells)
				.Append("$EndElements")
				.ToArray();

		private static string[] Replace(string[] lines, string line, params string[] replacements)
		{
			int at = Array.IndexOf(lines, line);
			return lines.Take(at).Concat(replacements).Concat(lines.Skip(at + 1)).ToArray();
		}

		private static T Group<T>(GroupedUnstructuredMesh mesh, string name)
			where T : MeshGroup
			=> Assert.IsType<T>(mesh.Groups.Single(group => group.Name == name));

		private GroupedUnstructuredMesh Read(IEnumerable<string> lines)
		{
			File.WriteAllLines(path, lines);
			using var reader = new GmshReader(Dimension, path);
			return reader.ReadGroupedMesh();
		}
	}
}
