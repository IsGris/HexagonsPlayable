using UnityEngine;
using Zenject;

public class LoadingInstaller : MonoInstaller
{
    [SerializeField] LoadingConfig config;
    [SerializeField] CanvasGroup loadingCanvasGroup;

    public override void InstallBindings()
    {
        Container.Bind<LoadingHandler>().FromComponentInHierarchy().AsSingle();

        Container.Bind<LoadingConfig>().FromInstance(config).AsSingle();
        Container.Bind<CanvasGroup>()
            .WithId("LoadingCanvasGroup")
            .FromInstance(loadingCanvasGroup)
            .AsCached();
    }
}
