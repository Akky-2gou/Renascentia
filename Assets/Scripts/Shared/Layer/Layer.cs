using UnityEngine;
using System;

/*
 * レイヤーを管理するスクリプタブルオブジェクト
 */

/// <summary>
/// レイヤーを管理するスクリプタブルオブジェクト
/// </summary>
[CreateAssetMenu(fileName = "Layer", menuName = "ScriptableObjects/Layer")]
public class Layer : ScriptableObject
{
    [Header("レイヤー")]
    [SerializeField] private LayerMask _layer;

    // ↑のインデックス
    private int? _layerIndex;

    // レイヤーマスク，インデックスを返すプロパティ
    public LayerMask LayerMask => _layer;
    public int LayerIndex => _layerIndex ??= ToLayerIndex(_layer);
    
    // LayerMaskからレイヤーインデックスを取得する関数
    private static int ToLayerIndex(LayerMask layerMask)
    {
        // LayerMaskの値をビットで取得
        uint bits = unchecked((uint)layerMask.value);

        // LayerMaskが1つのレイヤーだけ選択されているか確認
        if (bits == 0u || (bits & (bits - 1u)) != 0u)
            throw new ArgumentException("LayerMaskは1つのレイヤーだけ選択してください。");

        // レイヤーインデックスを計算
        int index = 0;
        while ((bits & 1u) == 0) // 最下位ビットが0の間ループ，1が出てきたら終了
        {
            bits >>= 1;
            index++;
        }

        return index;
    }
}
