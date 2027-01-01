#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using System.Linq;

/*
 * 選択されたプレハブ・オブジェクトについて点滅するアニメーションを作成し，それを再生できるように Animator Controller を設定するクラス
 * 生成したアニメーションクリップにおける点滅の色・速さを↓の定数に合わせることも可能
 * 敵キャラのプレハブに対して行うことを想定
 */

public static class BlinkAnimationSetupUtility
{
    // 点滅の色，間隔
    private static Color _blinkColor = new Color(0.5f, 0.5f, 0.5f);
    private static float _blinkIntervalSeconds = 0.8f;

    // Animator Contoller の設定に用いる諸々の名前
    private const string ANIMATION_LAYER_NAME = "Color Layer";
    private const string BLINK_BOOL_NAME = "BlinkBool";
    private const string DEFAULT_STATE_NAME = "Default";
    private const string BLINK_STATE_NAME = "Blink";

    /// <summary>
    /// 選択中の AnimationClip について，中間キーと終端キーを↑に合わせて更新
    /// </summary>
    [MenuItem("Tools/Blink Animation/Update Selected Clips (Color and Timing)")]
    public static void UpdateSelectedBlinkClips()
    {
        // 選択中の AnimationClip を取得（Project 上でも Hierarchy 上でも可）
        AnimationClip[] clips = Selection.objects.OfType<AnimationClip>().ToArray();
        if (clips.Length == 0)
        {
            Debug.LogWarning("AnimationClipを選択してください");
            return;
        }

        // 中間キーフレームにおける秒数
        float midSeconds = _blinkIntervalSeconds / 2f;

        // 各 Clip を変更
        foreach (AnimationClip clip in clips)
        {
            // AnimationClip をアセットとして保存
            Undo.RecordObject(clip, "Change KeyFrame");

            // 色を変えているカーブについて
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            {
                // 色を変えているカーブのみを編集
                if (binding.type != typeof(SpriteRenderer)) continue;

                // プロパティによってRGBのどの値を設定するか変更
                float value;
                switch (binding.propertyName)
                {
                    case "m_Color.r": value = _blinkColor.r; break;
                    case "m_Color.g": value = _blinkColor.g; break;
                    case "m_Color.b": value = _blinkColor.b; break;
                    default: continue;
                }

                // アニメーションカーブを取得
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);

                // キーフレームを編集
                Keyframe[] keys = curve.keys;
                Keyframe middleKey = keys[1]; middleKey.time = midSeconds; middleKey.value = value;
                Keyframe endKey = keys[2];    endKey.time = _blinkIntervalSeconds;
                keys[1] = middleKey; keys[2] = endKey;
                curve.keys = keys;

                // 変更を保存
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }

            // 変更があったことを知らせる
            EditorUtility.SetDirty(clip);
        }

        // アセットに反映
        AssetDatabase.SaveAssets();

