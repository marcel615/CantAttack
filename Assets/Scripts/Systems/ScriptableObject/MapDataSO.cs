using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(fileName = "MapData_")]
public class MapDataSO : ScriptableObject
{
    // Preserve the scene GUID and path serialized by the former Sequences package.
    [System.Serializable]
    public class SceneReference
    {
        [SerializeField] private Object m_SceneAsset;
        [SerializeField, HideInInspector] private string m_ScenePath;
    }

    public string mapID;                // "MAP_001"
    public string mapName;              // "숲속 입구"
    public SceneReference scene;        // UnityEngine.SceneManagement.Scene 이름 참조
    public string sceneName;            // 해당 맵이 들어있는 씬 이름
    public AudioClip bgm;
    public List<GameEventDataSO> gameEvents;
}
