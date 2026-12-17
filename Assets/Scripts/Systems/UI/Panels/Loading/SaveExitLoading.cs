public class SaveExitLoading : SceneLoadingPanel
{
    public void SaveExitLoadingOpen(float fadeTime, string targetScene)
        => Open(SceneChangeType.SystemMenu, fadeTime, targetScene);

    public void SaveExitLoadingClose() => Close();
}
