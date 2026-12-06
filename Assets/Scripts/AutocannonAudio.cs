using UnityEngine;

// Audio follows the autocannon's existing spin value and shot timing.
public class AutocannonAudio : MonoBehaviour
{
    private AudioSource motorSource, shotSource;
    private AudioClip motorClip, shotClip;
    private bool suspended;

    private void Awake()
    {
        motorClip = Resources.Load<AudioClip>("Audio/Autocannon/Motor Loop");
        shotClip = Resources.Load<AudioClip>("Audio/Autocannon/Fire");
        if (motorClip == null || shotClip == null)
            Debug.LogWarning("Autocannon audio clips are missing from Resources/Audio/Autocannon.", this);
        motorSource = MakeSource("Autocannon motor audio");
        shotSource = MakeSource("Autocannon firing audio");
        motorSource.clip = motorClip;
        motorSource.loop = true;
        shotSource.volume = 0.65f;
    }

    private AudioSource MakeSource(string sourceName)
    {
        GameObject emitter = new GameObject(sourceName);
        emitter.transform.SetParent(transform, false);
        AudioSource source = emitter.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0.35f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 8f;
        source.maxDistance = 60f;
        return source;
    }

    public void SetSpin(float spin)
    {
        if (motorSource == null || motorClip == null || suspended) return;
        spin = Mathf.Clamp01(spin);
        if (spin <= 0.005f)
        {
            if (motorSource.isPlaying) motorSource.Stop();
            return;
        }
        motorSource.pitch = Mathf.Lerp(0.65f, 1.4f, spin);
        motorSource.volume = Mathf.Lerp(0.015f, 0.22f, spin);
        if (!motorSource.isPlaying) motorSource.Play();
    }

    public void PlayShot()
    {
        if (!suspended && shotSource != null && shotClip != null)
            shotSource.PlayOneShot(shotClip, 0.85f);
    }

    private void Update()
    {
        bool shouldSuspend = GameManager.Instance == null || GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused;
        if (shouldSuspend == suspended) return;
        suspended = shouldSuspend;
        if (suspended)
        {
            if (motorSource != null) motorSource.Pause();
            if (shotSource != null) shotSource.Pause();
        }
        else
        {
            if (motorSource != null) motorSource.UnPause();
            if (shotSource != null) shotSource.UnPause();
        }
    }
}
