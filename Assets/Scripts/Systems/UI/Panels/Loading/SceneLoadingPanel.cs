using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public abstract class SceneLoadingPanel : MonoBehaviour
{
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TextMeshProUGUI loadingText;

    readonly Stack<GameObject> panelStack = new Stack<GameObject>();
    GameObject currentPanel;
    bool saving;
    bool reading;
    int percent = -1;

    protected void Awake()
    {
        if (!progressBar) progressBar = transform.Find("ProgressBar")?.GetComponent<Slider>();
        if (!loadingText) loadingText = transform.Find("LoadingText")?.GetComponent<TextMeshProUGUI>();
    }

    protected void Open(SceneChangeType kind, float fadeTime, string target, int slot = -1)
    {
        if (currentPanel != null) return;
        UIPanelController.OpenPanel(panelStack, ref currentPanel, gameObject, loadingPanel);
        SetProgress(0);
        StartCoroutine(Load(kind, fadeTime, target, slot));
    }

    protected void Close()
    {
        if (currentPanel != null) UIPanelController.Close(ref currentPanel, loadingPanel);
    }

    protected void OnDisable()
    {
        SystemEvents.OnSaveEnd -= Saved;
        SystemEvents.OnDataLoadFinished -= Loaded;
    }

    void Saved() => saving = false;
    void Loaded() => reading = false;

    IEnumerator Load(SceneChangeType kind, float fadeTime, string target, int slot)
    {
        FadeEvents.InvokeFadeOpen(fadeTime, FadeDirection.FadeIn);
        yield return new WaitForSecondsRealtime(fadeTime);

        // 부활은 기존 순서대로 진행 상황을 저장한 뒤 마지막 체크포인트를 읽는다.
        if (kind == SceneChangeType.Respawn || kind == SceneChangeType.SystemMenu)
        {
            saving = true;
            SystemEvents.OnSaveEnd += Saved;
            SystemEvents.InvokeSaveRequest();
            while (saving) yield return null;
            SystemEvents.OnSaveEnd -= Saved;
        }

        if (kind == SceneChangeType.SaveSlot || kind == SceneChangeType.MainMenuContinue ||
            kind == SceneChangeType.Respawn)
        {
            reading = true;
            SystemEvents.OnDataLoadFinished += Loaded;
            if (kind == SceneChangeType.SaveSlot) SystemEvents.InvokeDataLoadStart(slot);
            else SystemEvents.InvokeNewGameORLatestSave();
            while (reading) yield return null;
            SystemEvents.OnDataLoadFinished -= Loaded;
            target = MapManager.Instance.saveScene;
        }

        if (!Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError($"씬을 찾을 수 없어 메인 메뉴로 이동합니다. {target}");
            target = "MainMenu";
        }

        var operation = SceneManager.LoadSceneAsync(target);
        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f)
        {
            SetProgress(operation.progress / 0.9f);
            yield return null;
        }

        SetProgress(1);
        FadeEvents.InvokeFadeOpen(fadeTime, FadeDirection.FadeOut);
        yield return new WaitForSecondsRealtime(fadeTime);
        operation.allowSceneActivation = true;
        Close();
    }

    void SetProgress(float value)
    {
        int next = (int)(value * 100);
        if (next == percent) return;
        percent = next;
        progressBar.value = value;
        loadingText.SetText("Loading... {0}%", percent);
    }
}
