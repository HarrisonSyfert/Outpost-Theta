using UnityEngine;

// A single 2D source survives scene transitions, so Start clicks are not cut off.
public static class UIButtonSound
{
    private static AudioSource source;
    private static AudioClip click;

    public static bool Button(Rect rect, GUIContent content, GUIStyle style)
    {
        if (!GUI.Button(rect, content, style)) return false;
        Play();
        return true;
    }

    public static bool Button(Rect rect, string text, GUIStyle style) => Button(rect, new GUIContent(text), style);

    private static void Play()
    {
        if (click == null) click = Resources.Load<AudioClip>("Audio/Towers/UI Click");
        if (click == null) return;
        if (source == null)
        {
            GameObject obj = new GameObject("UI audio");
            Object.DontDestroyOnLoad(obj);
            source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.volume = 0.5f;
        }
        source.PlayOneShot(click);
    }
}
