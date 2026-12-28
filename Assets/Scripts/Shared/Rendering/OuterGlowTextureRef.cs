using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

/*
 *  Outer Glow 関連のテクスチャを異なる RenderFeature に属する RenderPass 間でやりとりするためのクラス
 */

public class OuterGlowTextureRef : ContextItem
{
    // やりとりするテクスチャ
    public TextureHandle _texture;

    // 次のフレームに受け継がないものをリセットする必須の関数
    public override void Reset()
    {
        // テクスチャをリセット
        _texture = new TextureHandle();
    }
}
