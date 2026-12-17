public class PortalLoading : SceneLoadingPanel
{
    public void PortalLoadingOpen(float fadeTime, string targetScene)
        => Open(SceneChangeType.Portal, fadeTime, targetScene);

    public void PortalLoadingClose() => Close();
}
