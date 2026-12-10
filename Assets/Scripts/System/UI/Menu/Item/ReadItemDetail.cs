using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 収集アイテムスロットから詳細表示を開始する
/// </summary>
public class ReadItemDetail : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private int _itemId = -1;
    [SerializeField] private CollectiveItemDatabase _itemDatabase;
    [SerializeField] private ShowItemDetail _showItemDetail;
    [SerializeField] private GameProgress _gameProgress;

    private void OnEnable()
    {
        RefreshItemDetail();
    }

    private void Start()
    {
        RefreshItemDetail();
    }

    public void Initialize(int itemId, CollectiveItemDatabase itemDatabase, ShowItemDetail showItemDetail, GameProgress progress = null)
    {
        _itemId = itemId;
        _itemDatabase = itemDatabase;

        ShowItemDetail sceneShowItemDetail = FindAnyObjectByType<ShowItemDetail>(FindObjectsInactive.Include);
        _showItemDetail = sceneShowItemDetail != null ? sceneShowItemDetail : showItemDetail;

        if (progress != null)
        {
            _gameProgress = progress;
        }

        Debug.Log($"ReadItemDetail: Initialize itemId={itemId}, database={(itemDatabase != null)}, showDetail={(_showItemDetail != null)}");
        RefreshItemDetail();
    }

    public void DisplayItemDetail()
    {
        RefreshItemDetail();
    }

    public void RefreshItemDetail()
    {
        ShowItemDetail sceneShowItemDetail = FindAnyObjectByType<ShowItemDetail>(FindObjectsInactive.Include);
        if (sceneShowItemDetail != null)
        {
            _showItemDetail = sceneShowItemDetail;
        }

        if (_showItemDetail == null)
        {
            Debug.LogError($"{name}: ShowItemDetail が設定されていません。");
            return;
        }

        if (_gameProgress == null)
        {
            _gameProgress = GameProgress.Instance;
        }

        if (_gameProgress == null || !_gameProgress.CollectedItemIds.Contains(_itemId))
        {
            _showItemDetail.SetLockedDetail();
            return;
        }

        if (_itemDatabase == null)
        {
            Debug.LogError($"{name}: CollectiveItemDatabase が設定されていません。");
            _showItemDetail.Clear();
            return;
        }

        CollectiveItemRecord data = _itemDatabase.GetByItemId(_itemId);

        if (data == null)
        {
            Debug.LogWarning($"収集アイテムID {_itemId} のデータが見つかりません。");
            _showItemDetail.Clear();
            return;
        }

        Debug.Log($"ReadItemDetail: データ取得成功 itemId={data.itemId}, type={data.type}, hp={data.hp}");
        _showItemDetail.SetItemDetail(data);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        DisplayItemDetail();
    }
}
