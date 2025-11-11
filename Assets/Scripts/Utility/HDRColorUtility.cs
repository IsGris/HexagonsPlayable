using UnityEngine;

/// <summary>
/// A utility for working with HDR colors
/// It expects incoming colors to be in linear space
/// </summary>
public static class HDRColorUtility
{
    // Constant from the original code, used to mimic Photoshop's decomposition
    private const byte k_MaxByteForOverexposedColor = 191;

    /// <summary>
    /// Sets a new exposure value (in stops) for an HDR color
    /// </summary>
    /// <param name="linearColor">The source HDR color (in linear space)</param>
    /// <param name="newExposure">The new target exposure value</param>
    /// <returns>A new HDR color with the adjusted exposure</returns>
    public static Color SetExposure(Color linearColor, float newExposure)
    {
        // 1. Get the current exposure of the original color
        float currentExposure = GetExposure(linearColor);

        // 2. Calculate the difference in exposure stops
        float exposureDifference = newExposure - currentExposure;

        // 3. Calculate the multiplier (each stop doubles or halves the brightness)
        float adjustmentFactor = Mathf.Pow(2f, exposureDifference);

        // 4. Apply the multiplier to the RGB components (Alpha is not affected)
        Color newColor = new Color(
            linearColor.r * adjustmentFactor,
            linearColor.g * adjustmentFactor,
            linearColor.b * adjustmentFactor,
            linearColor.a
        );

        // 5. Sanitize values against Infinity and NaN, as in the original code
        newColor.r = FloatClampSafe(newColor.r);
        newColor.g = FloatClampSafe(newColor.g);
        newColor.b = FloatClampSafe(newColor.b);

        return newColor;
    }

    /// <summary>
    /// Gets the current exposure value from an HDR color
    /// This logic is ported directly from UnityEditor.ColorMutator.DecomposeHdrColor
    /// </summary>
    /// <param name="linearColorHdr">The HDR color in linear space</param>
    /// <returns>The exposure value</returns>
    public static float GetExposure(Color linearColorHdr)
    {
        var maxColorComponent = linearColorHdr.maxColorComponent;

        // Behavior mimicking Photoshop from DecomposeHdrColor
        if (maxColorComponent == 0f || (maxColorComponent <= 1f && maxColorComponent >= 1 / 255f))
        {
            return 0f;
        }

        // Calibrate exposure to the max component
        var scaleFactor = k_MaxByteForOverexposedColor / maxColorComponent;
        float exposure = Mathf.Log(255f / scaleFactor) / Mathf.Log(2f);

        return exposure;
    }

    /// <summary>
    /// Helper method from ColorMutator for safe float clamping
    /// </summary>
    private static float FloatClampSafe(float value)
    {
        if (float.IsPositiveInfinity(value) || float.IsNaN(value))
            return float.MaxValue;
        if (float.IsNegativeInfinity(value))
            return float.MinValue;
        return value;
    }
}