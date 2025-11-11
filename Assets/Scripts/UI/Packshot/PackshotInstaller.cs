using UnityEngine;
using Zenject;

public class PackshotInstaller : MonoInstaller
{
    [SerializeField] PackshotConfig config;
    [SerializeField] CanvasGroup packshotCanvasGroup;
    [SerializeField] Canvas packshotCanvas;

    public override void InstallBindings()
    {
        Container.Bind<PackshotHandler>().FromComponentInHierarchy().AsSingle();

        Container.Bind<PackshotConfig>().FromInstance(config).AsSingle();
        Container.Bind<Canvas>()
            .WithId("PackshotCanvas")
            .FromInstance(packshotCanvas)
            .AsCached();
        Container.Bind<CanvasGroup>()
            .WithId("PackshotCanvasGroup")
            .FromInstance(packshotCanvasGroup)
            .AsCached();
    }
}
