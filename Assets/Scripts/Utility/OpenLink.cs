using UnityEngine;

public static class OpenLink
{
    public static void FromURL(string url) =>
        Application.OpenURL(url);
}
