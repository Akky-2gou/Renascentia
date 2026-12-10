using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 収集アイテムのステータスデータをまとめて保持するデータベース
/// </summary>
[CreateAssetMenu(fileName = "CollectiveItemDatabase", menuName = "UI/Menu/Item/CollectiveItemDatabase")]
public class CollectiveItemDatabase : ScriptableObject
{
    [SerializeField] private List<CollectiveItemRecord> _items = new List<CollectiveItemRecord>();

    public IReadOnlyList<CollectiveItemRecord> Items => _items;

    public CollectiveItemRecord GetByItemId(int itemId)
    {
        return _items.Find(item => item != null && item.itemId == itemId);
    }
}

[System.Serializable]
public class CollectiveItemRecord
{
    [Header("収集アイテム情報")]
    public int itemId;
    public string type;
    public int attack;
    public int defense;
    public int hp;
    public int power;
    public Sprite itemImage;
}
