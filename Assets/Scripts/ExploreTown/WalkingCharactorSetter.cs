using UnityEngine;
using System.Collections.Generic;

/*
 * 歩くキャラクターを決定するスクリプト
 */

public class WalkingCharactorSetter : MonoBehaviour
{
    [Header("WalkingCharactorSetupperの参照")]
    [SerializeField] private WalkingCharactorSetupper _walkingCharactorSetupper; 

    [Header("編成されたキャラクターを保持するスロットのリスト（左から順に格納）")]
    [SerializeField] private List<TeamMemberSlot> _teamMemberSlots;

    [Header("TalkableCharacterManagerの参照")]
    [SerializeField] private TalkableCharacterManager _talkableCharacterManager;

    [Header("TeamMemberManagerの参照")]
    [SerializeField] private TeamMemberManager _teamMemberManager;

    void Start()
    {
        ResolveSceneReferences();

        // 歩くキャラクターを初期化
        SetWalkingCharactor();
    }

    private void ResolveSceneReferences()
    {
        if (_walkingCharactorSetupper == null)
        {
            _walkingCharactorSetupper = FindFirstObjectByType<WalkingCharactorSetupper>();
        }

        if (_teamMemberManager == null)
        {
            _teamMemberManager = FindFirstObjectByType<TeamMemberManager>();
        }

        if (_teamMemberSlots == null || _teamMemberSlots.Count == 0)
        {
            _teamMemberSlots = new List<TeamMemberSlot>(
                FindObjectsByType<TeamMemberSlot>(FindObjectsSortMode.None));
        }
    }

    /// <summary>
    /// 歩くキャラクターを設定する
    /// </summary>
    public void SetWalkingCharactor()
    {
        ResolveSceneReferences();

        int characterID = -1;

        // Party の先頭メンバーを編成の先頭キャラとして優先する
        if (Party.Instance != null)
        {
            foreach (CharacterData member in Party.Instance.Members)
            {
                if (member == null)
                {
                    continue;
                }

                if (_teamMemberManager != null &&
                    _teamMemberManager.TryGetCharacterId(member, out characterID))
                {
                    break;
                }

                characterID = -1;
            }
        }

        // Party が参照できない場合は、編成スロットの左側から検索する
        if (characterID < 0)
        {
            foreach (TeamMemberSlot slot in _teamMemberSlots)
            {
                if (slot != null && slot.CharacterID >= 0)
                {
                    characterID = slot.CharacterID;
                    break;
                }
            }
        }

        if (characterID >= 0 && _walkingCharactorSetupper != null)
        {
            _walkingCharactorSetupper.Setup(characterID);
            if (_talkableCharacterManager != null)
            {
                _talkableCharacterManager.UpdateTalkableCharacters(characterID);
            }
        }
    }
}
