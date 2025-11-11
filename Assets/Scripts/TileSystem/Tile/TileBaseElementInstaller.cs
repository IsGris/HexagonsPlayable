using UnityEngine;
using Zenject;

public class TileBaseElementInstaller : MonoInstaller
{
    [SerializeField] MeshRenderer _padMeshRenderer;

    public override void InstallBindings()
    {
        Container.Bind<TileBaseElement>().FromComponentInHierarchy().AsSingle();

        Container
            .Bind<MeshRenderer>()
            .WithId("PadMeshRenderer")
            .FromInstance(_padMeshRenderer)
            .AsCached();
    }
}
