using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    //오브젝트 중복체크를 위한 인스턴스 생성
    public static SceneTransitionManager Instance;

    //페이드 시간
    public float fadeTime = 0.3f;

    //씬 전환 중요 변수들
    SceneChangeType sceneChangeType;
    string targetScene;
    int saveSlotNum;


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
    private void OnEnable()
    {
        //메인메뉴 Continue 버튼에서 게임 씬으로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnContinueToGameScene += ContinueToGameScene;
        //메인메뉴 세이브 슬롯에서 게임 씬으로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnSaveSlotToGameScene += SaveSlotToGameScene;
        //포탈에서 포탈로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnPortalToPortal += PortalToPortal;
        //Dead 상태에서 Respawn 상태로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnDeadToRespawn += DeadToRespawn;
        //SystemMenu 패널에서 메인메뉴로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnSystemMenuToMainMenu += SystemMenuToMainMenu;

        //씬 로드 시 이벤트 (로딩씬이 로드되었는지 확인하기 위해)
        SceneManager.sceneLoaded += OnSceneLoaded;

    }

    private void OnDisable()
    {
        //메인메뉴 Continue 버튼에서 게임 씬으로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnContinueToGameScene -= ContinueToGameScene;
        //메인메뉴 세이브 슬롯에서 게임 씬으로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnSaveSlotToGameScene -= SaveSlotToGameScene;
        //포탈에서 포탈로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnPortalToPortal -= PortalToPortal;
        //Dead 상태에서 Respawn 상태로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnDeadToRespawn -= DeadToRespawn;
        //SystemMenu 패널에서 메인메뉴로 씬 전환 요청하는 경우 이벤트
        SceneTransitionEvents.OnSystemMenuToMainMenu -= SystemMenuToMainMenu;

        //씬 로드 시 이벤트 (로딩씬이 로드되었는지 확인하기 위해)
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    bool transitioning;
    public bool IsTransitioning => transitioning;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "LoadingScene")
        {
            transitioning = false;
            if (scene.name != "BootScene") FadeEvents.InvokeFadeOpen(fadeTime, FadeDirection.FadeIn);
            return;
        }

        switch (sceneChangeType)
        {
            case SceneChangeType.MainMenuContinue:
            case SceneChangeType.SaveSlot:
                LoadingEvents.InvokeSaveSlotLoadingOpen(sceneChangeType, fadeTime, targetScene, saveSlotNum);
                break;
            case SceneChangeType.Respawn:
                LoadingEvents.InvokeRespawnLoadingOpen(fadeTime, targetScene);
                break;
            case SceneChangeType.SystemMenu:
                LoadingEvents.InvokeOnSaveExitLoadingOpen(fadeTime, targetScene);
                break;
        }
    }

    void ContinueToGameScene() => Begin(SceneChangeType.MainMenuContinue);
    void SaveSlotToGameScene(int num) => Begin(SceneChangeType.SaveSlot, slot: num);
    void PortalToPortal(string target) => Begin(SceneChangeType.Portal, target);
    void DeadToRespawn() => Begin(SceneChangeType.Respawn);
    void SystemMenuToMainMenu(string target) => Begin(SceneChangeType.SystemMenu, target);

    void Begin(SceneChangeType kind, string target = null, int slot = -1)
    {
        if (transitioning) return;
        transitioning = true;
        if (PlayerController.Instance != null)
            PlayerController.Instance.GetComponent<PlayerParryActionHandler>()?.CancelAim();
        sceneChangeType = kind;
        targetScene = target;
        saveSlotNum = slot;
        InputEvents.InvokeContextUpdate(InputContext.SceneChange);
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        FadeEvents.InvokeFadeOpen(fadeTime, FadeDirection.FadeOut);
        // 포털은 저장 작업이 없으므로 페이드와 동시에 다음 맵을 준비한다.
        if (sceneChangeType == SceneChangeType.Portal)
        {
            var operation = SceneManager.LoadSceneAsync(targetScene);
            operation.allowSceneActivation = false;
            yield return new WaitForSecondsRealtime(fadeTime);
            operation.allowSceneActivation = true;
            yield break;
        }

        yield return new WaitForSecondsRealtime(fadeTime);
        switch (sceneChangeType)
        {
            case SceneChangeType.MainMenuContinue:
                InputEvents.MainMenu.InvokeMainMenuClose(InputContext.SceneChange);
                break;
            case SceneChangeType.SaveSlot:
                InputEvents.SaveSlot.InvokeSaveSlotClose(InputContext.SceneChange);
                break;
            case SceneChangeType.SystemMenu:
                InputEvents.SystemMenu.InvokeSystemMenuClose(InputContext.SceneChange);
                break;
        }
        SceneManager.LoadSceneAsync("LoadingScene");
    }
}
