using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine.Rendering;
using Unity.VisualScripting;

/*
 * 非Live2Dキャラクターを点滅させるクラス
 * RequireComponent により，このスクリプトをアタッチすると PartsSpriteRendererManager もアタッチされる
 */

[RequireComponent(typeof(PartsSpriteRendererManager))]
public class BlinkController : MonoBehaviour
{
    // パーツの SpriteRenderer を管理するマネージャー
    private PartsSpriteRendererManager _partsSpriteRendererManager;

    // 点滅アニメーションのセクエンス
    private DG.Tweening.Sequence _blinkSequence = null;

    // 点滅を開始する前の色
    private List<Color> _beforeBlinkColors = new List<Color>();

    void Awake()
    {
        // PartsSpriteRendererManager を取得
        _partsSpriteRendererManager = GetComponent<PartsSpriteRendererManager>();

        if (_partsSpriteRendererManager == null)
        {
            Debug.LogError("BlinkController: PartsSpriteRendererManagerが見つかりません．");
        }
    } 

    /// <summary>
    /// パーツを指定された色・間隔で点滅させる
    /// </summary>
    /// <param name="color"></param>
    /// <param name="intervalSeconds"></param>
    public void StartBlink(Color color, float intervalSeconds)
    {
        // 点滅前の色を保存するリストを初期化
        _beforeBlinkColors.Clear();

        // 各パーツの点滅アニメーションを登録
        _blinkSequence = DOTween.Sequence();
        foreach (SpriteRenderer sr in _partsSpriteRendererManager.Parts) {
            // 点滅アニメーションを追加
            Color colorWithAlpha = new Color(color.r, color.g, color.b, sr.color.a); // 透明度は維持
            _blinkSequence.Join(sr.DOColor(colorWithAlpha, intervalSeconds).SetLoops(-1,LoopType.Yoyo));
            
            // 点滅終了時に元の色に戻す場合に備え，色を保存
            _beforeBlinkColors.Add(sr.color);
        }

        // 点滅スタート！
        _blinkSequence.Play();
    }

    /// <summary>
    /// 点滅を止める（点滅開始前の色に戻すかは引数で設定可能）
    /// </summary>
    /// <param name="restoreOriginalColors"></param>
    public void StopBlink(bool restoreOriginalColors = true)
    {
        // 点滅が始まっていない場合，何もしない
        if (_blinkSequence == null) return;

        // 点滅を終了
        _blinkSequence.Kill();

        // 点滅終了時に元の色に戻す場合の処理
        if (restoreOriginalColors)
        {
            for (int i = 0; i < _partsSpriteRendererManager.Parts.Count; i++)
            {
                _partsSpriteRendererManager.Parts[i].color = _beforeBlinkColors[i];
            }
        }

        // nullで初期化
        _blinkSequence = null;
    }
}
