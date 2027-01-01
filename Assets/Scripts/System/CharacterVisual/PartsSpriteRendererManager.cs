using UnityEngine;
using System.Collections.Generic;

/*
 * キャラクターのパーツの SpriteRenderer を保持するクラス
 */

public class PartsSpriteRendererManager : MonoBehaviour
{
    [Header("パーツのリスト")]
    [SerializeField] List<SpriteRenderer> _parts;

    // パーツリストのプロパティ
    public List<SpriteRenderer> Parts => _parts;

    void Reset()
    {
        // 子からパーツを自動収集
        if (_parts.Count == 0)
        {
            // すべての子オブジェクト（孫以降も含む）でSpriteRendererを持っているもののSpriteRendererを取得
            SpriteRenderer[] allChildren = GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer child in allChildren) _parts.Add(child);
        }
    } 

    /// <summary>
    /// 引数で指定された方法でパーツのリストを並び替え
    /// </summary>
    /// <param name="comparison"></param>
    public void SortParts(System.Comparison<SpriteRenderer> comparison)
    {
        _parts.Sort(comparison);
    }
}
