using System.Collections.Generic;
using UnityEngine;

// Reuses one emitter per object and keeps one-shot effects in sync with wave pause.
public class GameSoundEmitter : MonoBehaviour
{
    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private static readonly HashSet<string> warnedMissing = new HashSet<string>();
    private AudioSource source;
    private bool suspended;

    public static void PlayAt(Vector3 position, string clipName)
    {
        GameObject soundObject = new GameObject("Explosion sound");
        soundObject.transform.position = position;
        PlayOn(soundObject, clipName);
        Destroy(soundObject, 2f);
    }

    public static void PlayOn(GameObject owner, string clipName, bool spatial = true)
    {
        if (owner == null || string.IsNullOrEmpty(clipName)) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused)) return;
        GameSoundEmitter emitter = owner.GetComponent<GameSoundEmitter>();
        if (emitter == null) emitter = owner.AddComponent<GameSoundEmitter>();
        if (emitter.source == null)
        {
            emitter.source = owner.AddComponent<AudioSource>();
            emitter.source.playOnAwake = false;
            emitter.source.spatialBlend = spatial ? 0.35f : 0f;
            emitter.source.rolloffMode = AudioRolloffMode.Linear;
            emitter.source.minDistance = 8f;
            emitter.source.maxDistance = 60f;
            emitter.source.volume = 0.55f;
        }
        if (!clips.TryGetValue(clipName, out AudioClip clip) || clip == null)
        {
            clip = Resources.Load<AudioClip>("Audio/Towers/" + clipName);
            if (clip == null)
            {
                if (warnedMissing.Add(clipName)) Debug.LogWarning("Tower audio clip missing: " + clipName);
                return;
            }
            clips[clipName] = clip;
        }
        emitter.source.PlayOneShot(clip);
    }

    private void Update()
    {
        bool shouldSuspend = GameManager.Instance == null || GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused;
        if (shouldSuspend == suspended) return;
        suspended = shouldSuspend;
        if (source == null) return;
        if (suspended) source.Pause();
        else source.UnPause();
    }
}
