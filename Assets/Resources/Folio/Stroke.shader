Shader "Hidden/Folio/Stroke"
{
    Properties
    {
        _MainTex ("Ink", 2D) = "white" {}
        _OrderTex ("Pen travel", 2D) = "black" {}
        _StencilComp ("Comparison", Float) = 8
        _Stencil ("Reference", Float) = 0
        _StencilOp ("Operation", Float) = 0
        _StencilWriteMask ("Write mask", Float) = 255
        _StencilReadMask ("Read mask", Float) = 255
        _ColorMask ("Channels", Float) = 15
        _ClipRect ("Clip", Vector) = (-32767,-32767,32767,32767)
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Clip alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex, _OrderTex;
            float4 _ClipRect;
            struct Fragment
            {
                float4 position : SV_POSITION;
                float2 local : TEXCOORD0;
                float3 ink : TEXCOORD1;
                half4 color : COLOR;
            };
            Fragment vert(float4 pos : POSITION, float2 uv : TEXCOORD0, float2 pen : TEXCOORD1, half4 color : COLOR)
            {
                Fragment o;
                o.position = UnityObjectToClipPos(pos);
                o.local = pos.xy;
                o.ink = float3(uv, pen.x);
                o.color = color;
                return o;
            }
            half4 frag(Fragment i) : SV_Target
            {
                half4 ink = tex2D(_MainTex, i.ink.xy) * i.color;
                float travel = tex2D(_OrderTex, i.ink.xy).r;
                ink.a *= step(travel, i.ink.z);
                #ifdef UNITY_UI_CLIP_RECT
                ink.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(ink.a - .001);
                #endif
                return ink;
            }
            ENDCG
        }
    }
}
