using System.Collections.Generic;
using UnityEngine;

/*
 * パーツの絶対的な順番（Order in Layer）を制御するスクリプト
 * RequireComponent により，このスクリプトをアタッチすると PartsSpriteRendererManager もアタッチされる
 */

[RequireComponent(typeof(PartsSpriteRendererManager))]
public class PartsAbsoluteOrderController : MonoBehaviour
{
    // パーツの SpriteRenderer を管理するマネージャー
    private PartsSpriteRendererManager _partsManager;

    void Awake()
    {
        // PartsSpriteRendererManager を取得
        _partsManager = GetComponent<PartsSpriteRendererManager>();

        if (_partsManager == null)
        {
            Debug.LogError("PartsAbsoluteOrderController: PartsSpriteRendererManagerが見つかりません．");
        }

        // Order in Layerの昇順に並び変え
        _partsManager.SortParts((x, y) => x.sortingOrder.CompareTo(y.sortingOrder));
    } 

    /// <summary>
    /// 各パーツが引数で与えられた順番以上になるように，パーツの絶対的な順番（Order in Layer）を変更する．
    /// 最も順番が上のパーツの順番を返す
    /// </summary>
    public int ChangeOrderFromLower(int lowestOrder)
    {
        // 順番が下のものから順番を変更
        int order = lowestOrder;
        foreach (SpriteRenderer sr in _partsManager.Parts)
        {
            sr.sortingOrder = order;
            order++;
        }

        return order - 1; // 最も順番が上のパーツの順番を返す
    }

    /// <summary>
    /// 各パーツが引数で与えられた順番以下になるように，パーツの絶対的な順番（Order in Layer）を変更する．
    /// 最も順番が下のパーツの順番を返す
    /// </summary>
    public int ChangeOrderFromhigher(int highestOrder)
    {
        // 順番が上のものから順番を変更
        int order = highestOrder;
        for (int i = _partsManager.Parts.Count - 1; i >= 0; i++)
        {
            _partsManager.Parts[i].sortingOrder = order;
            order--;
        }

        return order + 1; // 最も順番が下のパーツの順番を返す
    }
}
