Shader "Hidden/Folio/Print"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        int _Step;

        float3 ReadPixel(int2 p)
        {
            p = clamp(p, int2(0,0), int2(_BlitTexture_TexelSize.zw) - 1);
            return LOAD_TEXTURE2D_X(_BlitTexture, p).rgb;
        }

        float Value(float3 color)
        {
            return dot(color, float3(.299, .587, .114));
        }

        // Pick a color already present on one side of the edge. Averaging edge
        // colors here would turn the thin strokes into a fringe of grey dots.
        float4 Print(Varyings input) : SV_Target
        {
            int2 origin = int2(input.positionCS.xy) * _Step;
            int2 middle = origin + (_Step >> 1);
            float3 ink = ReadPixel(middle), paper = ink;
            float total = 0;
            int radius = max(1, _Step >> 1);
            [unroll]
            for (int y = -1; y <= 1; y++)
            {
                [unroll]
                for (int x = -1; x <= 1; x++)
                {
                    float3 sampleColor = ReadPixel(middle + int2(x, y) * radius);
                    if (Value(sampleColor) < Value(ink)) ink = sampleColor;
                    if (Value(sampleColor) > Value(paper)) paper = sampleColor;
                }
            }
            [loop]
            for (int j = 0; j < _Step; j++)
                [loop]
                for (int i = 0; i < _Step; i++)
                    total += Value(ReadPixel(origin + int2(i, j)));

            float luminance = total / (_Step * _Step);
            float3 color = ReadPixel(middle);
            float light = Value(paper);
            float dark = Value(ink);
            if (light - dark > .16)
            {
                // Give pale lettering on the bookmark the same weight as dark ink on vellum.
                float threshold = light + dark > .64 ? .64 : .38;
                color = luminance < lerp(dark, light, threshold) ? ink : paper;
            }

            // Store the completed frame as RGB8 with a fixed opaque alpha channel.
            return float4(saturate(color), 1);
        }

        float4 Expand(Varyings input) : SV_Target
        {
            uint2 cell = uint2(input.positionCS.xy) / uint(_Step);
            return float4(ReadPixel(int2(cell)), 1);
        }
        ENDHLSL

        Pass
        {
            Name "Print"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Print
            ENDHLSL
        }
        Pass
        {
            Name "Expand"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Expand
            ENDHLSL
        }
    }
}
