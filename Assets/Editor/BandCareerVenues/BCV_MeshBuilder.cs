using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BandCareerVenues
{
    /// <summary>
    /// Builds one mesh out of simple solids. A solid either samples one palette texel (pass a uv) or, with
    /// <see cref="Tile"/> set, gets UVs in metres divided by the tile size, so a texture repeats at a real-world size.
    /// Winding is worked out from the normals, so callers never think about it.
    /// </summary>
    public sealed class MeshBuilder
    {
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Vector3> _n = new List<Vector3>();
        private readonly List<Vector2> _u = new List<Vector2>();
        private readonly List<int> _t = new List<int>();

        /// <summary>0 = palette mode (constant uv per solid); above 0 = world UVs, one repeat per this many metres.</summary>
        public float Tile;

        public int VertexCount => _v.Count;
        public bool IsEmpty => _t.Count == 0;

        private int Add(Vector3 p, Vector3 n, Vector2 uv)
        {
            _v.Add(p);
            _n.Add(n);
            _u.Add(uv);
            return _v.Count - 1;
        }

        private void Tri(int a, int b, int c)
        {
            Vector3 want = _n[a] + _n[b] + _n[c];
            Vector3 face = Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]);
            if (Vector3.Dot(face, want) >= 0f)
            {
                _t.Add(a); _t.Add(b); _t.Add(c);
            }
            else
            {
                _t.Add(a); _t.Add(c); _t.Add(b);
            }
        }

        private void Quad(int a, int b, int c, int d)
        {
            Tri(a, b, c);
            Tri(a, c, d);
        }

        private Vector2 FaceUv(Vector3 p, Vector3 axisU, Vector3 axisV, Vector2 palette)
        {
            if (Tile <= 0f)
            {
                return palette;
            }

            return new Vector2(Vector3.Dot(p, axisU) / Tile, Vector3.Dot(p, axisV) / Tile);
        }

        /// <summary>A box of the given size centred on the matrix origin.</summary>
        public void Box(Matrix4x4 m, Vector3 size, Vector2 uv = default)
        {
            Vector3 h = size * 0.5f;
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var ln in normals)
            {
                // Side faces: U runs horizontally and V up, so bricks and planks stand the right way
                Vector3 lu, lv;
                if (Mathf.Abs(ln.y) > 0.5f)
                {
                    lu = Vector3.right;
                    lv = Vector3.Cross(ln, lu);
                }
                else
                {
                    lu = Vector3.Cross(Vector3.up, ln);
                    lv = Vector3.up;
                }
                float du = Mathf.Abs(Vector3.Dot(lu, h));
                float dv = Mathf.Abs(Vector3.Dot(lv, h));
                float dn = Mathf.Abs(Vector3.Dot(ln, h));
                Vector3 c = ln * dn;
                Vector3 wn = m.MultiplyVector(ln).normalized;
                Vector3 wu = m.MultiplyVector(lu).normalized;
                Vector3 wv = m.MultiplyVector(lv).normalized;
                var p0 = m.MultiplyPoint3x4(c - lu * du - lv * dv);
                var p1 = m.MultiplyPoint3x4(c + lu * du - lv * dv);
                var p2 = m.MultiplyPoint3x4(c + lu * du + lv * dv);
                var p3 = m.MultiplyPoint3x4(c - lu * du + lv * dv);
                int i0 = Add(p0, wn, FaceUv(p0, wu, wv, uv));
                int i1 = Add(p1, wn, FaceUv(p1, wu, wv, uv));
                int i2 = Add(p2, wn, FaceUv(p2, wu, wv, uv));
                int i3 = Add(p3, wn, FaceUv(p3, wu, wv, uv));
                Quad(i0, i1, i2, i3);
            }
        }

        /// <summary>A quad facing local -Z (like <see cref="Plane"/>) with UVs running 0..1 across it, for pictures and panels.</summary>
        public void PlaneUV(Matrix4x4 m, Vector2 size)
        {
            Vector3 wn = m.MultiplyVector(Vector3.back).normalized;
            float hx = size.x * 0.5f, hy = size.y * 0.5f;
            // seen from the front (-Z side looking +Z), +X is on the viewer's right
            int a = Add(m.MultiplyPoint3x4(new Vector3(-hx, -hy, 0)), wn, new Vector2(0, 0));
            int b = Add(m.MultiplyPoint3x4(new Vector3(hx, -hy, 0)), wn, new Vector2(1, 0));
            int c = Add(m.MultiplyPoint3x4(new Vector3(hx, hy, 0)), wn, new Vector2(1, 1));
            int d = Add(m.MultiplyPoint3x4(new Vector3(-hx, hy, 0)), wn, new Vector2(0, 1));
            Quad(a, b, c, d);
        }

        /// <summary>An axis-aligned box between two corners, in world space.</summary>
        public void BoxMinMax(Vector3 min, Vector3 max, Vector2 uv = default)
        {
            Box(Matrix4x4.Translate((min + max) * 0.5f), max - min, uv);
        }

        /// <summary>A single quad facing <paramref name="normal"/>, centred on the matrix origin.</summary>
        public void Plane(Matrix4x4 m, Vector2 size, Vector2 uv = default)
        {
            Vector3 wn = m.MultiplyVector(Vector3.back).normalized;
            Vector3 wu = m.MultiplyVector(Vector3.right).normalized;
            Vector3 wv = m.MultiplyVector(Vector3.up).normalized;
            float hx = size.x * 0.5f, hy = size.y * 0.5f;
            var p0 = m.MultiplyPoint3x4(new Vector3(-hx, -hy, 0));
            var p1 = m.MultiplyPoint3x4(new Vector3(hx, -hy, 0));
            var p2 = m.MultiplyPoint3x4(new Vector3(hx, hy, 0));
            var p3 = m.MultiplyPoint3x4(new Vector3(-hx, hy, 0));
            Vector2 Uv(Vector3 p, float fx, float fy) =>
                Tile > 0f ? new Vector2(Vector3.Dot(p, wu) / Tile, Vector3.Dot(p, wv) / Tile)
                : (uv == default ? new Vector2(fx, fy) : uv);
            int i0 = Add(p0, wn, Uv(p0, 0, 0));
            int i1 = Add(p1, wn, Uv(p1, 1, 0));
            int i2 = Add(p2, wn, Uv(p2, 1, 1));
            int i3 = Add(p3, wn, Uv(p3, 0, 1));
            Quad(i0, i1, i2, i3);
        }

        /// <summary>A tapered tube from <paramref name="a"/> to <paramref name="b"/> (world points).</summary>
        public void Tube(Vector3 a, Vector3 b, float ra, float rb, int sides, bool caps, Vector2 uv = default,
            Vector3? flatten = null)
        {
            Vector3 axis = b - a;
            float len = axis.magnitude;
            if (len < 1e-5f)
            {
                return;
            }

            Vector3 dir = axis / len;
            Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 side2 = Vector3.Cross(dir, side).normalized;
            float squash = 1f;
            if (flatten.HasValue)
            {
                // Keep the flattened axis pointing where asked (e.g. a torso is thinner front to back)
                side2 = Vector3.ProjectOnPlane(flatten.Value, dir).normalized;
                if (side2.sqrMagnitude < 0.5f)
                {
                    side2 = Vector3.Cross(dir, side).normalized;
                }

                side = Vector3.Cross(side2, dir).normalized;
                squash = 0.62f;
            }

            float slope = (ra - rb) / len;
            int baseA = _v.Count;
            for (int i = 0; i <= sides; i++)
            {
                float ang = i / (float) sides * Mathf.PI * 2f;
                Vector3 radial = side * Mathf.Cos(ang) + side2 * (Mathf.Sin(ang) * squash);
                Vector3 nrm = (side * Mathf.Cos(ang) + side2 * (Mathf.Sin(ang) / squash)).normalized;
                nrm = (nrm + dir * slope).normalized;
                Vector3 pa = a + radial * ra;
                Vector3 pb = b + radial * rb;
                float circ = ang * Mathf.Max(ra, rb);
                Vector2 ua = Tile > 0f ? new Vector2(circ / Tile, 0) : uv;
                Vector2 ub = Tile > 0f ? new Vector2(circ / Tile, len / Tile) : uv;
                Add(pa, nrm, ua);
                Add(pb, nrm, ub);
            }

            for (int i = 0; i < sides; i++)
            {
                int i0 = baseA + i * 2, i1 = i0 + 1, i2 = i0 + 3, i3 = i0 + 2;
                Quad(i0, i1, i2, i3);
            }

            if (!caps)
            {
                return;
            }

            Cap(a, -dir, side, side2, ra, squash, sides, uv);
            Cap(b, dir, side, side2, rb, squash, sides, uv);
        }

        private void Cap(Vector3 c, Vector3 n, Vector3 side, Vector3 side2, float r, float squash, int sides,
            Vector2 uv)
        {
            if (r <= 1e-5f)
            {
                return;
            }

            int centre = Add(c, n, Tile > 0f ? new Vector2(0.5f, 0.5f) : uv);
            int first = _v.Count;
            for (int i = 0; i < sides; i++)
            {
                float ang = i / (float) sides * Mathf.PI * 2f;
                Vector3 p = c + (side * Mathf.Cos(ang) + side2 * (Mathf.Sin(ang) * squash)) * r;
                Add(p, n, Tile > 0f ? new Vector2(0.5f + Mathf.Cos(ang) * r / Tile, 0.5f + Mathf.Sin(ang) * r / Tile) : uv);
            }

            for (int i = 0; i < sides; i++)
            {
                Tri(centre, first + i, first + (i + 1) % sides);
            }
        }

        /// <summary>A cylinder standing on the matrix origin along local +Y.</summary>
        public void Cylinder(Matrix4x4 m, float r0, float r1, float height, int sides, bool caps, Vector2 uv = default)
        {
            // Scale is baked into points, so radii are scaled by the matrix's x scale
            Vector3 a = m.MultiplyPoint3x4(Vector3.zero);
            Vector3 b = m.MultiplyPoint3x4(Vector3.up * height);
            float s = m.MultiplyVector(Vector3.right).magnitude;
            Tube(a, b, r0 * s, r1 * s, sides, caps, uv);
        }

        /// <summary>An ellipsoid centred on the matrix origin.</summary>
        public void Ellipsoid(Matrix4x4 m, Vector3 radii, int segments, int rings, Vector2 uv = default,
            float fromLat = -90f, float toLat = 90f)
        {
            int start = _v.Count;
            for (int r = 0; r <= rings; r++)
            {
                float lat = Mathf.Lerp(fromLat, toLat, r / (float) rings) * Mathf.Deg2Rad;
                for (int s = 0; s <= segments; s++)
                {
                    float lon = s / (float) segments * Mathf.PI * 2f;
                    Vector3 unit = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    Vector3 p = Vector3.Scale(unit, radii);
                    Vector3 n = new Vector3(unit.x / Mathf.Max(radii.x, 1e-4f), unit.y / Mathf.Max(radii.y, 1e-4f),
                        unit.z / Mathf.Max(radii.z, 1e-4f)).normalized;
                    Vector3 wp = m.MultiplyPoint3x4(p);
                    Vector3 wn = m.MultiplyVector(n).normalized;
                    Add(wp, wn, Tile > 0f ? new Vector2(s / (float) segments * 4f, r / (float) rings * 2f) : uv);
                }
            }

            int row = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int i0 = start + r * row + s;
                    int i1 = i0 + 1;
                    int i2 = i0 + row + 1;
                    int i3 = i0 + row;
                    Quad(i0, i1, i2, i3);
                }
            }
        }

        /// <summary>A flat outline (XY plane) extruded along local Z, centred on Z = 0.</summary>
        public void Extrude(Matrix4x4 m, IList<Vector2> outline, float depth, Vector2 uv = default,
            Vector2? backUv = null)
        {
            int n = outline.Count;
            Vector2 centre = Vector2.zero;
            foreach (var p in outline)
            {
                centre += p;
            }

            centre /= n;
            float hz = depth * 0.5f;
            for (int face = 0; face < 2; face++)
            {
                float z = face == 0 ? -hz : hz;
                Vector3 ln = face == 0 ? Vector3.back : Vector3.forward;
                Vector3 wn = m.MultiplyVector(ln).normalized;
                Vector2 fuv = face == 1 && backUv.HasValue ? backUv.Value : uv;
                int c = Add(m.MultiplyPoint3x4(new Vector3(centre.x, centre.y, z)), wn, fuv);
                int first = _v.Count;
                for (int i = 0; i < n; i++)
                {
                    Add(m.MultiplyPoint3x4(new Vector3(outline[i].x, outline[i].y, z)), wn, fuv);
                }

                for (int i = 0; i < n; i++)
                {
                    Tri(c, first + i, first + (i + 1) % n);
                }
            }

            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = outline[i], p1 = outline[(i + 1) % n];
                Vector2 e = p1 - p0;
                Vector3 ln = new Vector3(e.y, -e.x, 0).normalized;
                Vector2 mid = (p0 + p1) * 0.5f;
                if (Vector2.Dot(new Vector2(ln.x, ln.y), mid - centre) < 0f)
                {
                    ln = -ln;
                }

                Vector3 wn = m.MultiplyVector(ln).normalized;
                int a = Add(m.MultiplyPoint3x4(new Vector3(p0.x, p0.y, -hz)), wn, uv);
                int b = Add(m.MultiplyPoint3x4(new Vector3(p1.x, p1.y, -hz)), wn, uv);
                int c2 = Add(m.MultiplyPoint3x4(new Vector3(p1.x, p1.y, hz)), wn, uv);
                int d = Add(m.MultiplyPoint3x4(new Vector3(p0.x, p0.y, hz)), wn, uv);
                Quad(a, b, c2, d);
            }
        }

        /// <summary>
        /// A polyline in the XY plane swept along Z from <paramref name="z0"/> to <paramref name="z1"/> (a vault or an arch).
        /// Normals face the <paramref name="inside"/> point.
        /// </summary>
        public void Sweep(Matrix4x4 m, IList<Vector2> profile, float z0, float z1, Vector2 inside, Vector2 uv = default)
        {
            int n = profile.Count;
            int start = _v.Count;
            float along = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = profile[Mathf.Max(0, i - 1)], next = profile[Mathf.Min(n - 1, i + 1)];
                Vector2 t = (next - prev).normalized;
                Vector2 nn = new Vector2(-t.y, t.x);
                if (Vector2.Dot(nn, inside - profile[i]) < 0f)
                {
                    nn = -nn;
                }

                if (i > 0)
                {
                    along += Vector2.Distance(profile[i], profile[i - 1]);
                }

                Vector3 wn = m.MultiplyVector(new Vector3(nn.x, nn.y, 0)).normalized;
                foreach (float z in new[] { z0, z1 })
                {
                    Vector3 wp = m.MultiplyPoint3x4(new Vector3(profile[i].x, profile[i].y, z));
                    Add(wp, wn, Tile > 0f ? new Vector2(along / Tile, z / Tile) : uv);
                }
            }

            for (int i = 0; i < n - 1; i++)
            {
                int a = start + i * 2;
                Quad(a, a + 1, a + 3, a + 2);
            }
        }

        /// <summary>A grid surface displaced by a height function (x along U, y along V), facing local -Z.</summary>
        public void Surface(Matrix4x4 m, Vector2 size, int cellsX, int cellsY, System.Func<float, float, float> depthAt,
            Vector2 uv = default)
        {
            int start = _v.Count;
            for (int y = 0; y <= cellsY; y++)
            {
                for (int x = 0; x <= cellsX; x++)
                {
                    float fx = x / (float) cellsX, fy = y / (float) cellsY;
                    float px = (fx - 0.5f) * size.x, py = (fy - 0.5f) * size.y;
                    float d = depthAt(px, py);
                    float e = 0.01f;
                    float dx = (depthAt(px + e, py) - depthAt(px - e, py)) / (2 * e);
                    float dy = (depthAt(px, py + e) - depthAt(px, py - e)) / (2 * e);
                    Vector3 ln = new Vector3(dx, dy, -1f).normalized;
                    Vector3 lp = new Vector3(px, py, d);
                    Vector3 wp = m.MultiplyPoint3x4(lp);
                    Vector2 u = Tile > 0f ? new Vector2(px / Tile, py / Tile) : uv;
                    Add(wp, m.MultiplyVector(ln).normalized, u);
                }
            }

            int row = cellsX + 1;
            for (int y = 0; y < cellsY; y++)
            {
                for (int x = 0; x < cellsX; x++)
                {
                    int i0 = start + y * row + x;
                    Quad(i0, i0 + 1, i0 + row + 1, i0 + row);
                }
            }
        }

        /// <summary>Copies another mesh in, transformed; its UVs are replaced by <paramref name="uv"/> when given.</summary>
        public void Append(Mesh src, Matrix4x4 m, Vector2? uv = null)
        {
            var verts = src.vertices;
            var norms = src.normals;
            var uvs = src.uv;
            int start = _v.Count;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 n = norms.Length == verts.Length ? m.MultiplyVector(norms[i]).normalized : Vector3.up;
                Vector2 u = uv ?? (uvs.Length == verts.Length ? uvs[i] : Vector2.zero);
                Add(m.MultiplyPoint3x4(verts[i]), n, u);
            }

            var tris = src.triangles;
            for (int i = 0; i < tris.Length; i++)
            {
                _t.Add(start + tris[i]);
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_v.Count > 65000)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(_v);
            mesh.SetNormals(_n);
            mesh.SetUVs(0, _u);
            mesh.SetTriangles(_t, 0, true);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
