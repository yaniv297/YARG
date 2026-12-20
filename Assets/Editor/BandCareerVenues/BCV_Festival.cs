using UnityEngine;

namespace BandCareerVenues
{
    /// <summary>The outdoor festival: a field at night, a roofed main stage with wings and screens, flags, tents and trees.</summary>
    public static class BCV_Festival
    {
        private static Vector2 T(int thing) => BCV_Art.ThingUv(thing);

        public static void Build(VenueContext c)
        {
            var s = c.S;
            var r = c.Rng;
            float hw = s.StageW * 0.5f;
            var grass = BCV_Art.Tex(s.Floor, s.FloorTint, 0.1f, 0.8f);
            c.Tex(grass, 3f).BoxMinMax(new Vector3(-160, -0.3f, -160), new Vector3(160, 0, 160));

            // Sky
            var sky = new MeshBuilder();
            sky.Ellipsoid(Matrix4x4.Translate(new Vector3(0, -20, 0)), new Vector3(420, 260, 420), 32, 16, default, -15f, 90f);
            c.Obj(c.Set, "Sky", sky, BCV_Art.Sky(new Color(0.008f, 0.012f, 0.04f), new Color(0.08f, 0.06f, 0.16f), new Color(0.35f, 0.14f, 0.12f)));

            // Stage structure: towers, roof, wings and a black back
            var gear = c.Gear;
            float roofY = s.StageH + 13f;
            float x0 = -hw - 1.2f, x1 = hw + 1.2f, zf = c.ZFront + 0.4f, zb = c.ZBack + 0.3f;
            foreach (var p in new[] { new Vector3(x0, 0, zf), new Vector3(x1, 0, zf), new Vector3(x0, 0, zb), new Vector3(x1, 0, zb) })
            {
                BCV_Props.Truss(gear, p, p + Vector3.up * roofY, 0.5f);
            }

            BCV_Props.Truss(gear, new Vector3(x0, roofY, zf), new Vector3(x1, roofY, zf), 0.6f);
            BCV_Props.Truss(gear, new Vector3(x0, roofY, zb), new Vector3(x1, roofY, zb), 0.6f);
            BCV_Props.Truss(gear, new Vector3(x0, roofY, zf), new Vector3(x0, roofY, zb), 0.6f);
            BCV_Props.Truss(gear, new Vector3(x1, roofY, zf), new Vector3(x1, roofY, zb), 0.6f);
            var black = BCV_Art.Solid(new Color(0.02f, 0.02f, 0.025f), 0.1f);
            var roof = new MeshBuilder();
            roof.Box(Matrix4x4.TRS(new Vector3(0, roofY + 1.6f, (zf + zb) * 0.5f), Quaternion.Euler(-6, 0, 0), Vector3.one),
                new Vector3(s.StageW + 5f, 0.4f, s.StageD + 5f));
            roof.BoxMinMax(new Vector3(x0 - 0.5f, 0, zb), new Vector3(x1 + 0.5f, roofY + 1.5f, zb + 0.4f));
            // Wings either side for the PA and screens
            foreach (int side in new[] { -1, 1 })
            {
                float wx0 = side < 0 ? x0 - 8f : x1, wx1 = side < 0 ? x0 : x1 + 8f;
                roof.BoxMinMax(new Vector3(wx0, 0, zf + 1f), new Vector3(wx1, roofY - 1.5f, zb));
                // Scaffold lines on the wing front
                for (float y = 2f; y < roofY - 1.5f; y += 2f)
                {
                    gear.Tube(new Vector3(wx0, y, zf + 0.95f), new Vector3(wx1, y, zf + 0.95f), 0.03f, 0.03f, 6, false, T(BCV_Art.Thing.Chrome));
                }

                // Big side screen on the wing
                float sw = 7.2f, sh = sw * 9f / 16f;
                var screen = new MeshBuilder();
                screen.Plane(Matrix4x4.Translate(new Vector3((wx0 + wx1) * 0.5f, s.StageH + 3.2f + sh * 0.5f, zf + 0.85f)), new Vector2(sw, sh));
                c.Obj(c.Set, "WingScreen", screen, BCV_Art.Screen(16f / 9f));
                // Banners down the wing edge
                c.Matte.BoxMinMax(new Vector3(side < 0 ? wx0 : wx1 - 0.9f, 1f, zf + 0.9f), new Vector3(side < 0 ? wx0 + 0.9f : wx1, roofY - 3f, zf + 0.92f),
                    BCV_Art.TopUv(side < 0 ? 16 : 21));
            }

            c.Obj(c.Set, "StageShell", roof, black);
            c.Block(x0 - 8.5f, zf - 0.5f, x1 + 8.5f, zb + 1f);

            // Barrier and pit
            BCV_Props.Barrier(gear, new Vector3(-hw - 6f, 0, c.ZFront - 1.8f), new Vector3(hw + 6f, 0, c.ZFront - 1.8f));
            c.Block(-hw - 7f, c.ZFront - 2.2f, hw + 7f, c.ZFront);

            // Delay towers with lights
            foreach (int side in new[] { -1, 1 })
            {
                var p = new Vector3(side * 13f, 0, c.ZFront - 24f);
                BCV_Props.Truss(gear, p, p + Vector3.up * 11f, 0.45f);
                BCV_Props.LineArray(gear, Matrix4x4.TRS(p + new Vector3(0, 10.5f, 0.3f), Quaternion.Euler(0, 180, 0), Vector3.one), 5, 0.9f);
                for (int i = 0; i < 4; i++)
                {
                    BCV_Props.ParCan(gear, c.Glow(s.Key * 2f), p + new Vector3(-0.6f + i * 0.4f, 11.3f, 0.4f),
                        new Vector3(0, s.StageH + 1.5f, c.ZFront + 4f));
                }

                c.Block(p.x - 1.2f, p.z - 1.2f, p.x + 1.2f, p.z + 1.2f);
            }

            // Front of house tent
            var foh = new Vector3(0, 0, c.ZFront - 30f);
            c.Tex(BCV_Art.Tex("black_painted_planks", new Color(0.3f, 0.3f, 0.3f)), 1.5f).BoxMinMax(foh + new Vector3(-3f, 0, -2.2f), foh + new Vector3(3f, 0.4f, 2.2f));
            gear.Box(Matrix4x4.Translate(foh + new Vector3(0, 1.0f, 0.6f)), new Vector3(3.6f, 0.9f, 0.8f), T(BCV_Art.Thing.Black));
            foreach (var corner in new[] { new Vector3(-3f, 0, -2.2f), new Vector3(3f, 0, -2.2f), new Vector3(-3f, 0, 2.2f), new Vector3(3f, 0, 2.2f) })
            {
                gear.Tube(foh + corner, foh + corner + Vector3.up * 3.2f, 0.05f, 0.05f, 6, false, T(BCV_Art.Thing.Chrome));
            }

            c.Matte.Box(Matrix4x4.Translate(foh + new Vector3(0, 3.3f, 0)), new Vector3(6.4f, 0.15f, 4.8f), T(BCV_Art.Thing.White));
            c.Glow(new Color(0.6f, 1.2f, 2.4f)).Box(Matrix4x4.TRS(foh + new Vector3(0, 1.6f, 0.9f), Quaternion.Euler(-10, 0, 0), Vector3.one), new Vector3(1.4f, 0.4f, 0.03f));
            c.Block(foh.x - 3.6f, foh.z - 2.8f, foh.x + 3.6f, foh.z + 2.8f);

            // Flags on poles over the crowd
            for (int i = 0; i < 12; i++)
            {
                var p = new Vector3(r.Range(-20f, 20f), 0, c.ZFront - r.Range(8f, 42f));
                if (c.Blocked(new Vector2(p.x, p.z), 0.5f))
                {
                    continue;
                }

                float h = r.Range(5f, 7.5f);
                gear.Tube(p, p + Vector3.up * h, 0.025f, 0.02f, 5, false, T(BCV_Art.Thing.Chrome));
                var flag = Matrix4x4.TRS(p + new Vector3(0.45f, h - 0.4f, 0), Quaternion.Euler(0, r.Range(-30f, 30f), r.Range(-8f, 8f)), Vector3.one);
                c.Matte.Box(flag, new Vector3(0.9f, 0.6f, 0.01f), BCV_Art.TopUv(r.Range(16, 26)));
            }

            // Tents, food stalls and trees around the field
            for (int i = 0; i < 26; i++)
            {
                float ang = r.Range(-150f, 150f) * Mathf.Deg2Rad;
                float dist = r.Range(70f, 95f);
                var p = new Vector3(Mathf.Sin(ang) * dist, 0, c.ZFront - 20f - Mathf.Cos(ang) * dist * 0.8f);
                if (p.z > c.ZFront - 5f && Mathf.Abs(p.x) < 30f)
                {
                    continue;
                }

                float h = r.Range(4f, 8f);
                int col = r.Range(16, 32);
                gear.Tube(p, p + Vector3.up * h, h * 0.55f, 0.05f, 8, true, BCV_Art.TopUv(col));
                gear.Tube(p + Vector3.up * h * 0.25f, p + Vector3.up * h * 0.35f, h * 0.43f, h * 0.38f, 8, false, T(BCV_Art.Thing.White));
            }

            for (int i = 0; i < 8; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                var p = new Vector3(side * r.Range(32f, 40f), 0, c.ZFront - r.Range(10f, 45f));
                float yaw = side * -90f + r.Range(-10f, 10f);
                var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0), Vector3.one);
                c.Matte.Box(m * Matrix4x4.Translate(new Vector3(0, 1.4f, 0)), new Vector3(4.5f, 2.6f, 2.2f), BCV_Art.TopUv(r.Range(0, 16)));
                c.Glow(new Color(3f, 2.2f, 1.2f)).Box(m * Matrix4x4.Translate(new Vector3(0, 1.6f, 1.11f)), new Vector3(2.6f, 0.9f, 0.02f));
                Vector2 wire = T(BCV_Art.Thing.Black);
                BCV_Room.Catenary(c, p + Vector3.up * 3f, p + Vector3.up * 3f + new Vector3(0, 0, side * 0f + 7f), 0.6f, c.Glow(new Color(4f, 2.4f, 1f)), wire);
            }

            var dark = T(BCV_Art.Thing.Green);
            for (int i = 0; i < 120; i++)
            {
                float ang = r.Range(0f, 360f) * Mathf.Deg2Rad;
                float dist = r.Range(115f, 150f);
                var p = new Vector3(Mathf.Sin(ang) * dist, 0, Mathf.Cos(ang) * dist);
                float h = r.Range(8f, 18f);
                c.Matte.Tube(p, p + Vector3.up * h, h * 0.32f, 0.1f, 6, true, dark);
            }

            c.AudienceBack = c.ZFront - 48f;
        }
    }
}
