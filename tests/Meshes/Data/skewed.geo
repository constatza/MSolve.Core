// Two skewed quadrilaterals with unstructured cells. The second one is oriented clockwise.
Point(1) = {0, 0, 0, 0.6};
Point(2) = {2, 0.3, 0, 0.6};
Point(3) = {4, 0, 0, 0.6};
Point(4) = {3.5, 2, 0, 0.6};
Point(5) = {1.6, 1.5, 0, 0.6};
Point(6) = {0.4, 1.8, 0, 0.6};
Line(1) = {1, 2};
Line(2) = {2, 3};
Line(3) = {3, 4};
Line(4) = {4, 5};
Line(5) = {5, 6};
Line(6) = {6, 1};
Line(7) = {2, 5};
Curve Loop(1) = {1, 7, 5, 6};
Curve Loop(2) = {7, -4, -3, -2};
Plane Surface(1) = {1};
Plane Surface(2) = {2};
