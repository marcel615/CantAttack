public class RespawnLoading : SceneLoadingPanel
{
    public void RespawnLoadingOpen(float fadeTime, string targetScene)
        => Open(SceneChangeType.Respawn, fadeTime, targetScene);

    public void RespawnLoadingClose() => Close();
}
