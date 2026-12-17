using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class MapManager : MonoBehaviour
{
    //오브젝트 중복체크를 위한 인스턴스 생성
    public static MapManager Instance;

    //세이브, 로드 변수
    public string saveScene;

    //각 씬마다의 LocalMapManager
    public LocalMapManager localMapManager;
    public string nowSceneName;

    //포탈로 씬 이동 시 관련 변수
    string targetScene;
    string targetPortalID;
    bool isPortalSceneChange;

    //플레이어 사망 후 리스폰 관련 변수
    bool isPlayerDeadRespawn;

    //세이브슬롯에서 게임씬으로 이동 시 관련 변수
    bool isSavedSceneLoaded;




    private void Awake()
    {
        // 기존 인스턴스가 존재할 때 && 지금 새로운 인스턴스가 생성되려고 할 때
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);    //중복되지 않도록 지금 새롭게 생성되는 놈은 파괴시킨다
            return;
        }
        // 인스턴스 처음 할당
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    //이벤트 구독
    private void OnEnable()
    {
        //LocalMapManager가 Awake()에서 이벤트 발행
        MapEvents.OnLocalMapManagerInit += GetLocalMapManager;
        //Portal에서 Portal 진입 시 이벤트 발행
        PortalEvents.OnPortalEnter += EnterPortal;
        //Player가 사망했을 때
        PlayerEvents.OnPlayerDead += OnPlayerDead;
        //씬 로드 시 이벤트
        SceneManager.sceneLoaded += OnSceneLoaded;

        //SavePoint에서 저장하기 직전에 보내는 이벤트
        SystemEvents.OnSavePointNotice += SaveSceneName;
    }
    private void OnDisable()
    {
        //LocalMapManager가 Awake()에서 이벤트 발행
        MapEvents.OnLocalMapManagerInit -= GetLocalMapManager;
        //Portal에서 Portal 진입 시 이벤트 발행
        PortalEvents.OnPortalEnter -= EnterPortal;
        //Player가 사망했을 때
        PlayerEvents.OnPlayerDead -= OnPlayerDead;
        //씬 로드 시 이벤트
        SceneManager.sceneLoaded -= OnSceneLoaded;

        //SavePoint에서 저장하기 직전에 보내는 이벤트
        SystemEvents.OnSavePointNotice -= SaveSceneName;
    }

    void GetLocalMapManager(LocalMapManager local)
    {
        localMapManager = local;
        nowSceneName = localMapManager.mapDataSO.sceneName;
    }

    void EnterPortal(string enterP, string targetS, string targetP, PortalWalkDirection walkDir)
    {
        if (SceneTransitionManager.Instance.IsTransitioning) return;
        if (string.IsNullOrWhiteSpace(targetS) || string.IsNullOrWhiteSpace(targetP))
        {
            Debug.LogWarning($"아직 연결되지 않은 포털입니다. {enterP}");
            return;
        }
        if (!Application.CanStreamedLevelBeLoaded(targetS))
        {
            Debug.LogError($"포털 {enterP}의 목적지 씬을 찾을 수 없습니다. {targetS}");
            return;
        }

        // 도착 직후의 포털 접촉과 중복 충돌은 플레이어 상태에서 거부한다.
        if (!PlayerController.Instance.TryEnterPortal(walkDir)) return;
        targetScene = targetS;
        targetPortalID = targetP;
        isPortalSceneChange = true;

        //씬 전환 실시
        SceneTransitionEvents.InvokePortalToPortal(targetScene);
        
    }
    void OnPlayerDead()
    {
        isPlayerDeadRespawn = true;
    }
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        //메인메뉴로 나가면 세이브슬롯 로드할 때 필요한 플래그 false로 초기화
        if(scene.name == "MainMenu")
        {
            isSavedSceneLoaded = false;
        }
        //씬 로드 시 포탈 씬 체인지중이고, 씬 이름이 이전에 저장했던 도착포탈의 이름과 같다면
        if(isPortalSceneChange && scene.name == targetScene)
        {
            MapEvents.InvokeGetPlayerPos(localMapManager.GetPortalPos(targetPortalID));
            isPortalSceneChange = false;
        }
        //세이브슬롯에서부터 로드할 때이고, 씬 이름이 저장된 씬 이름과 같다면
        if (!isSavedSceneLoaded && scene.name == saveScene)
        {
            MapEvents.InvokeSavedSceneLoaded();
            isSavedSceneLoaded = true;

            //Context 업데이트
            //InputEvents.InvokeContextUpdate(InputContext.Player);
        }
        //플레이어가 리스폰될 때이고, 씬 이름이 저장된 씬 이름과 같다면
        if (isPlayerDeadRespawn && scene.name == saveScene)
        {
            MapEvents.InvokeRespawnSceneLoaded();
            isPlayerDeadRespawn = false;

            //Context 업데이트
            //InputEvents.InvokeContextUpdate(InputContext.Player);
        }
    }
    void SaveSceneName(SavePointSO savePointSO)
    {
        saveScene = savePointSO.sceneName;
    }
    public void Init()
    {
        MapEvents.InvokeMapManagerInstance(this);
    }
}
