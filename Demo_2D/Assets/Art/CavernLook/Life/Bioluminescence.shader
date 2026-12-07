Shader "Mossy Cavern/Bioluminescence"
{
    Properties
    {
        [PerRendererData] _MainTex ("Glow sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Intensity ("Intensity", Range(0,4)) = 1.6
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True"}
        Cull Off ZWrite Off Lighting Off
        Blend One One
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Glow
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            half _Intensity;
            half4 Glow(v2f i) : SV_Target
            {
                half4 tex = SampleSpriteTexture(i.texcoord);
                return half4(tex.rgb * i.color.rgb * (tex.a * i.color.a * _Intensity), 0);
            }
            ENDCG
        }
    }
}
