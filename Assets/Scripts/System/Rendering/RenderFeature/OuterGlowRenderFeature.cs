using UnityEngine;
using UnityEngine.Rendering.Universal;

/*
 *  キャラクターの周りを光らせる（Outer Glow）ためのRenderFeature
 */

public class OuterGlowRenderFeature : ScriptableRendererFeature
{
    [Header("対象となるLayer")]
    [SerializeField] private Layer _layer;
    [Header("周りを光らせるポストプロセッシングに使うマテリアル")]
    [SerializeField] private Material _material;

    // 呼び出すpass
    private GenerateOuterGlowObjTextureRenderPass _generateOuterGlowObjTextureRenderPass;
    private ApplyOuterGlowBlurRenderPass _bloomPostProcessPass;

    // Renderer Featureが生成されたときの処理を行う関数
    public override void Create()
    {
        // Render Passの生成
        _generateOuterGlowObjTextureRenderPass = new GenerateOuterGlowObjTextureRenderPass(_layer.LayerMask, RenderPassEvent.BeforeRenderingPostProcessing);
        _bloomPostProcessPass = new ApplyOuterGlowBlurRenderPass(_material, RenderPassEvent.BeforeRenderingPostProcessing + 1);
    }

    // Render Passをレンダリングパイプラインに追加する関数
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        // レンダリングパイプラインにRender Passを追加
        renderer.EnqueuePass(_generateOuterGlowObjTextureRenderPass);
        renderer.EnqueuePass(_bloomPostProcessPass);
    }
}