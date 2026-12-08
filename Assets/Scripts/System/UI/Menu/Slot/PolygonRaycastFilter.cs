using UnityEngine;

/*
 * UI の当たり判定を、PolygonCollider2D で描いた多角形の形にする
 * Image（Raycast Target オン）と同じオブジェクトに付ける
 */
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(PolygonCollider2D))]
public class PolygonRaycastFilter : MonoBehaviour, ICanvasRaycastFilter
{
    private RectTransform _rectTransform;
    private PolygonCollider2D _polygon;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _polygon = GetComponent<PolygonCollider2D>();

        if (_polygon.points.Length < 3)
        {
            Debug.LogError($"{name}: PolygonCollider2D の点が3つ未満のため、当たり判定を作れません");
        }
    }

    // クリックやカーソルが当たったか判定するときに、Unity が呼ぶ
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        // 画面上の位置を、このオブジェクトの中の位置に変換する
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, screenPoint, eventCamera, out Vector2 localPoint))
        {
            return false;
        }

        return IsInsidePolygon(localPoint - _polygon.offset, _polygon.points);
    }

    // 点が多角形の中にあるか（点から右へ線を伸ばして、辺と何回交わるかで判定する）
    private static bool IsInsidePolygon(Vector2 point, Vector2[] polygon)
    {
        if (polygon.Length < 3) return false;

        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[j];

            bool crosses = (a.y > point.y) != (b.y > point.y);
            if (crosses && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}