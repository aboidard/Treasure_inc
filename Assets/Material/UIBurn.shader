// A picture of the interface that burns: the fire starts around a point and eats the picture, pixel of art by pixel of
// art, with embers on its edge. _Burn goes from 0 (whole) to 1 (nothing left). _Grey takes its colors away, from 0 to 1.
// Used by SummonOffering.
Shader "Treasure Inc/UI Burn"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Burn ("Burn", Range(0, 1)) = 0
        _Grey ("Black and white", Range(0, 1)) = 0
        _Center ("Start of the fire (x, y: 0 to 1)", Vector) = (0.5, 0.53, 0, 0)
        _Pixels ("Pixels of art of the picture (x, y)", Vector) = (460, 700, 0, 0)
        _Ember ("Embers", Color) = (1, 0.42, 0.1, 1)
        _Hot ("Edge of the fire", Color) = (1, 0.93, 0.6, 1)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            fixed4 _Color, _Ember, _Hot;
            float4 _Center, _Pixels;
            float _Burn, _Grey;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x * 7.13);
            }

            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                    lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv) * i.color;
                float2 art = floor(i.uv * _Pixels.xy);
                float far = length((art - _Center.xy * _Pixels.xy) * float2(1.2, 1)) / _Pixels.y;
                float resist = far * 1.15 + 0.22 * noise(art / 17) + 0.1 * noise(art / 5);
                float left = resist - _Burn * 1.15;
                float burning = step(0.001, _Burn);
                // charred, then embers, then the bright edge, then nothing
                color.rgb *= lerp(1, saturate(left * 7), burning);
                color.rgb = lerp(color.rgb, _Ember.rgb, burning * step(left, 0.03));
                color.rgb = lerp(color.rgb, _Hot.rgb, burning * step(left, 0.012));
                color.a *= 1 - burning * step(left, 0);
                color.rgb = lerp(color.rgb, dot(color.rgb, float3(0.3, 0.59, 0.11)) * 1.25, _Grey);
                return color;
            }
            ENDCG
        }
    }
}
