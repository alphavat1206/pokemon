using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class GameAudio : MonoBehaviour
{
    private static GameAudio instance;
    private AudioSource music, effects;
    private AudioListener fallbackListener;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (instance != null) return;
        instance = new GameObject("GameAudio").AddComponent<GameAudio>();
        DontDestroyOnLoad(instance.gameObject);
        instance.music = instance.gameObject.AddComponent<AudioSource>();
        instance.effects = instance.gameObject.AddComponent<AudioSource>();
        instance.music.playOnAwake = instance.effects.playOnAwake = false;
        instance.music.loop = true; instance.music.volume = .22f;
        instance.effects.volume = .40f;
        var settings = GameOptions.Current;
        SetVolumes(settings.Music, settings.Effects);
        instance.fallbackListener = instance.gameObject.AddComponent<AudioListener>();
        instance.fallbackListener.enabled = false;
        SceneManager.sceneLoaded += instance.OnSceneLoaded;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool hasListener = false;
        foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if (listener != fallbackListener && listener.enabled && listener.gameObject.activeInHierarchy) hasListener = true;
        fallbackListener.enabled = !hasListener;
        AudioClip clip = Load(scene.name == "Battle" ? "battle" : "home");
        if (clip != null && (music.clip != clip || !music.isPlaying))
        {
            music.clip = clip; music.Play();
        }
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Attach(button);
    }
    public static void Attach(Button button)
    {
        if (!Application.isPlaying || button.GetComponent<ButtonAudioHook>() != null) return;
        button.gameObject.AddComponent<ButtonAudioHook>();
    }
    public static void Play(string name)
    {
        if (instance == null) return;
        AudioClip clip = instance.Load(name);
        if (clip != null) instance.effects.PlayOneShot(clip);
    }
    public static void SetVolumes(float musicVolume, float effectsVolume)
    {
        if (instance == null) return;
        if (instance.music != null) instance.music.volume = Mathf.Clamp01(musicVolume);
        if (instance.effects != null) instance.effects.volume = Mathf.Clamp01(effectsVolume);
    }
    public static void Victory()
    {
        if (instance != null) instance.music.Stop();
        Play("victory");
    }
    private AudioClip Load(string name)
    {
        if (clips.TryGetValue(name, out var cached)) return cached;
        AudioClip clip = Resources.Load<AudioClip>("GameAudio/" + name);
        if (clip == null && name == "attack")
        {
            // 짧은 공격 바람 소리를 생성하고 재사용합니다.
            const int rate = 22050;
            float[] samples = new float[rate / 7];
            var random = new System.Random(23);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)samples.Length;
                samples[i] = (float)(random.NextDouble() * 2 - 1) * Mathf.Sin(t * Mathf.PI) * .18f;
            }
            clip = AudioClip.Create("BattleAttackWhoosh", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
        }
        if (clip != null) clips.Add(name, clip);
        return clip;
    }
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }
}
public class ButtonAudioHook : MonoBehaviour, IPointerDownHandler, ISubmitHandler
{
    private void Sound()
    {
        var button = GetComponent<Button>();
        if (!button.IsActive() || !button.IsInteractable()) return;
        string key = name.ToLowerInvariant();
        GameAudio.Play(key.Contains("back") || key.Contains("return") ? "back" : "click");
    }
    public void OnPointerDown(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) Sound(); }
    public void OnSubmit(BaseEventData data) => Sound();
}
