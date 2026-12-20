using System.IO;
using UnityEditor;
using UnityEngine;

namespace BandCareerVenues
{
    /// <summary>
    /// The few shaders the venues need that URP's Lit can't do: light beams, LED screens that show the song's album art,
    /// a night sky and plain glowing surfaces. They are written into the art folder from here, so the generator is the
    /// only source. Shaders can ship inside a venue bundle; scripts can't.
    /// </summary>
    public static class BCV_Shaders
    {
        public const string Folder = "Assets/BandCareerVenueArt/Shaders";

        public const string Beam = "BandCareer/Beam";
        public const string Screen = "BandCareer/Screen";
        public const string Sky = "BandCareer/Sky";
        public const string Glow = "BandCareer/Glow";
        public const string Smoke = "BandCareer/Smoke";
        public const string Spark = "BandCareer/Spark";

        private const string BeamSource = @"// Band Career venue generator: a soft additive light beam. uv.y runs from the lamp (0) to the far end (1).
Shader ""BandCareer/Beam""
{
    Properties
    {
        [HDR] _Color (""Colour"", Color) = (1, 0.8, 0.6, 1)
        _Intensity (""Intensity"", Float) = 0.35
        _Pulse (""Beat pulse"", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { ""RenderType"" = ""Transparent"" ""Queue"" = ""Transparent+10"" ""IgnoreProjector"" = ""True"" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""UnityCG.cginc""
            #include ""Assets/Art/Shaders/gamestate.hlsl""
            float4 _Color;
            float _Intensity;
            float _Pulse;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; };
            v2f vert (appdata_base i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = i.texcoord.xy;
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz);
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float along = pow(saturate(1 - i.uv.y), 1.6);
                float edge = pow(saturate(abs(dot(normalize(i.n), normalize(i.v)))), 2.0);
                float beat = 1 - YargGameState(8);
                float pulse = 1 + _Pulse * beat * beat * beat;
                return float4(_Color.rgb * (_Intensity * along * edge * pulse), 1);
            }
            ENDCG
        }
    }
}
";

        private const string ScreenSource = @"// Band Career venue generator: an LED wall. Shows the song's album art (set by YARG at load) with a pixel grid,
// pulsing a little on the beat.
Shader ""BandCareer/Screen""
{
    Properties
    {
        _Yarg_AlbumCover (""Album art"", 2D) = ""white"" {}
        [HDR] _Tint (""Tint"", Color) = (1.4, 1.4, 1.4, 1)
        _Pixels (""LED pixels across"", Float) = 96
        _Aspect (""Screen aspect (w/h)"", Float) = 1.7778
    }
    SubShader
    {
        Tags { ""RenderType"" = ""Opaque"" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""UnityCG.cginc""
            #include ""Assets/Art/Shaders/gamestate.hlsl""
            sampler2D _Yarg_AlbumCover;
            float4 _Tint;
            float _Pixels;
            float _Aspect;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord.xy; return o; }
            float4 frag (v2f i) : SV_Target
            {
                // Square album art centred on a wide screen, mirrored and dimmed at the sides
                float2 uv = i.uv;
                float x = (uv.x - 0.5) * _Aspect + 0.5;
                float side = step(x, 0) + step(1, x);
                float2 art = float2(frac(x), uv.y);
                float2 grid = float2(_Pixels, _Pixels / _Aspect);
                float2 cell = floor(uv * grid) + 0.5;
                float2 local = frac(uv * grid) - 0.5;
                float dotMask = saturate(1.6 - length(local) * 2.6);
                float2 cellUv = cell / grid;
                float cx = (cellUv.x - 0.5) * _Aspect + 0.5;
                float3 col = tex2D(_Yarg_AlbumCover, float2(frac(cx), cellUv.y)).rgb;
                col *= lerp(1, 0.35, side);
                float beat = 1 - YargGameState(8);
                col *= 0.85 + 0.3 * beat * beat;
                return float4(col * _Tint.rgb * (0.25 + 0.75 * dotMask), 1);
            }
            ENDCG
        }
    }
}
";

        private const string SkySource = @"// Band Career venue generator: inside of a sky dome, a gradient with a few stars.
