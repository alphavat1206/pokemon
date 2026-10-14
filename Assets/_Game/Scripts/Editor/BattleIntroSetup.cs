using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 현재 열려 있는 씬에 연출 컴포넌트와 참조를 연결하는 편집기 메뉴입니다.
public static class BattleIntroSetup
{
    [MenuItem("Game/배틀 시작 연출 연결")]
    public static void ConnectIntro()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Play를 종료한 뒤 연출을 연결하세요.");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        GameObject manager = FindInScene("BattleManager");
        GameObject playerObject = FindInScene("PlayerImage");
        GameObject enemyObject = FindInScene("EnemyImage");
        GameObject messageObject = FindInScene("BattleMessageText");
        GameObject playerInfo = FindInScene("PlayerInfoPanel");
        GameObject enemyInfo = FindInScene("EnemyInfoPanel");

        BattleController controller = manager != null
            ? manager.GetComponent<BattleController>() : null;
        Image playerImage = playerObject != null ? playerObject.GetComponent<Image>() : null;
        Image enemyImage = enemyObject != null ? enemyObject.GetComponent<Image>() : null;
        var message = messageObject != null ? messageObject.GetComponent<TMPro.TMP_Text>() : null;

        Sprite playerTrainer = LoadSprite("Trainer/trainer-male-back.png");
        Sprite enemyTrainer = LoadSprite("Trainer/ace-trainer-male-front.png");
        Sprite playerPokemon = LoadSprite("Pokemon/pikachu-back.png");
        Sprite enemyPokemon = LoadSprite("Pokemon/bulbasaur-front.png");

        // 필요한 항목을 모두 확인한 뒤에만 씬을 변경합니다.
        if (controller == null || playerImage == null || enemyImage == null ||
            message == null || playerInfo == null || enemyInfo == null ||
            playerTrainer == null || enemyTrainer == null ||
            playerPokemon == null || enemyPokemon == null)
        {
            Debug.LogError("연출 연결 실패: Battle 씬의 오브젝트 이름과 스프라이트 가져오기 설정을 확인하세요.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("배틀 시작 연출 연결");

        BattleIntro intro = manager.GetComponent<BattleIntro>();
        if (intro == null)
            intro = Undo.AddComponent<BattleIntro>(manager);

        SerializedObject introSettings = new SerializedObject(intro);
        Assign(introSettings, "playerImage", playerImage);
        Assign(introSettings, "enemyImage", enemyImage);
        Assign(introSettings, "messageText", message);
        Assign(introSettings, "playerInfoPanel", playerInfo);
        Assign(introSettings, "enemyInfoPanel", enemyInfo);
        Assign(introSettings, "playerTrainerSprite", playerTrainer);
        Assign(introSettings, "enemyTrainerSprite", enemyTrainer);
        Assign(introSettings, "playerPokemonSprite", playerPokemon);
        Assign(introSettings, "enemyPokemonSprite", enemyPokemon);
        introSettings.ApplyModifiedProperties();

        SerializedObject controllerSettings = new SerializedObject(controller);
        Assign(controllerSettings, "battleIntro", intro);
        controllerSettings.ApplyModifiedProperties();

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = manager;
        Debug.Log("배틀 시작 연출 연결 완료. Ctrl+S로 씬을 저장한 뒤 Play를 누르세요.", manager);
    }

    private static void Assign(SerializedObject target, string field, Object value)
    {
        target.FindProperty(field).objectReferenceValue = value;
    }

    private static Sprite LoadSprite(string relativePath)
    {
        string path = "Assets/_Game/Art/" + relativePath;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
                return sprite;
        }
        return null;
    }

    private static GameObject FindInScene(string objectName)
    {
        // 비활성화된 메뉴나 정보창도 찾도록 Transform을 순회합니다.
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                    return child.gameObject;
            }
        }
        return null;
    }
}
