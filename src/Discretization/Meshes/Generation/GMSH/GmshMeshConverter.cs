namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System;
	using System.Collections.Generic;
	using System.Globalization;
	using System.IO;
	using System.Linq;

	using MGroup.MSolve.Discretization.Meshes.Unstructured;

	/// <summary>Converts the raw contents of a file to an MSolve mesh and its groups, for every format version.</summary>
	internal static class GmshMeshConverter
	{
		/// <summary>Relative to the size of what is measured, below which a length or an area counts as zero.</summary>
		private const double RelativeTolerance = 1e-9;

		public static GroupedUnstructuredMesh Convert(
			GmshRawMesh raw,
			IReadOnlyDictionary<(int dimension, int tag), string> names,
			int dimension)
		{
			var mesh = new UnstructuredMesh();
			var nodeIds = new Dictionary<int, int>();
			foreach (GmshRawNode node in raw.Nodes.OrderBy(node => node.Tag))
			{
				if (nodeIds.ContainsKey(node.Tag))
				{
					throw new InvalidDataException($"The file defines node {node.Tag} twice.");
				}

				nodeIds.Add(node.Tag, mesh.Nodes.Count);
				mesh.Nodes.Add(dimension == 2 ? new[] { node.X, node.Y } : new[] { node.X, node.Y, node.Z });
			}

			var cells = raw.Cells
				.Select(cell =>
				{
					GmshCellType type = GmshCellType.FromCode(cell.TypeCode);
					return (cell, type, nodes: ToNodeIds(cell, type, nodeIds));
				})
				.ToArray();

			// Clockwise only means something in the x-y plane. A surface in space keeps the orientation it was given.
			bool isPlane = IsParallelToXY(mesh, cells.Where(c => c.type.Dimension == 2).SelectMany(c => c.nodes));

			var groupMembers = new SortedDictionary<(int dimension, int tag), List<GroupMember>>();

			// Format 2.2 writes a cell once for every group it is in, with its nodes reversed for a negated group.
			var seen = new Dictionary<string, GroupMember>();
			foreach (var (cell, type, nodes) in cells)
			{
				string key = $"{cell.TypeCode}:{string.Join(",", nodes.OrderBy(id => id))}";
				if (!seen.TryGetValue(key, out GroupMember member))
				{
					member = AddCell(mesh, type, nodes, isPlane);
					seen.Add(key, member);
				}

				foreach (int tag in cell.PhysicalTags)
				{
					if (!groupMembers.TryGetValue((type.Dimension, tag), out List<GroupMember> members))
					{
						members = new List<GroupMember>();
						groupMembers.Add((type.Dimension, tag), members);
					}

					members.Add(member);
				}
			}

			return new GroupedUnstructuredMesh(mesh, CreateGroups(names, groupMembers));
		}

		private static int[] ToNodeIds(GmshRawCell cell, GmshCellType type, IReadOnlyDictionary<int, int> nodeIds)
		{
			if (cell.NodeTags.Length != type.NodeCount)
			{
				throw new InvalidDataException(
					$"A cell of Gmsh type {cell.TypeCode} needs {type.NodeCount} nodes, not {cell.NodeTags.Length}.");
			}

			if (cell.NodeTags.Distinct().Count() != cell.NodeTags.Length)
			{
				throw new InvalidDataException($"A cell lists a node twice: {string.Join(" ", cell.NodeTags)}.");
			}

			return type.Order
				.Select(i => nodeIds.TryGetValue(cell.NodeTags[i], out int id)
					? id
					: throw new InvalidDataException($"A cell refers to node {cell.NodeTags[i]}, which is not defined."))
				.ToArray();
		}

		/// <summary>Only surface cells become elements. Points and lines exist only to be members of groups.</summary>
		private static GroupMember AddCell(UnstructuredMesh mesh, GmshCellType type, int[] nodes, bool isPlane)
		{
			switch (type.Dimension)
			{
				case 0:
					return new NodeMember(nodes[0]);
				case 1:
					return new EdgeMember(new MeshEdge(type.CellType, nodes));
				default:
					(double x, double y, double z) = Normal(mesh, nodes, type.CornerCount);
					if (isPlane && z < 0)
					{
						nodes = type.Reversal.Select(i => nodes[i]).ToArray();
					}

					mesh.Elements.Add((type.CellType, nodes));
					return new ElementMember(mesh.Elements.Count - 1);
			}
		}

		private static bool IsParallelToXY(UnstructuredMesh mesh, IEnumerable<int> nodes)
		{
			double[][] points = nodes.Select(id => mesh.Nodes[id]).ToArray();
			if (points.Length == 0 || points[0].Length == 2)
			{
				return true;
			}

			double Extent(int axis) => points.Max(p => p[axis]) - points.Min(p => p[axis]);
			return Extent(2) <= RelativeTolerance * Math.Max(Extent(0), Extent(1));
		}

		/// <summary>
		/// The normal of the polygon of corners, by Newell's method. Its length is twice the area and its z component is
		/// negative for corners that are clockwise in the x-y plane.
		/// </summary>
		private static (double x, double y, double z) Normal(UnstructuredMesh mesh, int[] nodes, int cornerCount)
		{
			double x = 0.0, y = 0.0, z = 0.0, longestSide = 0.0;
			for (var i = 0; i < cornerCount; ++i)
			{
				double[] a = mesh.Nodes[nodes[i]];
				double[] b = mesh.Nodes[nodes[(i + 1) % cornerCount]];
				double az = a.Length > 2 ? a[2] : 0.0;
				double bz = b.Length > 2 ? b[2] : 0.0;
				x += (a[1] - b[1]) * (az + bz);
				y += (az - bz) * (a[0] + b[0]);
				z += (a[0] - b[0]) * (a[1] + b[1]);

				double dx = b[0] - a[0], dy = b[1] - a[1], dz = bz - az;
				longestSide = Math.Max(longestSide, (dx * dx) + (dy * dy) + (dz * dz));
			}

			// longestSide is a squared length, so it scales like an area.
			if (Math.Sqrt((x * x) + (y * y) + (z * z)) <= RelativeTolerance * longestSide)
			{
				throw new InvalidDataException($"A cell has no area: nodes {string.Join(" ", nodes)} (0-based).");
			}

			return (x, y, z);
		}

		private static IReadOnlyList<MeshGroup> CreateGroups(
			IReadOnlyDictionary<(int dimension, int tag), string> names,
			IReadOnlyDictionary<(int dimension, int tag), List<GroupMember>> groupMembers)
		{
			var groups = new List<MeshGroup>();
			foreach (var pair in groupMembers)
			{
				(int dimension, int tag) = pair.Key;
				string name = names.TryGetValue(pair.Key, out string given)
					? given
					: tag.ToString(CultureInfo.InvariantCulture);
				switch (dimension)
				{
					case 0:
						groups.Add(new NodeGroup(name, pair.Value.Cast<NodeMember>().Select(m => m.Id).Distinct().ToArray()));
						break;
					case 1:
						groups.Add(new EdgeGroup(name, pair.Value.Cast<EdgeMember>().Select(m => m.Edge).Distinct().ToArray()));
						break;
					default:
						groups.Add(new ElementGroup(name, pair.Value.Cast<ElementMember>().Select(m => m.Id).Distinct().ToArray()));
						break;
				}
			}

			return groups;
		}

		/// <summary>What a cell of the file became in the mesh.</summary>
		private abstract class GroupMember
		{
		}

		private sealed class NodeMember : GroupMember
		{
			public NodeMember(int id) => Id = id;

			public int Id { get; }
		}

		private sealed class EdgeMember : GroupMember
		{
			public EdgeMember(MeshEdge edge) => Edge = edge;

			public MeshEdge Edge { get; }
		}

		private sealed class ElementMember : GroupMember
		{
			public ElementMember(int id) => Id = id;

			public int Id { get; }
		}
	}
}
