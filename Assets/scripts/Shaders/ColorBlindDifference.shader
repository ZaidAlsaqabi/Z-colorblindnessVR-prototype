Shader "Hidden/ColorBlindDifference"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _ColorBlindTex ("Color Blind (RGB)", 2D) = "white" {}
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            
            uniform sampler2D _MainTex;
            uniform sampler2D _ColorBlindTex;
            
            fixed4 frag(v2f_img i) : COLOR
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                fixed4 cb = tex2D(_ColorBlindTex, i.uv);
                
                // Convert to grayscale
                fixed3 bw = fixed3(0.299, 0.587, 0.114);
                fixed gray = dot(c.rgb, bw);
                fixed3 bwColor = fixed3(gray, gray, gray);
                
                // Calculate difference
                fixed3 diff = abs(c.rgb - cb.rgb);
                fixed diffAmount = (diff.r + diff.g + diff.b) / 3.0;
                
                // Show grayscale with red tint for areas with high difference
                return fixed4(lerp(bwColor, fixed3(1, 0, 0), saturate(diffAmount * 2.0)), c.a);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
