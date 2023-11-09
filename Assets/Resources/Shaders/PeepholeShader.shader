// This shader is modified from: https://forum.unity.com/threads/object-revealed-by-light.1401640/

Shader "Peephole Shader"
{
	Properties
	{
		_Color("Color", Color) = (1,1,1,1)
		_MainTex("Albedo (RGB)", 2D) = "white" {}
		_Glossiness("Smoothness", Range(0,1)) = 0.5
		_Metallic("Metallic", Range(0,1)) = 0.0
		_LightDirection("Light Direction", Vector) = (0,0,1,0)
		_LightPosition("Light Position", Vector) = (0,0,0,0)
		_LightAngle("Light Angle", Range(0,180)) = 45
		_StrengthScalor("Strength", Float) = 50
	}

	SubShader
	{
		Tags{ "RenderType" = "Transparent" "Queue" = "Transparent" }
		Blend SrcAlpha OneMinusSrcAlpha
		LOD 200
		CGPROGRAM

#pragma surface SurfaceReveal Standard fullforwardshadows alpha:fade
#pragma target 3.0

		sampler2D _MainTex;

		struct Input
		{
			float2 uv_MainTex;
			float3 worldPos;
		};

		half   _Glossiness;
		half   _Metallic;
		fixed4 _Color;
		float4 _LightPosition;
		float4 _LightDirection;
		float  _LightAngle;
		float  _StrengthScalor;

		void SurfaceReveal(Input input, inout SurfaceOutputStandard R)
		{ 
			float3 Dir      = normalize(_LightPosition - input.worldPos);
			float  Scale    = dot(Dir, _LightDirection);
			float  Strength = Scale - cos(_LightAngle * (3.14 / 360.0));
			Strength        = min(max(Strength * _StrengthScalor, 0), 1);
			fixed4 RC       = tex2D(_MainTex, input.uv_MainTex) * _Color;
			R.Albedo        = RC.rgb;
			R.Emission      = RC.rgb * RC.a * Strength;
			R.Metallic      = _Metallic;
			R.Smoothness    = _Glossiness;
			R.Alpha         = Strength * RC.a;
		}
	ENDCG
	}

	FallBack "Diffuse"
}