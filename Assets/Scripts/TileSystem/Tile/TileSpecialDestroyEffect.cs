using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using Zenject;
using static HDRColorUtility;

public class TileSpecialDestroyEffect : MonoBehaviour
{
    [Inject] TilemapConfig config;

    [Inject(Id = "DestroyParticles")] ParticleSystem specialDestroyParticles;
    [Inject(Id = "DestroyHexagon1")] GameObject specialDestroyHexagon1;
    [Inject(Id = "DestroyHexagon2")] GameObject specialDestroyHexagon2;

    public async UniTask Play(
        float delayBetweenHexagonsTime, 
        float destroyHexagonTime)
    {
        // Play special destroy effect
        specialDestroyParticles.Play();

        _ = ApplySpecialHexagonEffects(specialDestroyHexagon1, destroyHexagonTime);
        await UniTask.WaitForSeconds(delayBetweenHexagonsTime);
        await ApplySpecialHexagonEffects(specialDestroyHexagon2, destroyHexagonTime);
    }

    async UniTask ApplySpecialHexagonEffects(GameObject hexagon, float time)
    {
        var hexagonMat = hexagon.GetComponent<Renderer>().material;
        var initialScale = hexagon.transform.localScale;
        var initialColor = hexagonMat.GetColor("_Color");
        var initialEmission = hexagonMat.GetColor("_Emission");

        var scaleTask = DOTween.To(
            () => hexagon.transform.localScale.x,
            (value) =>
            {
                hexagon.transform.localScale = new Vector3(value, value, value);
                hexagonMat.SetFloat(
                    "_Width",
                    config.DestroyLastTileWidthPerScale.Evaluate(value));
            },
            config.DestroyLastTileEndSize,
            time)
            .SetEase(Ease.OutCubic);
        var colorTask = hexagonMat.DOColor(
            new Color(
                hexagonMat.color.r,
                hexagonMat.color.g,
                hexagonMat.color.b,
                0),
            "_Color",
            time)
            .SetEase(Ease.OutCubic);
        await UniTask.WaitForSeconds(time / 2);
        var emissionTask = DOTween.To( // Change intensity of HDR color
            () => GetExposure(hexagonMat.GetColor("_Emission")),
            (value) =>
                hexagonMat.SetColor("_Emission",
                    SetExposure(hexagonMat.GetColor("_Emission"), value)),
            0,
            time / 2)
            .SetEase(Ease.OutCubic);

        await UniTask.WhenAll(
            scaleTask.ToUniTask(),
            colorTask.ToUniTask(),
            emissionTask.ToUniTask());

        // Revert all variables after animation
        hexagon.transform.localScale = initialScale;
        hexagonMat.SetColor("_Color", initialColor);
        hexagonMat.SetColor("_Emission", initialEmission);
    }

    public class Pool : MonoMemoryPool<Vector3, TileSpecialDestroyEffect>
    {
        protected override void Reinitialize(Vector3 p1, TileSpecialDestroyEffect item)
        {
            base.Reinitialize(p1, item);
            item.transform.position = p1;
        }
    }
}
