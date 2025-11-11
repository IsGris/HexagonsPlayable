using UnityEngine;
using UnityEngine.Tilemaps;
using Zenject;

public class TileSystemInstaller : MonoInstaller
{
    [SerializeField] private Tilemap initializeTilemap;
    [SerializeField] private Transform tilesSpawn;
    [SerializeField] private GameObject specialDestroyEffectPrefab;

    [SerializeField] private TilemapConfig viewConfig;

    public override void InstallBindings()
    {
        Container.Bind<TilemapModel>().FromComponentInHierarchy().AsSingle();
        Container.Bind<TilemapPresenter>().FromComponentInHierarchy().AsSingle();
        Container.Bind<TilemapView>().FromComponentInHierarchy().AsSingle();
        Container.Bind<TilemapUpdater>().FromComponentInHierarchy().AsSingle();
        Container.Bind<TilemapAnimationQueue>().FromComponentInHierarchy().AsSingle();
        
        Container.Bind<TilemapGenerator>().FromComponentInHierarchy().AsSingle();
        Container.Bind<TileSystemUtility>().FromComponentInHierarchy().AsSingle();
        
        Container.Bind<TilemapConfig>().FromInstance(viewConfig).AsSingle();

        Container.Bind<Tilemap>().WithId("InitializeTilemap").FromInstance(initializeTilemap).AsCached();
        Container.Bind<Transform>().WithId("TilesSpawn").FromInstance(tilesSpawn).AsCached();

        Container.BindMemoryPool<TileSpecialDestroyEffect, TileSpecialDestroyEffect.Pool>()
            .WithInitialSize(10)
            .FromComponentInNewPrefab(specialDestroyEffectPrefab)
            .UnderTransform(tilesSpawn);
    }
}