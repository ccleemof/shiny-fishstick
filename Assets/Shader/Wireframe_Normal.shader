Shader "Wireframe/Normal"
{
    Properties
    {
        _BackColor ("Back color", Vector) = (0,0,0,1)
        _LineColor ("Line color", Vector) = (0,0,0,1)
        _LineSize  ("Line size (World Units)", Float) = 0.02
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        Pass
        {
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag

            float4x4 unity_ObjectToWorld;
            float4x4 unity_MatrixVP;

            float4 _BackColor;
            float4 _LineColor;
            float _LineSize;

            struct Vertex_Stage_Input
            {
                float4 pos : POSITION;
                uint vid : SV_VertexID;
            };

            struct Vertex_Stage_Output
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 bary : TEXCOORD1;
                float3 altitude : TEXCOORD2;
            };

            Vertex_Stage_Output vert(Vertex_Stage_Input IN)
            {
                Vertex_Stage_Output OUT;

                OUT.worldPos = mul(
                    unity_ObjectToWorld,
                    IN.pos
                ).xyz;

                OUT.pos = mul(
                    unity_MatrixVP,
                    float4(OUT.worldPos, 1.0)
                );

                OUT.bary = 0;
                OUT.altitude = 0;

                return OUT;
            }

            [maxvertexcount(3)]
            void geom(
                triangle Vertex_Stage_Output IN[3],
                inout TriangleStream<Vertex_Stage_Output> triStream
            )
            {
                float3 p0 = IN[0].worldPos;
                float3 p1 = IN[1].worldPos;
                float3 p2 = IN[2].worldPos;

                float3 e01 = p1 - p0;
                float3 e02 = p2 - p0;

                float area2 = length(cross(e01, e02));

                float h0 = area2 / max(length(p2 - p1), 1e-6);
                float h1 = area2 / max(length(p2 - p0), 1e-6);
                float h2 = area2 / max(length(p1 - p0), 1e-6);

                Vertex_Stage_Output V;

                V = IN[0];
                V.bary = float3(1, 0, 0);
                V.altitude = float3(h0, 0, 0);
                triStream.Append(V);

                V = IN[1];
                V.bary = float3(0, 1, 0);
                V.altitude = float3(0, h1, 0);
                triStream.Append(V);

                V = IN[2];
                V.bary = float3(0, 0, 1);
                V.altitude = float3(0, 0, h2);
                triStream.Append(V);
            }

            float4 frag(Vertex_Stage_Output IN) : SV_TARGET
            {
                float3 edgeDistance = IN.bary * IN.altitude;

                float d = min(
                    edgeDistance.x,
                    min(edgeDistance.y, edgeDistance.z)
                );

                // one pixel of AA around the world-space boundary
                float aa = max(fwidth(d), 1e-6);

                float edgeMask = 1.0 - smoothstep(
                    _LineSize - aa,
                    _LineSize + aa,
                    d
                );

                return lerp(
                    _BackColor,
                    _LineColor,
                    edgeMask
                );
            }

            ENDHLSL
        }
    }
}