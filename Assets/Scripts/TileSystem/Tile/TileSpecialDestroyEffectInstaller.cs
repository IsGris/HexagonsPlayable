using UnityEngine;
using Zenject;

public class TileSpecialDestroyEffectInstaller : MonoInstaller
{
    [SerializeField] ParticleSystem _destroyParticles;
    [SerializeField] GameObject _destroyHexagon1;
    [SerializeField] GameObject _destroyHexagon2;

    public override void InstallBindings()
    {
        Container
            .Bind<ParticleSystem>()
            .WithId("DestroyParticles")
            .FromInstance(_destroyParticles)
            .AsCached();
        Container
            .Bind<GameObject>()
            .WithId("DestroyHexagon1")
            .FromInstance(_destroyHexagon1)
            .AsCached();
        Container
            .Bind<GameObject>()
            .WithId("DestroyHexagon2")
            .FromInstance(_destroyHexagon2)
            .AsCached();

    }
}