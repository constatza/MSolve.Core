namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System;
	using System.Collections.Generic;
	using System.IO;
	using System.Linq;

	/// <summary>
	/// Format 4.1. Its main differences from format 2.2:
	/// <list type="bullet">
	/// <item>Nodes and cells come in blocks, one per geometric entity, instead of one flat list each.</item>
	/// <item>A block of nodes lists all its tags first and then all its coordinates, which parametric coordinates may
	/// follow.</item>
	/// <item>Physical tags belong to the entities in <c>$Entities</c>, not to each cell.</item>
	/// <item>A cell in several physical groups is written once; format 2.2 repeats it for every group.</item>
	/// <item>A negated group has a negative tag on the entity and its cells stay as they are; format 2.2 writes them
	/// reversed.</item>
	/// </list>
	/// Partitioned meshes of this format are rejected.
	/// </summary>
	internal sealed class Msh41Parser : IGmshParser
	{
		private const int EntityDimensions = 4;

		// A point entity lists its coordinates before the physical tags, other entities their bounding box.
		private const int PointPhysicalCountField = 4;
		private const int EntityPhysicalCountField = 7;

		public GmshRawMesh Parse(IReadOnlyDictionary<string, GmshSection> sections)
		{
			if (sections.ContainsKey("PartitionedEntities"))
			{
				throw new NotSupportedException("Partitioned meshes cannot be read.");
			}

			var mesh = new GmshRawMesh();
			ReadNodes(sections.Required("Nodes"), mesh);
			ReadCells(sections.Required("Elements"), ReadPhysicalTags(sections), mesh);
			return mesh;
		}

		/// <summary>Returns the lookup of the physical tags of an entity.</summary>
		private static Func<int, int, int[]> ReadPhysicalTags(
			IReadOnlyDictionary<string, GmshSection> sections)
		{
			var physicalTags = new Dictionary<(int, int), int[]>();
			if (!sections.ContainsKey("Entities"))
			{
				return (dimension, entity) => Array.Empty<int>();
			}

			GmshSection entities = sections.Required("Entities");
			GmshLine counts = entities.NextLine();
			for (var dimension = 0; dimension < EntityDimensions; ++dimension)
			{
				int countField = dimension == 0 ? PointPhysicalCountField : EntityPhysicalCountField;
				for (int i = counts.Size(dimension); i > 0; --i)
				{
					GmshLine line = entities.NextLine();

					// A negative tag marks a negated group. Unlike format 2.2, the cells are not reversed, and Gmsh does not
					// document this sign for format 4.1, so only the group number is kept.
					int[] tags = line.Ints(countField + 1, line.Size(countField)).Select(Math.Abs).ToArray();
					physicalTags[(dimension, line.Int(0))] = tags;
				}
			}

			entities.ExpectEnd();
			return (dimension, entity) => physicalTags.TryGetValue((dimension, entity), out int[] tags)
				? tags
				: throw new InvalidDataException($"Elements refer to entity {entity} of dimension {dimension}, which $Entities does not list.");
		}

		private static void ReadNodes(GmshSection section, GmshRawMesh mesh)
		{
			for (int block = section.NextLine().Size(0); block > 0; --block)
			{
				int count = section.NextLine().Size(3);
				var tags = new List<int>();
				for (var i = 0; i < count; ++i)
				{
					tags.Add(section.NextLine().Int(0));
				}

				// Parametric coordinates may follow x y z; they are ignored.
				for (var i = 0; i < count; ++i)
				{
					GmshLine line = section.NextLine();
					mesh.Nodes.Add(new GmshRawNode(tags[i], line.Double(0), line.Double(1), line.Double(2)));
				}
			}

			section.ExpectEnd();
		}

		private static void ReadCells(
			GmshSection section,
			Func<int, int, int[]> physicalTags,
			GmshRawMesh mesh)
		{
			for (int block = section.NextLine().Size(0); block > 0; --block)
			{
				GmshLine header = section.NextLine();
				int[] physical = physicalTags(header.Int(0), header.Int(1));
				int typeCode = header.Int(2);
				for (int i = header.Size(3); i > 0; --i)
				{
					mesh.Cells.Add(new GmshRawCell(typeCode, physical, section.NextLine().Ints(1)));
				}
			}

			section.ExpectEnd();
		}
	}
}
