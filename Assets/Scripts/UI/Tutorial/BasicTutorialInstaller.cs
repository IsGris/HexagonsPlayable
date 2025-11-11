using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class BasicTutorialInstaller : MonoInstaller
{
    [SerializeField] BasicTutorialConfig config;
    [SerializeField] Image hand;
    [SerializeField] GameObject ghostTileStack;

    public override void InstallBindings()
    {
        Container.Bind<BasicTutorial>().FromComponentInHierarchy().AsSingle();
        Container.Bind<BasicTutorialConfig>().FromInstance(config).AsSingle();

        Container.Bind<Image>().WithId("HandImage").FromInstance(hand).AsSingle();
        Container.Bind<GameObject>().WithId("GhostTileStack")
            .FromInstance(ghostTileStack).AsSingle();
    }
}
