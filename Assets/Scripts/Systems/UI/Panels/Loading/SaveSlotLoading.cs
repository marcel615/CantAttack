public class SaveSlotLoading : SceneLoadingPanel
{
    public void SaveSlotLoadingOpen(SceneChangeType sceneChangeType, float fadeTime, string targetScene, int slotNum)
        => Open(sceneChangeType, fadeTime, targetScene, slotNum);

    public void SaveSlotLoadingClose() => Close();
}
