/*
 *  OuterGlowを適用するシェーダー
 */

Shader "Custom/OuterGlowShader"
{
    Properties
    {
        _Radius ("Radius (Pixels)", Range(0, 50)) = 25
        _Intensity ("Intensity", Range(0, 50)) = 25
        _Color ("Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline"}
        ZWrite Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        TEXTURE2D_X(_OuterGlowObjTexture); // Outer Glow の対象となるオブジェクトが描かれたテクスチャ
        TEXTURE2D_X(_OuterGlowIntermediateTexture); // 中間テクスチャ

        float4 _TexelSize; // (1/テクスチャの幅, 1/高さ, 幅, 高さ)
        
        // ぼかす方向を表すベクトル
        static const float2 HORIZONTAL_VECTOR = float2(1, 0);
        static const float2 VERTICAL_VECTOR = float2(0, 1);

        CBUFFER_START(UnityPerMaterial)
            float _Radius;
            float _Intensity;
            float4 _Color;
        CBUFFER_END

        // ガウス関数の重みを計算
        float CalcGaussianWeight(float offsetPixels, float sigma)
        {
            return exp(-(offsetPixels * offsetPixels) / (2.0 * sigma * sigma));
        }

        // 与えられたテクスチャに対して指定方向にガウスブラーをかける
        half Blur1D(TEXTURE2D_X_PARAM(tex, texSampler), float2 uv, int radius, float sigma, float2 blurDirection)
        {
            // 重みの合計（中心ピクセルは重み1なので1で初期化）
            float weightSum = 1.0;

            // ブラー結果（テクスチャのアルファ値で初期化）
            float blurredMask = SAMPLE_TEXTURE2D_X_LOD(tex, texSampler, uv, _BlitMipLevel).a;
            
            // 高速化のために2ピクセル分の重みを近似的に計算
            for (int i = 1; i <= radius; i += 2)
            {
                // 隣接する2点の重みで線形補間し，サンプルする場所の中心からのオフセットを決定
                float weight1 = CalcGaussianWeight(i, sigma);
                float weight2 = (i + 1 <= radius) ? CalcGaussianWeight(i + 1, sigma) : 0.0;
                float weight12Sum = weight1 + weight2;
                float sampleOffset = (i * weight1 + (i + 1) * weight2) / weight12Sum;
                float2 offsetUV = blurDirection * _TexelSize.xy * sampleOffset;

                // 正負両方向についてサンプルし，それに重みをかけたものを加算
                half plusSample = SAMPLE_TEXTURE2D_X_LOD(tex, texSampler, uv + offsetUV, _BlitMipLevel).a;
                half minusSample = SAMPLE_TEXTURE2D_X_LOD(tex, texSampler, uv - offsetUV, _BlitMipLevel).a;
                blurredMask += (plusSample + minusSample) * weight12Sum;
                weightSum += 2.0 * weight12Sum;
            }

            // 重みの合計で割ったものを返す
            return blurredMask /= max(weightSum, 1e-5);
        }

        // 1つ目のパスのフラグメント処理
        // 水平方向にぼかしたマスクを中間テクスチャへ出力
        half4 frag1(Varyings input) : SV_Target
        {
            // マテリアル設定から半径とシグマを求める
            int radius = (int)round(_Radius);
            float sigma = max(_Radius * 0.5, 0.5);
            
            // 水平方向にぼかす
            half blurResult = Blur1D(TEXTURE2D_X_ARGS(_OuterGlowObjTexture, sampler_LinearClamp),
                                     input.texcoord.xy, radius, sigma, HORIZONTAL_VECTOR);
            return half4(0, 0, 0, blurResult);
        }

        // 2つ目のパスのフラグメント処理
        // 垂直方向にブラーをかけ，初期マスクの外側だけシーンへ合成
        half4 frag2(Varyings input) : SV_Target
        {
            // 注目ピクセルのuv座標
            float2 uv = input.texcoord.xy;

            // マテリアル設定から半径とシグマを求める
            int radius = (int)round(_Radius);
            float sigma = max(_Radius * 0.5, 0.5);

            // 1つ目のパスの結果を垂直方向にぼかし，2次元ガウシアンブラーにする
            half blurResult = Blur1D(TEXTURE2D_X_ARGS(_OuterGlowIntermediateTexture, sampler_LinearClamp),
                                     uv, radius, sigma, VERTICAL_VECTOR);

            // 初期マスクの内側は値を0にする
            half originalMask = saturate(SAMPLE_TEXTURE2D_X_LOD(_OuterGlowObjTexture, sampler_LinearClamp,
                                                                uv, _BlitMipLevel).a); // 範囲は 0 ~ 1
            blurResult *= 1.0h - originalMask;

            // 色と強度を適用してシーン画像に合成
            half4 sceneColor = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, _BlitMipLevel);
            sceneColor.rgb += blurResult * _Intensity * _Color.rgb;
            return sceneColor;
        }
        ENDHLSL

        // 1つ目のパス
        Pass
        {
            Name "HorizontalBlur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag1
            ENDHLSL
        }

        // 2つ目のパス
        Pass
        {
            Name "VerticalBlurAndComposite"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag2
            ENDHLSL
        }
    }
}