Shader ""BandCareer/Sky""
{
    Properties
    {
        _Zenith (""Zenith"", Color) = (0.01, 0.015, 0.05, 1)
        _Horizon (""Horizon"", Color) = (0.12, 0.08, 0.2, 1)
        _Glow (""Horizon glow"", Color) = (0.5, 0.2, 0.15, 1)
        _Stars (""Stars"", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { ""RenderType"" = ""Opaque"" ""Queue"" = ""Geometry+500"" }
        Pass
        {
            Cull Front
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""UnityCG.cginc""
            float4 _Zenith, _Horizon, _Glow;
            float _Stars;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.dir = normalize(i.vertex.xyz); return o; }
            float hash (float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float4 frag (v2f i) : SV_Target
            {
                float h = saturate(i.dir.y);
                float3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(h, 0.45));
                col += _Glow.rgb * pow(saturate(1 - h * 5), 3);
                float3 cell = floor(i.dir * 220);
                float s = hash(cell);
                col += step(0.9965, s) * _Stars * saturate(h * 4) * (0.6 + 0.4 * hash(cell + 7));
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
";

        private const string GlowSource = @"// Band Career venue generator: a plain glowing surface (neon, lamp lenses, LED strips, exit signs).
Shader ""BandCareer/Glow""
{
    Properties
    {
        [HDR] _Color (""Colour"", Color) = (1, 1, 1, 1)
        _Pulse (""Beat pulse"", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { ""RenderType"" = ""Opaque"" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""UnityCG.cginc""
            #include ""Assets/Art/Shaders/gamestate.hlsl""
            float4 _Color;
            float _Pulse;
            float4 vert (float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            float4 frag () : SV_Target
            {
                float beat = 1 - YargGameState(8);
                return float4(_Color.rgb * (1 + _Pulse * (beat * beat - 0.5)), 1);
            }
            ENDCG
        }
    }
}
";

        private const string ParticleTemplate = @"// Band Career venue generator: soft round particles ({0}).
Shader ""BandCareer/{1}""
{{
    Properties
    {{
        _MainTex (""Texture"", 2D) = ""white"" {{}}
        [HDR] _Color (""Colour"", Color) = (1, 1, 1, 1)
    }}
    SubShader
    {{
        Tags {{ ""RenderType"" = ""Transparent"" ""Queue"" = ""Transparent"" ""IgnoreProjector"" = ""True"" }}
        Pass
        {{
            Blend {2}
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""UnityCG.cginc""
            sampler2D _MainTex;
            float4 _Color;
            struct appdata {{ float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; }};
            struct v2f {{ float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; }};
            v2f vert (appdata i) {{ v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.color = i.color * _Color; o.uv = i.uv; return o; }}
            float4 frag (v2f i) : SV_Target
            {{
                float2 d = i.uv - 0.5;
                float a = saturate(1 - dot(d, d) * 4);
                a *= a;
                float4 c = i.color;
                return {3};
            }}
            ENDCG
        }}
    }}
}}
";

        /// <summary>Writes the shader files if they are missing or out of date. Returns true when something changed.</summary>
        public static bool Ensure()
        {
            Directory.CreateDirectory(Folder);
            bool changed = false;
            changed |= Write("BandCareerBeam.shader", BeamSource);
            changed |= Write("BandCareerScreen.shader", ScreenSource);
            changed |= Write("BandCareerSky.shader", SkySource);
            changed |= Write("BandCareerGlow.shader", GlowSource);
            changed |= Write("BandCareerSmoke.shader", string.Format(ParticleTemplate, "stage fog", "Smoke",
                "SrcAlpha OneMinusSrcAlpha", "float4(c.rgb, c.a * a)"));
            changed |= Write("BandCareerSpark.shader", string.Format(ParticleTemplate, "sparks", "Spark",
                "One One", "float4(c.rgb * c.a * a, 1)"));
            if (changed)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            return changed;
        }

        private static bool Write(string file, string source)
        {
            string path = Path.Combine(Folder, file);
            if (File.Exists(path) && File.ReadAllText(path) == source)
            {
                return false;
            }

            File.WriteAllText(path, source);
            return true;
        }

        public static Shader Find(string name)
        {
            var shader = Shader.Find(name);
            if (shader == null)
            {
                throw new System.InvalidOperationException("Shader not found: " + name);
            }

            return shader;
        }
    }
}
