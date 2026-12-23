using UnityEngine.SceneManagement;

/// <summary>
/// 演出系统的场景加载入口。默认 <see cref="SceneManager.LoadScene"/>；
/// 目标工程若有转场服务，把 <see cref="Loader"/> 换成实现即可。
/// </summary>
public static class SequenceScenes
{
    public static ISequenceSceneLoader Loader { get; set; } = new DefaultSequenceSceneLoader();
}

public interface ISequenceSceneLoader
{
    void Load(string sceneName);
}

public sealed class DefaultSequenceSceneLoader : ISequenceSceneLoader
{
    public void Load(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
}
