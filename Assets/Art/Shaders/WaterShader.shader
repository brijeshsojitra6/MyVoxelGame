Shader "Hytara/WaterShader"
{
    Properties
    {
        _StillTex ("Water Still (Spritesheet)", 2D) = "white" {}
        _FlowTex ("Water Flow (Spritesheet)", 2D) = "white" {}
        _OverlayTex ("Water Overlay", 2D) = "white" {}
        _Color ("Water Tint", Color) = (0.15, 0.45, 0.85, 0.72)
        
        // Animation
        _FrameCount ("Still Frame Count", Float) = 32
        _FlowFrameCount ("Flow Frame Count", Float) = 32
        _AnimSpeed ("Animation Speed (FPS)", Float) = 16
        _FlowSpeed ("Flow Scroll Speed", Float) = 0.3
        
        // Waves
        _WaveSpeed ("Wave Speed", Float) = 1.2
        _WaveHeight ("Wave Height", Float) = 0.06
        _WaveFrequency ("Wave Frequency", Float) = 2.5
        
        // Overlay
        _OverlayStrength ("Overlay Strength", Range(0,1)) = 0.35
        _OverlayScrollX ("Overlay Scroll X", Float) = 0.04
        _OverlayScrollY ("Overlay Scroll Y", Float) = 0.02
    }
    
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
            };

            sampler2D _StillTex;
            float4 _StillTex_ST;
            sampler2D _FlowTex;
            float4 _FlowTex_ST;
            sampler2D _OverlayTex;
            float4 _OverlayTex_ST;
            
            float4 _Color;
            float _FrameCount;
            float _FlowFrameCount;
            float _AnimSpeed;
            float _FlowSpeed;
            float _WaveSpeed;
            float _WaveHeight;
            float _WaveFrequency;
            float _OverlayStrength;
            float _OverlayScrollX;
            float _OverlayScrollY;

            v2f vert (appdata v)
            {
                v2f o;
                
                // Use WORLD position for waves so they are seamless across chunks
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                
                // Gentle wave animation on Y axis (removed to prevent gaps at chunk borders and terrain intersections)
                // float wave1 = sin(_Time.y * _WaveSpeed + worldPos.x * _WaveFrequency) * _WaveHeight;
                // float wave2 = sin(_Time.y * _WaveSpeed * 0.7 + worldPos.z * _WaveFrequency * 1.3) * _WaveHeight * 0.5;
                // float wave3 = cos(_Time.y * _WaveSpeed * 0.4 + (worldPos.x + worldPos.z) * _WaveFrequency * 0.6) * _WaveHeight * 0.25;
                // v.vertex.y += wave1 + wave2 + wave3;
                
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            // Sample a frame from a vertical spritesheet
            // Spritesheet is a vertical strip: each frame is 1 tile wide, stacked vertically
            // Frame 0 is at top, frame N-1 is at bottom
            fixed4 SampleSpritesheet(sampler2D tex, float2 uv, float frameCount, float frame)
            {
                // Fractional frame for lerp between two frames
                float frameFloor = floor(frame);
                float frameFrac = frame - frameFloor;
                
                float frameA = fmod(frameFloor, frameCount);
                float frameB = fmod(frameFloor + 1.0, frameCount);
                
                // Each frame occupies 1/frameCount of the vertical texture space
                float frameHeight = 1.0 / frameCount;
                
                // Frame A UVs
                float2 uvA;
                uvA.x = uv.x;
                uvA.y = uv.y * frameHeight + (1.0 - (frameA + 1.0) * frameHeight);
                
                // Frame B UVs  
                float2 uvB;
                uvB.x = uv.x;
                uvB.y = uv.y * frameHeight + (1.0 - (frameB + 1.0) * frameHeight);
                
                fixed4 colA = tex2D(tex, uvA);
                fixed4 colB = tex2D(tex, uvB);
                
                return lerp(colA, colB, frameFrac);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Current animation frame (continuous for smooth interpolation)
                float animTime = _Time.y * _AnimSpeed;
                
                // --- Layer 1: Still water (animated spritesheet) ---
                // Tile the UV to repeat per block face
                float2 stillUV = frac(i.uv);
                fixed4 stillColor = SampleSpritesheet(_StillTex, stillUV, _FrameCount, animTime);
                
                // --- Layer 2: Flow texture (scrolling + animated) ---
                float2 flowUV = frac(i.uv);
                flowUV.y += _Time.y * _FlowSpeed; // Scroll downward
                flowUV = frac(flowUV);
                float flowFrame = fmod(animTime * 0.8, _FlowFrameCount); // Slightly different speed
                fixed4 flowColor = SampleSpritesheet(_FlowTex, flowUV, _FlowFrameCount, flowFrame);
                
                // --- Layer 3: Overlay (slow scroll for depth) ---
                float2 overlayUV = frac(i.uv);
                overlayUV.x += _Time.y * _OverlayScrollX;
                overlayUV.y += _Time.y * _OverlayScrollY;
                overlayUV = frac(overlayUV);
                fixed4 overlayColor = tex2D(_OverlayTex, overlayUV);
                
                // --- Composite ---
                // Base: blend still + flow
                fixed4 baseColor;
                baseColor.rgb = lerp(stillColor.rgb, flowColor.rgb, 0.4);
                baseColor.a = max(stillColor.a, flowColor.a);
                
                // Add overlay
                baseColor.rgb = lerp(baseColor.rgb, overlayColor.rgb, _OverlayStrength * overlayColor.a);
                
                // Apply water tint
                fixed4 finalColor;
                finalColor.rgb = baseColor.rgb * _Color.rgb * 1.8; // Brighten slightly
                finalColor.a = _Color.a;
                
                // Slight edge darkening based on view angle for depth feel
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float fresnel = 1.0 - saturate(dot(normalize(i.worldNormal), viewDir));
                finalColor.a = lerp(finalColor.a, min(finalColor.a + 0.15, 0.92), fresnel * fresnel);
                
                return finalColor;
            }
            ENDCG
        }
    }
    Fallback "Transparent/Diffuse"
}
