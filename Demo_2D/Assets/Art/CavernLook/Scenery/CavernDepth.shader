Shader "Mossy Cavern/Scenery depth"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ShadowTone ("Shadow", Color) = (0.02, 0.18, 0.22, 1)
        _MiddleTone ("Foliage", Color) = (0.06, 0.36, 0.38, 1)
        _LightTone ("Leaf tips", Color) = (0.3, 0.6, 0.54, 1)
        _OriginalBlend ("Preserve albedo", Range(0,1)) = 0
        _Softness ("Depth softness in pixels", Range(0,4)) = 0
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment CavernFragment
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            fixed4 _ShadowTone, _MiddleTone, _LightTone;
            half _OriginalBlend;
            half _Softness;
            fixed4 CavernFragment(v2f input) : SV_Target
            {
                fixed4 source = SampleSpriteTexture(input.texcoord);
                if (_Softness > 0.01)
                {
                    float2 dx = ddx(input.texcoord) * _Softness;
                    float2 dy = ddy(input.texcoord) * _Softness;
                    source = source * 0.24 +
                        (SampleSpriteTexture(input.texcoord + dx) + SampleSpriteTexture(input.texcoord - dx) +
                         SampleSpriteTexture(input.texcoord + dy) + SampleSpriteTexture(input.texcoord - dy)) * 0.12 +
                        (SampleSpriteTexture(input.texcoord + dx + dy) + SampleSpriteTexture(input.texcoord - dx - dy) +
                         SampleSpriteTexture(input.texcoord + dx - dy) + SampleSpriteTexture(input.texcoord - dx + dy)) * 0.07;
                }
                half3 src = source.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    src = LinearToGammaSpace(src);
                #endif
                half value = dot(src, half3(0.26, 0.62, 0.12));
                half3 low = lerp(_ShadowTone.rgb, _MiddleTone.rgb, saturate(value / 0.38));
                half3 color = lerp(low, _LightTone.rgb, smoothstep(0.28, 0.86, value));
                half3 raisedAlbedo = source.rgb * (1.0 - _ShadowTone.rgb) + _ShadowTone.rgb;
                color = lerp(color, raisedAlbedo, _OriginalBlend);
                fixed alpha = source.a * input.color.a;
                return fixed4(color * input.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
