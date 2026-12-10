using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 収集アイテム詳細の内容をUIへ反映する
/// </summary>
public class ShowItemDetail : MonoBehaviour
{
    [SerializeField] private Image _itemImage;
    [SerializeField] private TextMeshProUGUI _typeText;
    [SerializeField] private TextMeshProUGUI _hpText;
    [SerializeField] private TextMeshProUGUI _attackText;
    [SerializeField] private TextMeshProUGUI _defenceText;
    [SerializeField] private TextMeshProUGUI _powerText;

    public void SetItemDetail(CollectiveItemRecord data)
    {
        if (data == null)
        {
            Clear();
            return;
        }

        Debug.Log($"ShowItemDetail: itemId={data.itemId}, type={data.type}, hp={data.hp}, attack={data.attack}, defense={data.defense}, power={data.power}");

        ActivateDisplay();

        if (_itemImage == null) Debug.LogWarning($"{name}: _itemImage が未設定です。");
        if (_typeText == null) Debug.LogWarning($"{name}: _typeText が未設定です。");
        if (_hpText == null) Debug.LogWarning($"{name}: _hpText が未設定です。");
        if (_attackText == null) Debug.LogWarning($"{name}: _attackText が未設定です。");
        if (_defenceText == null) Debug.LogWarning($"{name}: _defenceText が未設定です。");
        if (_powerText == null) Debug.LogWarning($"{name}: _powerText が未設定です。");

        if (_itemImage != null)
        {
            _itemImage.sprite = data.itemImage;
            _itemImage.enabled = data.itemImage != null;
        }

        SetText(_typeText, $"タイプ: {data.type}");
        SetText(_hpText, $"HP: {data.hp}");
        SetText(_attackText, $"攻撃: {data.attack}");
        SetText(_defenceText, $"防御: {data.defense}");
        SetText(_powerText, $"威力: {data.power}");
    }

    public void Clear()
    {
        if (_itemImage != null)
        {
            _itemImage.sprite = null;
            _itemImage.enabled = false;
        }

        SetText(_typeText, string.Empty);
        SetText(_hpText, string.Empty);
        SetText(_attackText, string.Empty);
        SetText(_defenceText, string.Empty);
        SetText(_powerText, string.Empty);
    }

    public void SetLockedDetail()
    {
        ActivateDisplay();

        if (_itemImage != null)
        {
            _itemImage.sprite = null;
            _itemImage.enabled = false;
        }

        SetText(_typeText, "タイプ：");
        SetText(_hpText, "HP：");
        SetText(_attackText, "攻撃：");
        SetText(_defenceText, "防御：");
        SetText(_powerText, "威力：");
    }

    private void SetText(TextMeshProUGUI target, string value)
    {
        if (target != null)
        {
            target.text = value;
        }
    }

    private void ActivateDisplay()
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        Transform current = transform.parent;
        while (current != null)
        {
            if (!current.gameObject.activeSelf)
            {
                current.gameObject.SetActive(true);
            }
            current = current.parent;
        }
    }
}