        Debug.Log($"選択されたクリップを変更しました．");
    }

    /// <summary>
    /// 選択中のプレハブ・オブジェクトについて，点滅アニメーションを作成し，再生できるように設定する
    /// </summary>
    [MenuItem("Tools/Blink Animation/Create Clip and Configure Animator Controller from Selected Prefab")]
    public static void CreateAndConfigureForSelection()
    {
        // 選択中の GameObject や Prefab を取得（Project 上でも Hierarchy 上でも可）
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length <= 0)
        {
            Debug.LogWarning("PrefabまたはGameObjectを選択してください。");
            return;
        }

        // それぞれに対して点滅する AnimationClip を作成
        foreach (GameObject root in selected)
        {
            // ----- 点滅する AnimationClip を作成 -----

            // AnimationClip を作成し，セットアップする
            AnimationClip clip = new AnimationClip();
            SetupClip(clip, root);

            // 保存するパス・ファイル名を決定（選択中のプレハブと同じフォルダに保存）
            string assetPath = AssetDatabase.GetAssetPath(root);
            string folder = string.IsNullOrEmpty(assetPath) ? "Assets" : System.IO.Path.GetDirectoryName(assetPath);
            string savePath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{root.name}_Blink.anim");

            // AnimationClip をアセットとして保存
            AssetDatabase.CreateAsset(clip, savePath);
            AssetDatabase.SaveAssets();

            // ----- 作成した AnimationClip を AnimatorController に登録 -----

            // 対象となるオブジェクトの AnimatorController を取得
            Animator animator = root.GetComponent<Animator>();
            if (animator == null)
            {
                Debug.LogError("選択されたPrefabまたはGameObjectにAnimatorがアタッチされていません");
                return;
            }
            AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
            if (controller == null)
            {
                Debug.LogError("選択されたPrefabまたはGameObjectのAnimatorにAnimatorControllerがアタッチされていません");
                return;
            }

            // Ctrl + Z で戻れるようにするため，変更前の状態を保存
            Undo.RecordObject(controller, "Add States and Transitions");

            // 点滅用レイヤーが既にあればそれを取得し，無ければ作成
            int layerIndex = System.Array.FindIndex(controller.layers, l => l.name == ANIMATION_LAYER_NAME);
            if (layerIndex == -1) {
                controller.AddLayer(ANIMATION_LAYER_NAME);
                layerIndex = controller.layers.Length - 1;
            }
            AnimatorStateMachine stateMachine = controller.layers[layerIndex].stateMachine;

            // 点滅用レイヤーの重みを1にする
            AnimatorControllerLayer[] layers = controller.layers;
            layers[layerIndex].defaultWeight = 1f;
            controller.layers = layers;
            
            // Ctrl + Z で戻れるようにするため，変更前の状態を保存
            Undo.RecordObject(stateMachine, "Add States and Transitions");

            // パラメータがなければ追加
            if (controller.parameters.All(p => p.name != BLINK_BOOL_NAME))
            {
                controller.AddParameter(BLINK_BOOL_NAME, AnimatorControllerParameterType.Bool);
            }

            // 初期ステートが既にあればそれを取得，無ければ作成
            AnimatorState defaultState = GetOrCreateAnimatorState(stateMachine, DEFAULT_STATE_NAME, new Vector3(300, 100, 0));
            stateMachine.defaultState = defaultState; // 初期ステート（オレンジ色）に設定

            // 点滅ステートが既にあればそれを取得，無ければ作成
            AnimatorState blinkState = GetOrCreateAnimatorState(stateMachine, BLINK_STATE_NAME, new Vector3(300, 200, 0));
            blinkState.motion = clip; // 作成した AnimationClipを登録

            // Default から Blink へのトランジションを取得（無ければ作成）し，設定する
            AnimatorStateTransition toBlink = GetOrCreateAnimatorStateTransition(defaultState, blinkState);
            toBlink.hasExitTime = false; // 終了を待たずに遷移
            // BlinkBool で遷移するコンディションが設定されていなければ設定
            if (!toBlink.conditions.Any(c => c.parameter == BLINK_BOOL_NAME))
            {
                toBlink.AddCondition(AnimatorConditionMode.If, 0f, BLINK_BOOL_NAME); // true になったら遷移
            }

            // Blink から Default へのトランジションを取得（無ければ作成）し，設定する
            AnimatorStateTransition toDefault = GetOrCreateAnimatorStateTransition(blinkState, defaultState);
            toDefault.hasExitTime = false; // 終了を待たずに遷移
            // BlinkBool で遷移するコンディションが設定されていなければ設定
            if (!toDefault.conditions.Any(c => c.parameter == BLINK_BOOL_NAME))
            {
                toDefault.AddCondition(AnimatorConditionMode.IfNot, 0f, BLINK_BOOL_NAME); // false になったら遷移
            }

            // 変更を保存
            EditorUtility.SetDirty(stateMachine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            Debug.Log($"{savePath} を生成し，{controller.name} に登録しました．");
        }
    }

    // 指定された名前の AnimatorState があればそれを取得し，無ければ作成して返す
    private static AnimatorState GetOrCreateAnimatorState(AnimatorStateMachine stateMachine, string stateName, Vector3 pos)
    {
        // 全部のステートから名前で検索して取得
        AnimatorState result = stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
        
        // なければステートを作成（第2引数はAnimatorウィンドウ上の座標）
        if (result == null) result = stateMachine.AddState(stateName, pos);

        return result;
    }

    // 指定したステート間のトランジションを取得し，なければ作成して返す
    private static AnimatorStateTransition GetOrCreateAnimatorStateTransition(AnimatorState fromState, AnimatorState toState)
    {
        // 指定された transition を取得
        AnimatorStateTransition result = fromState.transitions.FirstOrDefault(t => t.destinationState == toState);
        
        // なければステートを作成
        if (result == null) result = fromState.AddTransition(toState);

        return result;
    }

    // clip に点滅アニメーションを設定
    private static void SetupClip(AnimationClip clip, GameObject root)
    {
        // 取得したオブジェクトとその子孫の SpriteRenderer を取得
        SpriteRenderer[] allSpriteRenderers = root.GetComponentsInChildren<SpriteRenderer>(true);

        // プロパティの名前・色の配列
        string[] propertyNames = { "m_Color.r", "m_Color.g", "m_Color.b" };
        float[] color = { _blinkColor.r, _blinkColor.g, _blinkColor.b };

        // 各 SpriteRenderer での色アニメーションを設定
        AnimationCurve curve;
        EditorCurveBinding binding;
        foreach (SpriteRenderer target in allSpriteRenderers)
        {
            // ルートからの相対パスを取得
            string relativePath = AnimationUtility.CalculateTransformPath(target.transform, root.transform);

            // TagetIcon が含まれないようにする
            if (relativePath.Split("/").Length <= 0 && target.transform.childCount <= 0) continue;

            // 色ごとに AnimationCurve を設定
            float midSeconds = _blinkIntervalSeconds / 2.0f;
            for (int i = 0; i < color.Length; i++)
            {
                binding = EditorCurveBinding.FloatCurve(relativePath, typeof(SpriteRenderer), propertyNames[i]);
                curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(midSeconds, color[i]), new Keyframe(_blinkIntervalSeconds, 1f));
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
        }

        // ループするように設定
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
    }
}
#endif
