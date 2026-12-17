#!/bin/sh
# Regenerates the test meshes with Gmsh (written with 4.15.2). Run from this folder.
set -e
mesh() { geo=$1; out=$2; shift 2; gmsh "$geo" "$@" -o "$out" > /dev/null; }
mesh negated.geo negated-msh22.msh -2 -format msh22
for format in msh22 msh41; do
	mesh reversed.geo reversed-$format.msh -2 -format $format
	mesh twoSquares.geo twoSquares-quad4-$format.msh -2 -format $format
done
mesh twoSquares.geo twoSquares-quad9-msh22.msh -2 -order 2 -format msh22
# With parametric coordinates, which Gmsh can write after x y z in format 4.1.
mesh twoSquares.geo twoSquares-quad9-msh41.msh -2 -order 2 -format msh41 -setnumber Mesh.SaveParametric 1
mesh twoSquares.geo rejected-binary.msh -2 -format msh41 -bin
for format in msh22 msh41; do
	mesh skewed.geo skewed-tri3-$format.msh -2 -format $format
	mesh skewed.geo skewed-tri6-$format.msh -2 -order 2 -format $format
	mesh skewed.geo skewed-quad4-$format.msh -2 -setnumber Mesh.RecombineAll 1 -format $format
	mesh skewed.geo skewed-quad8-$format.msh -2 -setnumber Mesh.RecombineAll 1 -order 2 -setnumber Mesh.SecondOrderIncomplete 1 -format $format
	mesh skewed.geo skewed-quad9-$format.msh -2 -setnumber Mesh.RecombineAll 1 -order 2 -format $format
done
