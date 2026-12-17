namespace MGroup.MSolve.Core.Discretization.Meshes.Generation.GMSH
{
	using System;
	using System.Collections.Generic;

	using MGroup.MSolve.Discretization;

	/// <summary>One Gmsh cell type and how its nodes map to MSolve.</summary>
	internal sealed class GmshCellType
	{
		private GmshCellType(CellType cellType, int dimension, int cornerCount, int[] order, int[] reversal)
		{
			CellType = cellType;
			Dimension = dimension;
			CornerCount = cornerCount;
			Order = order;
			Reversal = reversal;
		}

		public CellType CellType { get; }

		public int Dimension { get; }

		public int CornerCount { get; }

		/// <summary>MSolve node i is Gmsh node <c>Order[i]</c>.</summary>
		public IReadOnlyList<int> Order { get; }

		/// <summary>
		/// For surface cells, the order that turns a clockwise cell counterclockwise: corners are walked the other way
		/// and each midside node stays on its side.
		/// </summary>
		public IReadOnlyList<int> Reversal { get; }

		public int NodeCount => Order.Count;

		private static readonly IReadOnlyDictionary<int, GmshCellType> types = new Dictionary<int, GmshCellType>
		{
			{ 15, new GmshCellType(CellType.Unknown, 0, 1, new[] { 0 }, Array.Empty<int>()) },
			{ 1, new GmshCellType(CellType.Line2, 1, 2, new[] { 0, 1 }, Array.Empty<int>()) },
			{ 8, new GmshCellType(CellType.Line3, 1, 2, new[] { 0, 2, 1 }, Array.Empty<int>()) },
			{ 2, new GmshCellType(CellType.Tri3, 2, 3, new[] { 0, 1, 2 }, new[] { 0, 2, 1 }) },
			{ 3, new GmshCellType(CellType.Quad4, 2, 4, new[] { 0, 1, 2, 3 }, new[] { 0, 3, 2, 1 }) },
			{ 9, new GmshCellType(CellType.Tri6, 2, 3, new[] { 0, 1, 2, 3, 4, 5 }, new[] { 0, 2, 1, 5, 4, 3 }) },
			{ 16, new GmshCellType(CellType.Quad8, 2, 4, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, new[] { 0, 3, 2, 1, 7, 6, 5, 4 }) },
			{ 10, new GmshCellType(CellType.Quad9, 2, 4, new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, new[] { 0, 3, 2, 1, 7, 6, 5, 4, 8 }) },
		};

		public static GmshCellType FromCode(int code)
			=> types.TryGetValue(code, out GmshCellType type)
				? type
				: throw new NotSupportedException(
					$"Gmsh element type {code} cannot be read. Only points, lines and Tri3, Tri6, Quad4, Quad8, Quad9 cells can.");
	}
}
