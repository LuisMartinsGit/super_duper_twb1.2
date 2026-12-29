// Every thing in its own flat colour: what BacklogCheck compares a click with. Editor only.
Shader "Hidden/TWB/Editor/Flat Id"
{
    SubShader
    {
        Pass
        {
            ZWrite On ZTest LEqual Cull Off
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float4 _Id;
            float4 Vert(float4 p : POSITION) : SV_POSITION { return UnityObjectToClipPos(p); }
            float4 Frag() : SV_Target { return _Id; }
            ENDCG
        }
    }
}
