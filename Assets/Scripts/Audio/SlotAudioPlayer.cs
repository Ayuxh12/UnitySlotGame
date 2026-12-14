using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SlotAudioPlayer : MonoBehaviour
{
    private AudioSource source;
    private AudioClip clickClip;
    private AudioClip stopClip;
    private AudioClip winClip;
    private AudioClip jackpotClip;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;

        clickClip = CreateTone(520f, 720f, 0.06f, 0.25f);
        stopClip = CreateTone(220f, 130f, 0.08f, 0.35f);
        winClip = CreateArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 0.3f);
        jackpotClip = CreateArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f }, 0.11f, 0.35f);
    }

    public void PlaySpin() => Play(clickClip);
    public void PlayReelStop() => Play(stopClip);
    public void PlayWin(bool isJackpot) => Play(isJackpot ? jackpotClip : winClip);

    private void Play(AudioClip clip)
    {
        if (source != null && clip != null)
            source.PlayOneShot(clip);
    }

    private AudioClip CreateTone(float startFreq, float endFreq, float duration, float volume)
    {
        int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float env = 1f - t;
            data[i] = Mathf.Sin(phase) * env * volume;
        }

        AudioClip clip = AudioClip.Create("Tone", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateArpeggio(float[] notes, float noteDuration, float volume)
    {
        int sampleRate = 44100;
        int perNote = Mathf.CeilToInt(sampleRate * noteDuration);
        float[] data = new float[perNote * notes.Length];

        for (int n = 0; n < notes.Length; n++)
        {
            float phase = 0f;
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / perNote;
                phase += 2f * Mathf.PI * notes[n] / sampleRate;
                float env = Mathf.Sin(t * Mathf.PI);
                data[n * perNote + i] = Mathf.Sin(phase) * env * volume;
            }
        }

        AudioClip clip = AudioClip.Create("Arpeggio", data.Length, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
