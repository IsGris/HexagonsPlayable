using UnityEngine;
using Zenject;

public class TileElementInstaller : MonoInstaller
{
    [SerializeField] MeshRenderer _mainMeshRenderer;

    public override void InstallBindings()
    {
        Container.Bind<TileElement>().FromComponentInHierarchy().AsSingle();

        Container
            .Bind<MeshRenderer>()
            .WithId("MainMeshRenderer")
            .FromInstance(_mainMeshRenderer)
            .AsCached();
    }
}
