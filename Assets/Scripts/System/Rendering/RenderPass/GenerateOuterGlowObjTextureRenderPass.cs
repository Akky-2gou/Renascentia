using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/*
 *  Outer Glow の対象となるオブジェクトのみを描いたテクスチャを生成するRenderPass
 */

public class GenerateOuterGlowObjTextureRenderPass : ScriptableRenderPass
{
    // Profilerなどで表示されるパス名
    private const string _passName = "Generate Outer Glow Object Texture Pass";

    // 対象となるPassを示すShaderTagID
    // shaderで"LightMode" = "Universal2D"となっているPassのみ，このRenderPassの対象となる
    private static readonly ShaderTagId _shaderTagId = new ShaderTagId("Universal2D");

    // レンダリング対象の設定
    private FilteringSettings _filteringSettings;

    // RenderPassのデータを保持するクラス
    private class GenerateOuterGlowObjTexturePassData
    {
        // レンダリングリスト（描画対象のリスト）のハンドル
        internal RendererListHandle _rendererListHandle;
        // 描画結果を格納するテクスチャのハンドル
        internal TextureHandle _destinationTexture;
    }

    // コンストラクタ
    public GenerateOuterGlowObjTextureRenderPass(LayerMask layerMask, RenderPassEvent inputRenderPassEvent)
    {
        // パスを実行するタイミングの指定
        renderPassEvent = inputRenderPassEvent;
        // レンダリング対象の設定
        _filteringSettings = new FilteringSettings(RenderQueueRange.all, layerMask);
    }

    // RenderPassをレンダリングパイプラインに追加する関数
    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        // frameData に OuterGlowTextureRef が含まれていない場合は処理をスキップ
        if (!frameData.Contains<OuterGlowTextureRef>()) return;

        // 描画対象となるテクスチャを持つ OuterGlowTextureRef を取得
        // OuterGlowTextureRef の作成は CubismRenderFeature の Create() 内で行われる
        OuterGlowTextureRef texRef = frameData.Get<OuterGlowTextureRef>();

        // カメラの情報を取得
        UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
        // レンダリング関連の情報を取得
        UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
        // ライティング関連の情報を取得
        UniversalLightData lightData = frameData.Get<UniversalLightData>();

        // 対象となるオブジェクトのみを描画する RasterRenderPass を設定
        using (var builder = renderGraph.AddRasterRenderPass<GenerateOuterGlowObjTexturePassData>(
                   _passName, out var passData, new ProfilingSampler(_passName)))
        {
            // 描画結果を格納するテクスチャを設定
            passData._destinationTexture = texRef._texture;
            builder.SetRenderAttachment(passData._destinationTexture, 0, AccessFlags.ReadWrite);

            // 描画順の設定
            SortingCriteria sortFlags = cameraData.defaultOpaqueSortFlags; 
            // 描画設定の作成（"LightMode"が_shaderTagIdで指定したものであるPassのみ対象）
            DrawingSettings drawSettings = RenderingUtils.CreateDrawingSettings(_shaderTagId, renderingData, cameraData, lightData, sortFlags);
            // レンダリング対象の設定
            RendererListParams param = new RendererListParams(renderingData.cullResults, drawSettings, _filteringSettings);
            // レンダリングリストの作成（レンダリング対象のRendererを取得）
            passData._rendererListHandle = renderGraph.CreateRendererList(param);
            // 作成したレンダリングリストの使用
            builder.UseRendererList(passData._rendererListHandle);

            // レンダリングの際の処理を指定
            builder.SetRenderFunc((GenerateOuterGlowObjTexturePassData data, RasterGraphContext context) =>
                {
                    // プロファイリングのためのスコープを作成
                    using (new ProfilingScope(context.cmd, new ProfilingSampler(_passName))) 
                    {
                        // 対象となるRendererのみ描画
                        context.cmd.DrawRendererList(data._rendererListHandle);
                    }
                }
            );
        }
    }
}
