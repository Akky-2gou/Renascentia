using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/*
 *  Outer Glow の対象となるオブジェクトのみの画像に対してブラーをかけることで Outer Glow を適用する RenderPass
 */

public class ApplyOuterGlowBlurRenderPass : ScriptableRenderPass
{
    // Profilerなどで表示されるパス名
    private const string Pass1ProfilerTag = "OuterGlow Horizontal Blur";
    private const string Pass2ProfilerTag = "OuterGlow Vertical Blur And Composite";

    // テクスチャのシェーダー上での名前
    private const string IntermidiateTextureName = "_OuterGlowIntermediateTexture";

    // ブラーをかける時に使うマテリアル（OuterGlowShaderを想定）
    private Material _blurMaterial;

    // RenderPassのデータを保持するクラス
    private class ApplyOuterGlowBlurPassData
    {
        // ブラーをかける対象となる入力テクスチャ
        internal TextureHandle _inputTexture;
        // 中間結果の出力先
        internal TextureHandle _intermediateTexture;
        // 合成結果の出力先
        internal TextureHandle _destinationTexture;
        // 合成元となるカメラ画像
        internal TextureHandle _cameraTexture;
        // ブラーをかける時に使うマテリアル（OuterGlowShaderを想定）
        internal Material _material;
        // テクセルサイズ(1/テクスチャの幅, 1/高さ, 幅, 高さ)を保持する変数
        internal Vector4 _texelSize;
    }

    // コンストラクタ
    public ApplyOuterGlowBlurRenderPass(Material material, RenderPassEvent inputRenderPassEvent)
    {
        // パスを実行するタイミングの指定
        renderPassEvent = inputRenderPassEvent;
        // マテリアルの設定
        _blurMaterial = material;
    }

    // RenderPassをレンダリングパイプラインに追加する関数
    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        // frameData に OuterGlowTextureRef が含まれていない場合は処理をスキップ
        if (!frameData.Contains<OuterGlowTextureRef>()) return;

        // 対象となるテクスチャを持つ OuterGlowTextureRef を取得
        OuterGlowTextureRef texRef = frameData.Get<OuterGlowTextureRef>();

        // 中間テクスチャの生成
        TextureDesc intermediateDesc = renderGraph.GetTextureDesc(texRef._texture);
        intermediateDesc.name = "OuterGlowIntermediateTexture";
        TextureHandle intermediateTexture = renderGraph.CreateTexture(intermediateDesc);

        // 出力テクスチャの生成
        UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
        TextureHandle cameraTexture = resourceData.activeColorTexture; // カメラ画像
        TextureDesc destinationDesc = renderGraph.GetTextureDesc(cameraTexture);
        destinationDesc.name = "OuterGlowResult";
        TextureHandle destinationTexture = renderGraph.CreateTexture(destinationDesc);

        // テクセルサイズを求める
        int width = Mathf.Max(intermediateDesc.width, 1);
        int height = Mathf.Max(intermediateDesc.height, 1);
        Vector4 texelSize = new Vector4(1f / width, 1f / height, width, height);
        
        // 水平方向のブラーをかける RasterRenderPass を追加
        using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<ApplyOuterGlowBlurPassData>(
                Pass1ProfilerTag, out ApplyOuterGlowBlurPassData passData, new ProfilingSampler(Pass1ProfilerTag)))
        {
            // 必要な情報を passData に入れる
            passData._inputTexture = texRef._texture;
            passData._intermediateTexture = intermediateTexture;
            passData._material = _blurMaterial;
            passData._texelSize = texelSize;

            // Outer Glow の対象となるオブジェクトのみの画像を読み込むことを宣言
            builder.UseTexture(passData._inputTexture, AccessFlags.Read);
            // 水平方向のブラーをかけた結果を出力するテクスチャを指定
            builder.SetRenderAttachment(passData._intermediateTexture, 0, AccessFlags.Write);
            // 次のパスから指定した名前でシェーダーが中間結果をサンプリングできるようにする
            builder.SetGlobalTextureAfterPass(passData._intermediateTexture, Shader.PropertyToID(IntermidiateTextureName));
            // グローバル状態を変えられるように設定（_TexelSize を指定するためには必須）
            builder.AllowGlobalStateModification(true);

            // レンダリングの際の処理を指定
            builder.SetRenderFunc((ApplyOuterGlowBlurPassData data, RasterGraphContext context) =>
            {
                // テクセルサイズをシェーダに渡す
                context.cmd.SetGlobalVector(Shader.PropertyToID("_TexelSize"), data._texelSize);
                // 指定されたマテリアルの1つ目のパスで，水平ブラーを行う
                Blitter.BlitTexture(context.cmd, data._inputTexture, new Vector4(1f, 1f, 0f, 0f), data._material, 0);
            });
        }

        // 中間結果に垂直方向のブラーをかけ，その結果をカメラ画像と合成する RasterRenderPass を追加
        using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<ApplyOuterGlowBlurPassData>(
                Pass2ProfilerTag, out ApplyOuterGlowBlurPassData passData, new ProfilingSampler(Pass2ProfilerTag)))
        {
            // 必要な情報を passData に入れる
            passData._inputTexture = texRef._texture;
            passData._intermediateTexture = intermediateTexture;
            passData._destinationTexture = destinationTexture;
            passData._cameraTexture = cameraTexture;
            passData._material = _blurMaterial;
            passData._texelSize = texelSize;

            // 各テクスチャを読み込むことを宣言
            builder.UseTexture(passData._inputTexture, AccessFlags.Read);
            builder.UseTexture(passData._intermediateTexture, AccessFlags.Read);
            builder.UseTexture(passData._cameraTexture, AccessFlags.Read);

            // 処理結果を出力するテクスチャを指定
            builder.SetRenderAttachment(passData._destinationTexture, 0, AccessFlags.Write);
            // グローバル状態を変えられるように設定（_TexelSize を指定するためには必須）
            builder.AllowGlobalStateModification(true);

            // レンダリングの際の処理を指定
            builder.SetRenderFunc((ApplyOuterGlowBlurPassData data, RasterGraphContext context) =>
            {
                // テクセルサイズをシェーダに渡す
                context.cmd.SetGlobalVector(Shader.PropertyToID("_TexelSize"), data._texelSize);
                // 指定されたマテリアルの2つ目のパスで，垂直ブラーとシーン画像への合成を行う
                Blitter.BlitTexture(context.cmd, data._cameraTexture, new Vector4(1f, 1f, 0f, 0f), data._material, 1);
            });
        }

        // 後続のポストプロセスが合成後の画像を使うように設定
        resourceData.cameraColor = destinationTexture;
    }
}
