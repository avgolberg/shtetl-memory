using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//One-shot effects from Resources/Audio and the quiet background sound of each place (wind, birds, water, rooms).
public class Sfx : MonoBehaviour
{
    static Sfx instance;
    static readonly Dictionary<string, AudioClip> clips = new();
    AudioSource oneShot, ambience;
    string wanted;
    Coroutine fade;

    static readonly Dictionary<string, (string clip, float volume)> Places = new()
    {
        ["1"] = ("amb_forest", .5f), ["2"] = ("amb_village", .5f), ["3"] = ("amb_village", .35f), ["4"] = ("amb_room", .5f),
        ["5"] = ("amb_market", .5f), ["6"] = ("amb_hall", .5f), ["7"] = ("amb_village", .4f), ["8"] = ("amb_room", .5f), ["9"] = ("amb_room", .4f),
    };
    const float RiverEndsAt = -105f; //Location 3: water on the left, the quiet cemetery further right

    void Awake()
    {
        instance = this;
        clips.Clear();
        oneShot = gameObject.AddComponent<AudioSource>();
        ambience = gameObject.AddComponent<AudioSource>();
        oneShot.playOnAwake = ambience.playOnAwake = false;
        ambience.loop = true;
    }

    public static AudioClip Clip(string name)
    {
        if (!clips.TryGetValue(name, out AudioClip clip) || clip == null)
            clips[name] = clip = Resources.Load<AudioClip>("Audio/" + name);
        return clip;
    }

    public static void Play(string name, float volume = 1f)
    {
        if (instance == null) return;
        AudioClip clip = Clip(name);
        if (clip != null) instance.oneShot.PlayOneShot(clip, volume * SoundEffectManager.SFXVolume);
    }

    void Update()
    {
        Location location = SaveController.Instance != null ? SaveController.Instance.CurrentLocation : null;
        if (location == null || !Places.TryGetValue(location.LocationID, out var place)) return;
        if (location.LocationID == "3" && PlayerMovement.Current != null && PlayerMovement.Current.transform.position.x < RiverEndsAt)
            place = ("amb_river", .6f);
        if (PaperTheatre.IsOpen || MainMenu.IsOpen) place = ("", 0);
        if (place.clip != wanted)
        {
            wanted = place.clip;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Change(place.clip, place.volume));
        }
        else if (fade == null) ambience.volume = place.volume * SoundEffectManager.SFXVolume;
    }

    IEnumerator Change(string clip, float volume)
    {
        for (float from = ambience.volume, t = 0; t < 1f && ambience.isPlaying; t += Time.unscaledDeltaTime)
        {
            ambience.volume = Mathf.Lerp(from, 0, t);
            yield return null;
        }
        ambience.Stop();
        if (clip != "")
        {
            ambience.clip = Clip(clip);
            ambience.Play();
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime)
            {
                ambience.volume = Mathf.Lerp(0, volume * SoundEffectManager.SFXVolume, t);
                yield return null;
            }
        }
        fade = null;
    }
}
