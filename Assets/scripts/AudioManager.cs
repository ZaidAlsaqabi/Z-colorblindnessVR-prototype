using UnityEngine.Audio;
using System;
using UnityEngine;

[System.Serializable]
public class Sound
{
    public string name;
    public AudioClip clip;
    [Range(0, 1)]
    public float volume = 1;
    [Range(-3, 3)]
    public float pitch = 1;
    public bool loop = false;
    public bool playOnAwake = false;
    public AudioSource source;

    public Sound()
    {
        volume = 1;
        pitch = 1;
        loop = false;
    }
}

public class AudioManager : MonoBehaviour
{
    public Sound[] sounds;

    public static AudioManager instance;

    void Awake()
    {
        instance = this;

        foreach (Sound s in sounds)
        {
            if (s == null) continue;
            
            if (!s.source)
            {
                s.source = gameObject.AddComponent<AudioSource>();
            }
            else
            {
                foreach (Sound otherSound in sounds)
                {
                    if (otherSound != null && otherSound != s && otherSound.source == s.source)
                    {
                        s.source = gameObject.AddComponent<AudioSource>();
                        break;
                    }
                }
            }

            s.source.clip = s.clip;
            s.source.playOnAwake = s.playOnAwake;
            if (s.playOnAwake)
                s.source.Play();

            s.source.volume = s.volume;
            s.source.pitch = s.pitch;
            s.source.loop = s.loop;
        }
        
        CheckForDuplicateNames();
    }
    
    void CheckForDuplicateNames()
    {
        System.Collections.Generic.HashSet<string> seenNames = new System.Collections.Generic.HashSet<string>();
        foreach (Sound s in sounds)
        {
            if (s == null || string.IsNullOrEmpty(s.name)) continue;
            
            if (seenNames.Contains(s.name))
            {
            }
            else
            {
                seenNames.Add(s.name);
            }
        }
    }

    public void Play(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return;
        }
        
        Sound s = Array.Find(sounds, sound => sound != null && sound.name == name);
        if (s == null)
        {
            return;
        }
        
        if (s.source == null)
        {
            return;
        }
        
        if (s.clip == null)
        {
            return;
        }
        
        if (s.source.isPlaying)
        {
            s.source.Stop();
        }

        s.source.Play();
    }

    public void Stop(string name)
    {
        Sound s = Array.Find(sounds, sound => sound.name == name);

        s.source.Stop();
    }
}
